#nullable enable
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using T3.Core.Model;
using T3.Core.Operator;
using GraphUtils = T3.Editor.UiModel.Helpers.GraphUtils;

namespace T3.Editor.UiModel.Modification;

internal static partial class InputsAndOutputs
{
    internal readonly record struct RemovedSlot(int Index, string Source);

    /// <param name="nestedEnumToRemove">An enum copied into the class by <see cref="AddInputToSymbol(Guid,string,bool,Type,Symbol,Type?,out string?)"/>.</param>
    public static bool RemoveInputsAndOutputsFromSymbol(Guid[] inputIdsToRemove, Guid[] outputIdsToRemove, Symbol symbol,
                                                       string? nestedEnumToRemove = null, List<RemovedSlot>? removedSlots = null)
    {
        if (inputIdsToRemove.Length == 0 && outputIdsToRemove.Length == 0 && nestedEnumToRemove == null)
            return true;
        
        var declaration = FindClassDeclaration(symbol);
        if (declaration == null)
        {
            Log.Error($"Can't find the class declaration of '{symbol.Name}'.");
            return false;
        }
        
        HashSet<Guid> remaining = [.. inputIdsToRemove, .. outputIdsToRemove];
        var fields = new List<FieldDeclarationSyntax>();
        foreach (var field in declaration.Members.OfType<FieldDeclarationSyntax>())
        {
            foreach (var attribute in field.AttributeLists.SelectMany(list => list.Attributes))
            {
                if (attribute.Name.GetLastToken().ValueText is not ("Input" or "InputAttribute" or "Output" or "OutputAttribute")
                    || GetSlotId(attribute) is not { } id || !remaining.Remove(id))
                    continue;

                fields.Add(field);
                break;
            }
        }

        if (remaining.Count > 0)
        {
            Log.Error($"Can't find all requested slots in '{symbol.Name}': {string.Join(", ", remaining)}");
            return false;
        }

        var root = declaration.SyntaxTree.GetRoot().RemoveNodes(fields, SyntaxRemoveOptions.KeepNoTrivia)!;

        if (nestedEnumToRemove != null)
            root = RemoveNestedEnum(root, symbol.Name, nestedEnumToRemove);

        var newSource = root.GetText().ToString();
        Log.Debug(newSource);

        if (!EditableSymbolProject.RecompileSymbol(symbol, newSource, true, out _))
            return false;

        // Only a successful edit supplies an undo record. Keep the declarations, not the entire syntax tree.
        if (removedSlots != null)
        {
            foreach (var field in fields)
                removedSlots.Add(new RemovedSlot(declaration.Members.IndexOf(field), field.ToFullString()));
        }

        return true;
    }

    internal static bool RestoreSlots(Symbol symbol, List<RemovedSlot> slots)
    {
        var declaration = FindClassDeclaration(symbol);
        if (declaration == null)
            return false;

        var members = declaration.Members;
        foreach (var slot in slots)
        {
            if (SyntaxFactory.ParseMemberDeclaration(slot.Source) is not FieldDeclarationSyntax field)
                return false;

            members = members.Insert(Math.Min(slot.Index, members.Count), field);
        }

        var root = declaration.SyntaxTree.GetRoot().ReplaceNode(declaration, declaration.WithMembers(members));
        return EditableSymbolProject.RecompileSymbol(symbol, root.ToFullString(), false, out _);
    }

    private static Guid? GetSlotId(AttributeSyntax attribute)
    {
        if (attribute.ArgumentList == null)
            return null;

        foreach (var argument in attribute.ArgumentList.Arguments)
        {
            if (argument.NameEquals?.Name.Identifier.ValueText == "Guid"
                && argument.Expression is LiteralExpressionSyntax literal
                && Guid.TryParse(literal.Token.ValueText, out var id))
                return id;
        }

        return null;
    }

    private sealed class InputNodeByTypeFinder : CSharpSyntaxRewriter
    {
        public override SyntaxNode VisitFieldDeclaration(FieldDeclarationSyntax node)
        {
            if (!(node.Declaration.Type is GenericNameSyntax nameSyntax))
                return node;

            var idValue = nameSyntax.Identifier.ValueText;
            if (idValue == "InputSlot" || idValue == "MultiInputSlot")
                LastInputNodeFound = node;
            else if (LastInputNodeFound == null && idValue == "Slot")
                LastInputNodeFound = node;

            return node;
        }

        public SyntaxNode? LastInputNodeFound { get; private set; }
    }

    private sealed class OutputNodeByTypeFinder : CSharpSyntaxRewriter
    {
        public override SyntaxNode VisitFieldDeclaration(FieldDeclarationSyntax node)
        {
            if (!(node.Declaration.Type is GenericNameSyntax nameSyntax))
                return node;

            string idValue = nameSyntax.Identifier.ValueText;
            if (idValue == "Slot" || idValue == "TimeClipSlot") // find general way to support all output types here
                LastOutputNodeFound = node;

            return node;
        }

        public SyntaxNode? LastOutputNodeFound { get; private set; }
    }

    /// <summary>
    /// Finds the operator class by name. Source files can hold further classes, e.g. a project's
    /// home symbol also defines its <c>ShareDefinition</c>.
    /// </summary>
    private sealed class ClassDeclarationFinder(string className) : CSharpSyntaxWalker
    {
        public override void VisitClassDeclaration(ClassDeclarationSyntax node)
        {
            if (node.Identifier.ValueText == className)
            {
                ClassDeclarationNode = node;
                return;
            }

            base.VisitClassDeclaration(node);
        }

        public ClassDeclarationSyntax? ClassDeclarationNode;
    }

    private sealed class AllInputNodesFinder : CSharpSyntaxRewriter
    {
        public override SyntaxNode VisitFieldDeclaration(FieldDeclarationSyntax node)
        {
            if (!(node.Declaration.Type is GenericNameSyntax nameSyntax))
                return node;

            string idValue = nameSyntax.Identifier.ValueText;
            if (idValue == "InputSlot" || idValue == "MultiInputSlot")
            {
                var first = node.Declaration.Variables[0];
                var id = first.Identifier.ValueText;
                InputNodesFound.Add((id, node));
            }

            return node;
        }

        public List<(string, SyntaxNode)> InputNodesFound { get; } = new();
    }

    private sealed class AllInputNodesReplacer : CSharpSyntaxRewriter
    {
        public override SyntaxNode VisitFieldDeclaration(FieldDeclarationSyntax node)
        {
            if (node.Declaration.Type is not GenericNameSyntax nameSyntax)
                return node;

            var idValue = nameSyntax.Identifier.ValueText;
            if (idValue == "InputSlot" || idValue == "MultiInputSlot")
            {
                return ReplacementNodes[_index++];
            }

            return node;
        }

        private int _index;
        public SyntaxNode[] ReplacementNodes =[];
    }

    public static bool AddInputToSymbol(Guid inputId, string inputName, bool multiInput, Type inputType, Symbol symbol)
    {
        return AddInputToSymbol(inputId, inputName, multiInput, inputType, symbol, null, out _);
    }

    /// <summary>
    /// Adds an input to the symbol's source and recompiles it.
    /// </summary>
    /// <param name="mappedEnumType">
    /// Shows an int input as an enum dropdown. The attribute references the enum if the symbol's source can reach it,
    /// otherwise a copy is added to the class. If that doesn't compile, the input is added without it.
    /// </param>
    /// <param name="copiedEnumName">The enum added to the class, so undo can remove it again.</param>
    public static bool AddInputToSymbol(Guid inputId, string inputName, bool multiInput, Type inputType, Symbol symbol,
                                        Type? mappedEnumType, out string? copiedEnumName)
    {
        copiedEnumName = null;
        var syntaxTree = GraphUtils.GetSyntaxTree(symbol);
        if (syntaxTree == null)
        {
            Log.Error($"Error getting syntax tree from symbol '{symbol.Name}' source.");
            return false;
        }

        var root = syntaxTree.GetRoot();
        if (!TryBuildSourceWithInput(root, inputId, inputName, multiInput, inputType, symbol, null, null, out var plainSource))
            return false;

        if (mappedEnumType is { IsEnum: true } && inputType == typeof(int) && !multiInput
            && TryGetMappedTypeReference(mappedEnumType, symbol, inputName, root.ToFullString(), out var typeReference, out var enumCopy)
            && TryBuildSourceWithInput(root, inputId, inputName, multiInput, inputType, symbol, typeReference, enumCopy, out var mappedSource)
            && !HasSyntaxErrors(mappedSource))
        {
            if (EditableSymbolProject.RecompileSymbol(symbol, mappedSource, false, out var reason, showFailureDialog: false))
            {
                copiedEnumName = enumCopy != null ? typeReference : null;
                return true;
            }

            Log.Warning($"Adding '{inputName}' without enum {mappedEnumType.Name}, because the source didn't compile: {reason}");
        }

        return EditableSymbolProject.RecompileSymbol(symbol, plainSource, false, out _);
    }

    private static bool TryBuildSourceWithInput(SyntaxNode root, Guid inputId, string inputName, bool multiInput, Type inputType, Symbol symbol,
                                                string? mappedTypeReference, MemberDeclarationSyntax? enumCopy,
                                                [NotNullWhen(true)] out string? newSource)
    {
        newSource = null;
        var inputNodeFinder = new InputNodeByTypeFinder();
        root = inputNodeFinder.Visit(root);

        var blockFinder = new ClassDeclarationFinder(symbol.Name);
        if (inputNodeFinder.LastInputNodeFound == null)
        {
            blockFinder.Visit(root);
            if (blockFinder.ClassDeclarationNode == null)
            {
                Log.Error($"Can't find class declaration of '{symbol.Name}'.");
                return false;
            }
        }

        var @namespace = inputType.Namespace;
        if (@namespace == "System")
            @namespace = String.Empty;
        else
            @namespace += ".";
        var mappedTypeArgument = mappedTypeReference == null ? string.Empty : $", MappedType = typeof({mappedTypeReference})";
        var attributeString = "\n        [Input(Guid = \"" + inputId + "\"" + mappedTypeArgument + ")]\n";
        var typeName = TypeNameRegistry.Entries[inputType];
        var slotString = (multiInput ? "MultiInputSlot<" : "InputSlot<") + @namespace + typeName + ">";
        var inputString = "        public readonly " + slotString + " " + inputName + " = new " + slotString + "();\n";

        var inputDeclaration = SyntaxFactory.ParseMemberDeclaration(attributeString + inputString);
        if (inputDeclaration == null)
        {
            Log.Error("Invalid input declaration");
            return false;
        }
        if (inputNodeFinder.LastInputNodeFound != null)
        {
            root = root.InsertNodesAfter(inputNodeFinder.LastInputNodeFound, 
                                         new[] { inputDeclaration });
        }
        else if (blockFinder.ClassDeclarationNode != null)
        {
            var node = blockFinder.ClassDeclarationNode;
            var classDeclaration = node.AddMembers(inputDeclaration);
            root = root.ReplaceNode(blockFinder.ClassDeclarationNode, classDeclaration);
        }
        else
        {
            var theClass = root.DescendantNodes().OfType<ClassDeclarationSyntax>().First();
            var classDeclarationSyntax = theClass.AddMembers(inputDeclaration);
            Log.Info($"{classDeclarationSyntax}");
            return false;
        }

        if (enumCopy != null)
        {
            var classFinder = new ClassDeclarationFinder(symbol.Name);
            classFinder.Visit(root);
            if (classFinder.ClassDeclarationNode == null)
                return false;

            var classNode = classFinder.ClassDeclarationNode;
            root = root.ReplaceNode(classNode, classNode.WithMembers(classNode.Members.Insert(0, enumCopy)));
        }

        newSource = root.GetText().ToString();
        Log.Debug(newSource);
        return true;
    }

    // todo - factor out common code between AddInputToSymbol and AddOutputToSymbol
    public static bool AddOutputToSymbol(Guid outputId, string outputName, bool isTimeClipOutput, Type outputType, Symbol symbol)
    {
        var syntaxTree = GraphUtils.GetSyntaxTree(symbol);
        if (syntaxTree == null)
        {
            Log.Error($"Error getting syntax tree from symbol '{symbol.Name}' source.");
            return false;
        }

        var root = syntaxTree.GetRoot();

        var outputNodeFinder = new InputsAndOutputs.OutputNodeByTypeFinder();
        root = outputNodeFinder.Visit(root);
        
        var blockFinder = new InputsAndOutputs.ClassDeclarationFinder(symbol.Name);
        if (outputNodeFinder.LastOutputNodeFound == null)
        {
            blockFinder.Visit(root);
            if (blockFinder.ClassDeclarationNode == null)
            {
                Log.Error("Could not add an output as no previous one was found, this case is missing and must be added.");
                return false;
            }
        }

        var @namespace = outputType.Namespace;
        if (@namespace == "System")
            @namespace = String.Empty;
        else
            @namespace += ".";
        var attributeString = "\n        [Output(Guid = \"" + outputId + "\")]\n";
        var typeName = TypeNameRegistry.Entries[outputType];
        var slotString = (isTimeClipOutput ? "TimeClipSlot<" : "Slot<") + @namespace + typeName + ">";
        var inputString = $"        public readonly {slotString} {outputName} = new {slotString}();\n";

        var outputDeclaration = SyntaxFactory.ParseMemberDeclaration(attributeString + inputString);
        if (outputDeclaration == null)
        {
            Log.Error("Invalid output declaration");
            return false;
        }
        if (outputNodeFinder.LastOutputNodeFound != null)
        {
            root = root.InsertNodesAfter(outputNodeFinder.LastOutputNodeFound, new[] { outputDeclaration });
        }
        else if (blockFinder.ClassDeclarationNode != null)
        {
            var node = blockFinder.ClassDeclarationNode;
            var classDeclaration = node.AddMembers(outputDeclaration);
            root = SyntaxNodeExtensions.ReplaceNode(root, blockFinder.ClassDeclarationNode, classDeclaration);
        }
        else
        {
            var theClass = root.DescendantNodes().OfType<ClassDeclarationSyntax>().First();
            var classDeclarationSyntax = theClass.AddMembers(outputDeclaration);
            Log.Info($"{classDeclarationSyntax}");
            return false;
        }

        var newSource = root.GetText().ToString();
        Log.Debug(newSource);

        return EditableSymbolProject.RecompileSymbol(symbol, newSource, false, out _);
    }

    public static bool AdjustInputOrderOfSymbol(Symbol symbol)
    {
        var syntaxTree = GraphUtils.GetSyntaxTree(symbol);
        if (syntaxTree == null)
        {
            Log.Error($"Error getting syntax tree from symbol '{symbol.Name}' source.");
            return false;
        }

        var root = syntaxTree.GetRoot();

        var inputNodeFinder = new InputsAndOutputs.AllInputNodesFinder();
        root = inputNodeFinder.Visit(root);

        // Check if the order in code is the same as in symbol
        Debug.Assert(inputNodeFinder.InputNodesFound.Count == symbol.InputDefinitions.Count);
        var orderIsOk = true;
        for (int i = 0; i < inputNodeFinder.InputNodesFound.Count; i++)
        {
            if (inputNodeFinder.InputNodesFound[i].Item1 != symbol.InputDefinitions[i].Name)
            {
                orderIsOk = false;
                break;
            }
        }

        if (orderIsOk)
            return true; // nothing to do

        var inputDeclarations = new List<SyntaxNode>(symbol.InputDefinitions.Count);
        foreach (var inputDef in symbol.InputDefinitions)
        {
            var inputType = inputDef.DefaultValue.ValueType;
            var @namespace = inputType.Namespace;
            if (@namespace == "System")
                @namespace = String.Empty;
            else
                @namespace += ".";

            string? foundAttributeString = null;
            foreach (var (nodeName, syntaxNode) in inputNodeFinder.InputNodesFound)
            {
                if (nodeName != inputDef.Name)
                    continue;

                foundAttributeString = syntaxNode.ToString().Split("\n").First();
                break;
            }

            var fallbackAttributeString = "\n        [Input(Guid = \"" + inputDef.Id + "\")]\n";
            var attributeString = foundAttributeString == null
                                      ? fallbackAttributeString
                                      : $"\n        {foundAttributeString}\n";

            var typeName = TypeNameRegistry.Entries[inputType];
            var slotString = (inputDef.IsMultiInput ? "MultiInputSlot<" : "InputSlot<") + @namespace + typeName + ">";
            var inputString = "        public readonly " + slotString + " " + inputDef.Name + " = new " + slotString + "();\n";

            var code = attributeString + inputString;
            var inputDeclaration = SyntaxFactory.ParseMemberDeclaration(code);
            if (inputDeclaration == null)
            {
                Log.Error("Skipping invalid input declaration " + code);
                continue;
            }
            inputDeclarations.Add(inputDeclaration);
        }

        var replacer = new InputsAndOutputs.AllInputNodesReplacer
                           {
                               ReplacementNodes = inputDeclarations.ToArray()
                           };
        root = replacer.Visit(root);

        var newSource = root.GetText().ToString();
        Log.Debug(newSource);

        return EditableSymbolProject.RecompileSymbol(symbol, newSource, true, out _);
    }
    
    
    public static bool RenameInput(Symbol symbol, Guid inputId, string newName, bool dryRun, out string? warning)
    {
        warning = null;

        var isValid = GraphUtils.IsNewFieldNameValid(newName, symbol, out var reason);
        if (!isValid)
        {
            warning= $"{newName} is not a valid input name: {reason}";
            return false;
        }
        var syntaxTree = GraphUtils.GetSyntaxTree(symbol);
        if (syntaxTree == null)
        {
            warning= $"Error getting syntax tree from symbol '{symbol.Name}' source.";
            return false;
        }
            
        var root = syntaxTree.GetRoot();
        var sourceCode = root.GetText().ToString();
        
        var alreadyExistsResult = Regex.Match(sourceCode, $@"\b{newName}\b");
        if (alreadyExistsResult.Success)
        {
            warning= $"{newName} is already used within the operators source code.";
            return false;
        }

        var inputDef = symbol.InputDefinitions.FirstOrDefault(i => i.Id == inputId);
        if (inputDef == null)
        {
            warning= $"{inputId} input definition not found.";
            return false;
        }

        var newSource = Regex.Replace(sourceCode, @$"\b{inputDef.Name}\b(?!\()", newName);

        if (dryRun)
            return true;

        return EditableSymbolProject.RecompileSymbol(symbol, newSource, true, out warning);
    }

    public static bool RenameOutput(Symbol symbol, Guid outputId, string newName, bool dryRun, out string? warning)
    {
        warning = null;

        var isValid = GraphUtils.IsNewFieldNameValid(newName, symbol, out var reason);
        if (!isValid)
        {
            warning = $"{newName} is not a valid output name: {reason}";
            return false;
        }
        var syntaxTree = GraphUtils.GetSyntaxTree(symbol);
        if (syntaxTree == null)
        {
            warning = $"Error getting syntax tree from symbol '{symbol.Name}' source.";
            return false;
        }

        var root = syntaxTree.GetRoot();
        var sourceCode = root.GetText().ToString();

        var alreadyExistsResult = Regex.Match(sourceCode, $@"\b{newName}\b");
        if (alreadyExistsResult.Success)
        {
            warning = $"{newName} is already used within the operators source code.";
            return false;
        }

        var outputDef = symbol.OutputDefinitions.FirstOrDefault(o => o.Id == outputId);
        if (outputDef == null)
        {
            warning = $"{outputId} output definition not found.";
            return false;
        }

        var newSource = Regex.Replace(sourceCode, @$"\b{outputDef.Name}\b(?!\()", newName);

        if (dryRun)
            return true;

        return EditableSymbolProject.RecompileSymbol(symbol, newSource, true, out warning);
    }
}