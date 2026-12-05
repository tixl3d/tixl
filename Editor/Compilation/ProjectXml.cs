#nullable enable
using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Build.Construction;
using T3.Core.Compilation;
using T3.Core.Model;
using T3.Core.Resource.Assets;
using T3.Core.Settings;
using T3.Editor.UiModel;

namespace T3.Editor.Compilation;

/// <summary>
/// Hosts the logic for creating and modifying a csproj file for a T3 operator package
/// </summary>
internal static partial class ProjectXml
{
    public static ProjectRootElement CreateNewProjectRootElement(string projectNamespace, Guid homeGuid, Guid packageId)
    {
        var rootElement = ProjectRootElement.Create();
        rootElement.Sdk = "Microsoft.NET.Sdk";
        rootElement.AddDefaultPropertyGroup(projectNamespace, homeGuid, packageId);
        rootElement.AddDefaultUsings();
        rootElement.AddDefaultReferenceGroup();
        rootElement.AddDefaultContent();
        rootElement.AddOpPackageItemGroup();
        rootElement.AddPackageInfoTarget();
        rootElement.AddCleanBuildTarget();
        return rootElement;
    }

    /** The property's value, or null if the project doesn't set it or sets it empty. Never changes the project. */
    public static string? GetPropertyOrNull(this ProjectRootElement project, PropertyType propertyType)
    {
        var propertyName = propertyType.GetItemName();
        foreach (var property in project.Properties)
        {
            if (property.Name == propertyName && !string.IsNullOrWhiteSpace(property.Value))
                return property.Value.Trim();
        }

        return null;
    }

    [return: NotNullIfNotNull(nameof(defaultValue))]
    public static string? GetOrAddProperty(this ProjectRootElement project, PropertyType propertyType, string? defaultValue = null)
    {
        var propertyName = propertyType.GetItemName();

        ProjectPropertyElement? property = null;
        foreach(var prop in project.Properties)
        {
            if (prop.Name != propertyName)
                continue;
            
            if(property != null)
            {
                throw new Exception($"Multiple properties with the same name: {propertyName}");
            }
            
            property = prop;
        }

        if (property == null && (defaultValue != null || _defaultProperties.TryGetValue(propertyType, out defaultValue)))
        {
            property = project.SetOrAddProperty(propertyType, defaultValue);
        }
            
        return property?.Value;
    }

    public static ProjectPropertyElement SetOrAddProperty(this ProjectRootElement project, PropertyType propertyType, string value)
    {
        var propertyName = propertyType.GetItemName();
        var count = 0;
        ProjectPropertyElement? property = null;

        foreach (var prop in project.Properties)
        {
            if (prop.Name == propertyName)
            {
                property = prop;
                ++count;
            }
        }
        
        if(property == null)
            return project.AddProperty(propertyName, value);

        if (count > 1)
        {
            Log.Error($"Multiple properties with the same name '{propertyName}' in the project file '{project.FullPath}'");
        }
        
        property.Value = value;
        return property;
    }

    private static void AddDefaultUsings(this ProjectRootElement project)
    {
        var itemGroup = project.AddItemGroup();
        foreach (var use in _defaultUsingStatements)
        {
            itemGroup.AddUsing(use);
        }
    }

    /// <summary>
    /// Adds the graphics facade aliases of the default usings that a project lacks, next to its
    /// existing usings. Returns whether any were added.
    /// </summary>
    internal static bool AddMissingGraphicsFacadeUsings(this ProjectRootElement project, HashSet<string> existingIncludes)
    {
        ProjectItemGroupElement? usingGroup = null;
        foreach (var item in project.Items)
        {
            if (item.ItemType != UsingItemName)
                continue;

            usingGroup = item.Parent as ProjectItemGroupElement;
            break;
        }

        usingGroup ??= project.AddItemGroup();

        var added = false;
        foreach (var use in _defaultUsingStatements)
        {
            if (!use.Name.StartsWith("T3.Graphics", StringComparison.Ordinal) || existingIncludes.Contains(use.Name))
                continue;

            usingGroup.AddUsing(use);
            existingIncludes.Add(use.Name);
            added = true;
        }

        return added;
    }

    private static void AddUsing(this ProjectItemGroupElement itemGroup, Using use)
    {
        var item = itemGroup.AddItem(UsingItemName, use.Name);
        if (use.Static)
            item.AddMetadata("Static", "True");

        if (use.Alias != null)
        {
            item.AddMetadata("Alias", use.Alias);
        }
    }

    internal const string UsingItemName = "Using";

    private static void AddDefaultPropertyGroup(this ProjectRootElement project, string projectNamespace, Guid homeGuid, Guid packageId)
    {
        var propertyGroup = project.AddPropertyGroup();
        foreach (var defaultProperty in _defaultProperties)
        {
            var propertyName = defaultProperty.Key.GetItemName();
            if (defaultProperty.Key is PropertyType.HomeGuid or PropertyType.RootNamespace)
            {
                Log.Warning($"Cannot set {propertyName} here - remove it from defaults\n" + Environment.StackTrace);
                continue;
            }

            propertyGroup.AddProperty(propertyName, defaultProperty.Value);
        }

        propertyGroup.AddProperty(PropertyType.TargetFramework.GetItemName(), TargetFramework);
        propertyGroup.AddProperty(PropertyType.RootNamespace.GetItemName(), projectNamespace);
        propertyGroup.AddProperty(PropertyType.HomeGuid.GetItemName(), homeGuid.ToString());
        propertyGroup.AddProperty(PropertyType.PackageId.GetItemName(), packageId.ToString());
        propertyGroup.AddProperty(PropertyType.AssemblyName.GetItemName(), UnevaluatedVariable(GetItemName(PropertyType.RootNamespace)));
        propertyGroup.AddProperty(PropertyType.ProjectFormatVersion.GetItemName(),
                                  ((int)Migrations.ProjectFormats.FormatHelper.Current).ToString());
        propertyGroup.AddProperty("DefaultItemExcludes", @"$(DefaultItemExcludes);Export\**;bin\**;obj\**;.temp\**;.meta\**;Assets\**;Screenshots\**;Render\**");

        // Analyzers roughly double compile time and run on every hot-reload compile; Release builds keep them.
        var runAnalyzers = propertyGroup.AddProperty("RunAnalyzers", "false");
        runAnalyzers.Condition = "'$(Configuration)' == 'Debug'";
    }

    private static void AddDefaultReferenceGroup(this ProjectRootElement project)
    {
        var itemGroup = project.AddItemGroup();
        foreach (var reference in _defaultReferences)
        {
            itemGroup.AddReference(reference);
        }
    }

    /// <summary>
    /// Adds the editor assembly references a project lacks, matched by file name because the
    /// path separator after the assembly path variable differs between platforms. Returns whether
    /// any were added.
    /// </summary>
    internal static bool AddMissingDefaultReferences(this ProjectRootElement project)
    {
        var referenceItemName = ItemType.EditorReference.GetItemName();
        var existingFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        ProjectItemGroupElement? referenceGroup = null;
        foreach (var item in project.Items)
        {
            if (item.ItemType != referenceItemName)
                continue;

            referenceGroup ??= item.Parent as ProjectItemGroupElement;
            existingFileNames.Add(Path.GetFileName(item.Include.Replace('\\', '/')));
        }

        referenceGroup ??= project.AddItemGroup();

        var added = false;
        foreach (var reference in _defaultReferences)
        {
            if (existingFileNames.Contains(Path.GetFileName(reference.Include.Replace('\\', '/'))))
                continue;

            referenceGroup.AddReference(reference);
            added = true;
        }

        return added;
    }

    private static void AddReference(this ProjectItemGroupElement itemGroup, Reference reference)
    {
        var item = itemGroup.AddItem(reference.Type.GetItemName(), reference.Include);
        foreach (var tag in reference.Tags)
        {
            item.AddMetadata(tag.Tag.GetItemName(), tag.Value, tag.AddAsAttribute);
        }
    }

    private static void AddDefaultContent(this ProjectRootElement project)
    {
        var contentTagName = GetItemName(ItemType.Content);

        foreach (var group in _defaultContent)
        {
            var itemGroup = project.AddItemGroup();
            itemGroup.Condition = group.Condition.ToString();
            foreach (var content in group.Content)
            {
                var item = itemGroup.AddItem(contentTagName, content.Include);
                if (content.TryGetExclude(out var exclude))
                    item.Exclude = exclude;

                foreach (var tag in content.GetTags())
                {
                    item.AddMetadata(tag.Tag.GetItemName(), tag.Value, tag.AddAsAttribute);
                }
            }
        }
    }

    private static void AddOpPackageItemGroup(this ProjectRootElement project)
    {
        var group = project.AddItemGroup();
        group.Label = OpPackItemGroupLabel;
    }

    /// <summary>
    /// The packages the project declares it depends on, from the items of the OperatorPackages group. They are
    /// metadata for the editor and the release info, not compile references.
    /// </summary>
    internal static List<PackageDependency> GetOperatorPackages(this ProjectRootElement project)
    {
        var dependencies = new List<PackageDependency>();
        var itemName = GetItemName(ItemType.OperatorPackage);
        foreach (var group in project.ItemGroups)
        {
            if (group.Label != OpPackItemGroupLabel)
                continue;

            foreach (var item in group.Items)
            {
                if (item.ItemType != itemName || string.IsNullOrWhiteSpace(item.Include))
                    continue;

                string? versionString = null;
                string? resourcesOnlyString = null;
                foreach (var metadata in item.Metadata)
                {
                    if (metadata.Name == nameof(OperatorPackageReference.Version))
                        versionString = metadata.Value;
                    else if (metadata.Name == nameof(OperatorPackageReference.ResourcesOnly))
                        resourcesOnlyString = metadata.Value;
                }

                var version = Version.TryParse(versionString, out var parsed) ? parsed : new Version(0, 0);
                var resourcesOnly = bool.TryParse(resourcesOnlyString, out var flag) && flag;
                dependencies.Add(new PackageDependency(item.Include.Trim(), version, resourcesOnly));
            }
        }

        return dependencies;
    }

    /** Replaces the items of the OperatorPackages group, creating the group if the project has none. Does not save. */
    internal static void SetOperatorPackages(this ProjectRootElement project, IReadOnlyList<PackageDependency> dependencies)
    {
        ProjectItemGroupElement? group = null;
        foreach (var candidate in project.ItemGroups)
        {
            if (candidate.Label == OpPackItemGroupLabel)
            {
                group = candidate;
                break;
            }
        }

        if (group == null)
        {
            group = project.AddItemGroup();
            group.Label = OpPackItemGroupLabel;
        }

        group.RemoveAllChildren();
        var itemName = GetItemName(ItemType.OperatorPackage);
        foreach (var dependency in dependencies)
        {
            var item = group.AddItem(itemName, dependency.Id);
            item.AddMetadata(nameof(OperatorPackageReference.Version), dependency.MinVersion.ToBasicVersionString(), true);
            item.AddMetadata(nameof(OperatorPackageReference.ResourcesOnly), dependency.ResourcesOnly.ToString(), true);
        }
    }

    /** Removes every definition of the property. Returns true if there was one. Does not save. */
    internal static bool RemoveProperty(this ProjectRootElement project, PropertyType propertyType)
    {
        var propertyName = propertyType.GetItemName();
        var toRemove = new List<ProjectPropertyElement>();
        foreach (var property in project.Properties)
        {
            if (property.Name == propertyName)
                toRemove.Add(property);
        }

        foreach (var property in toRemove)
            property.Parent.RemoveChild(property);

        return toRemove.Count > 0;
    }

    /// <summary>
    /// Ensures the project has a Release-only clean-build target. Release output must contain exactly what
    /// the build produces (read-only packages and exports are loaded from bin), while Debug reads symbols
    /// from source and profits from incremental builds - and cleaning Debug gutted the output of a running
    /// editor. Existing unconditional targets from older projects are migrated to the Release-only form.
    /// </summary>
    internal static bool AddCleanBuildTarget(this ProjectRootElement project)
    {
        const string targetName = "ClearBuildOutput";
        const string releaseOnlyCondition = "'$(Configuration)' == 'Release'";
        var target = project.Targets.FirstOrDefault(x => x.Name == targetName);
        if (target != null)
        {
            if (!string.IsNullOrWhiteSpace(target.Condition))
                return false;

            target.Condition = releaseOnlyCondition;
            return true;
        }

        // create new target
        target = project.AddTarget(targetName);
        target.BeforeTargets = "BeforeBuild";
        target.Condition = releaseOnlyCondition;
        target.AddTask("RemoveDir").SetParameter("Directories", CleanBuildDirectory);
        return true;
        /*
<Target Name="ClearBuildOutput" BeforeTargets="BeforeBuild" Condition="'$(Configuration)' == 'Release'">
<RemoveDir Directories="$(BaseOutputPath)$(Configuration)"/>
</Target>  */
    }

    /// <summary>Property-based so the target follows wherever Directory.Build.props roots the output.</summary>
    internal const string CleanBuildDirectory = "$(BaseOutputPath)$(Configuration)";

    /// <summary>
    /// Writes the project's Directory.Build.props, which roots build output under .temp/ (project
    /// format V3). This must be a props file, not csproj properties: BaseIntermediateOutputPath and
    /// MSBuildProjectExtensionsPath are consumed before the csproj body is evaluated - set there,
    /// NuGet restore artifacts would still land in a classic obj/ folder.
    /// </summary>
    internal static void WriteBuildOutputProps(string projectDirectory)
    {
        var path = Path.Combine(projectDirectory, BuildPropsFileName);
        File.WriteAllText(path, BuildOutputPropsContent);
    }

    /// <summary>
    /// Tells Rider/ReSharper that the Symbols folder only organises files on disk and adds no namespace level,
    /// so operator namespaces (e.g. <c>Lib.geometry.modify</c>) don't trigger "namespace does not correspond to
    /// file location". Skipped when the file exists, so a user's own IDE settings survive.
    /// </summary>
    internal static void WriteRiderNamespaceSettings(string csprojPath)
    {
        var path = csprojPath + ".DotSettings";
        if (File.Exists(path))
            return;

        try
        {
            File.WriteAllText(path, RiderNamespaceSettingsContent);
        }
        catch (Exception e)
        {
            Log.Warning($"Couldn't write {path}: {e.Message}");
        }
    }

    private static readonly string RiderNamespaceSettingsContent =
        "<wpf:ResourceDictionary xml:space=\"preserve\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:s=\"clr-namespace:System;assembly=mscorlib\" xmlns:ss=\"urn:shemas-jetbrains-com:settings-storage-xaml\" xmlns:wpf=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\">\n"
        + $"\t<s:Boolean x:Key=\"/Default/CodeInspection/NamespaceProvider/NamespaceFoldersToSkip/={FileLocations.SymbolsSubfolder.ToLowerInvariant()}/@EntryIndexedValue\">True</s:Boolean></wpf:ResourceDictionary>\n";

    internal const string BuildPropsFileName = "Directory.Build.props";

    internal const string BuildOutputPropsContent =
        $"""
         <!-- Generated by TiXL: keeps build output out of the project content, in {FileLocations.TempSubfolder}/ -->
         <Project>
           <PropertyGroup>
             <BaseOutputPath>{FileLocations.TempSubfolder}/bin/</BaseOutputPath>
             <BaseIntermediateOutputPath>{FileLocations.TempSubfolder}/obj/</BaseIntermediateOutputPath>
             <MSBuildProjectExtensionsPath>{FileLocations.TempSubfolder}/obj/</MSBuildProjectExtensionsPath>
             <!-- The SDK only auto-excludes the configured output paths; stale root-level bin/obj from
                  the previous format would otherwise enter the compile glob as duplicate sources -->
             <DefaultItemExcludes>$(DefaultItemExcludes);bin/**;obj/**</DefaultItemExcludes>
           </PropertyGroup>
         </Project>
         """;

    internal static void AddPackageInfoTarget(this ProjectRootElement project)
    {
        var target = project.AddTarget("CreatePackageInfo");
        target.AfterTargets = "AfterBuild";

        const string perPackageInfoTagName = "OpPackageInfoJson";

        const string version = nameof(OperatorPackageReference.Version);
        const string resourcesOnly = nameof(OperatorPackageReference.ResourcesOnly);
        const string includeVar = nameof(OperatorPackageReference.Identity); // dont ask me, this is just how MSBuild works. I guess the "Include" tag is
        // basically the identity of the item?
        
        const string jsonStructure = $$"""
                                       {
                                           "{{includeVar}}": "%({{includeVar}})",
                                           "{{version}}": "%({{version}})", 
                                           "{{resourcesOnly}}": "%({{resourcesOnly}})"
                                       }
                                       """;

        const string opReferencesArray = "OperatorReferenceArray";
        const string jsonArrayIterator = $"@({OpPackIncludeTagName} -> '%({perPackageInfoTagName})', ',')";

        var itemGroup = target.AddItemGroup();
        itemGroup.Label = "Define json structure of referenced operator packages";
        var item = itemGroup.AddItem(OpPackIncludeTagName, UnevaluatedIterator(GetItemName(ItemType.OperatorPackage)));
        item.AddMetadata(perPackageInfoTagName, jsonStructure, false);

        var propertyGroup = target.AddPropertyGroup();
        propertyGroup.AddProperty(opReferencesArray, jsonArrayIterator);

        const string fullJsonTagName = "OperatorPackageInfoJson";
        var homeGuidPropertyName = GetItemName(PropertyType.HomeGuid);
        var packageIdPropertyName = GetItemName(PropertyType.PackageId);
        var rootNamespacePropertyName = GetItemName(PropertyType.RootNamespace);
        var editorVersionPropertyName = GetItemName(PropertyType.EditorVersion);
        
        propertyGroup.AddProperty(fullJsonTagName, $$"""
                                                     {
                                                         "{{nameof(ReleaseInfoSerialized.HomeGuid)}}": "{{UnevaluatedVariable(homeGuidPropertyName)}}", 
                                                         "{{nameof(ReleaseInfoSerialized.PackageId)}}": "{{UnevaluatedVariable(packageIdPropertyName)}}",
                                                         "{{nameof(ReleaseInfoSerialized.RootNamespace)}}": "{{UnevaluatedVariable(rootNamespacePropertyName)}}",
                                                         "{{nameof(ReleaseInfoSerialized.AssemblyFileName)}}": "{{UnevaluatedVariable(GetItemName(PropertyType.RootNamespace))}}",
                                                         "{{nameof(ReleaseInfoSerialized.Version)}}": "{{UnevaluatedVariable(GetItemName(PropertyType.VersionPrefix))}}",
                                                         "{{nameof(ReleaseInfoSerialized.EditorVersion)}}": "{{UnevaluatedVariable(editorVersionPropertyName)}}",
                                                         "{{nameof(ReleaseInfoSerialized.IsEditorOnly)}}": "{{UnevaluatedVariable(GetItemName(PropertyType.IsEditorOnly))}}",
                                                         "{{nameof(ReleaseInfoSerialized.OperatorPackages)}}": [{{UnevaluatedVariable(opReferencesArray)}}
                                                         ]
                                                     }
                                                     """);

        const string outputPathVariable = "OutputPath"; // built-in variable to get the output path of the project

        var task = target.AddTask("WriteLinesToFile");
        task.SetParameter("File", UnevaluatedVariable(outputPathVariable) + '/' + ReleaseInfo.FileName);
        task.SetParameter("Lines", UnevaluatedVariable(fullJsonTagName));
        task.SetParameter("Overwrite", "True");
        task.SetParameter("Encoding", "UTF-8");
    }

    #region Target Framework
    private const string NetVersion = RuntimeAssemblies.NetVersion;
    public const string TargetFramework = "net" + NetVersion;
    private const string TargetWindowsFramework = TargetFramework + "-windows";
    private const string TargetMacOSFramework = TargetFramework + "-macos";
    private const string TargetLinuxFramework = TargetFramework + "-linux";

    public static bool FrameworkIsCurrent(string framework)
    {
        return framework is TargetFramework or TargetWindowsFramework or TargetMacOSFramework or TargetLinuxFramework;
    }

    private static readonly Regex _netVersionRegex = GetVersionRegex();

    // generate regex replacing the number in .net versions, e.g. "net8.0-windows" -> "net9.0-windows" or "net6.0" -> "net6.0" or "net11.0-linux" -> "net9.0-linux"
    [GeneratedRegex(@"net(\d+\.\d+)-")]
    private static partial Regex GetVersionRegex();

    public static string UpdateFramework(string framework)
    {
        if (_netVersionRegex.IsMatch(framework))
        {
            return _netVersionRegex.Replace(framework, "net" + NetVersion + "-");
        }

        return TargetFramework;
    }
    #endregion Target Framework

    public static string UnevaluatedVariable(string variableName) => $"$({variableName})";
    public static string UnevaluatedIterator(string variableName) => $"@({variableName})";

    private const string OpPackIncludeTagName = "OpPacks";
    private const string OpPackItemGroupLabel = "OperatorPackages";

    // we implement this to keep the method of getting xml element names consistent. Avoids direct "ToString" calls to avoid ambiguity and bugs between
    // getting the name of each type of enum correctly
    public static string GetItemName(this ItemType itemType) => _itemTypeNames[itemType];
    public static string GetItemName(this MetadataTagType tagType) => tagType.ToString();
    public static string GetItemName(this PropertyType propertyType) => propertyType.ToString();

    /// <summary>
    /// We need this collection to logically differentiate between standard Dll references and editor dll references
    /// </summary>
    private static readonly FrozenDictionary<ItemType, string> _itemTypeNames = new[]
            {
                (Name: nameof(ItemType.Content), Type: ItemType.Content),
                (Name: nameof(ItemType.ProjectReference),
                 Type: ItemType.ProjectReference),
                (Name: nameof(ItemType.PackageReference),
                 Type: ItemType.PackageReference),
                (Name: "Reference", Type: ItemType.DllReference),
                (Name: "Reference", Type: ItemType.EditorReference),
                (Name: "Operators", Type: ItemType.OperatorPackage)
            }
       .ToFrozenDictionary(x => x.Type, x => x.Name);

    private static readonly FrozenDictionary<PropertyType, string> _defaultProperties =
        new[]
                {
                    (Type: PropertyType.DisableTransitiveProjectReferences, Value: "true"),
                    (Type: PropertyType.VersionPrefix, Value: "1.0.0"),
                    (Type: PropertyType.Nullable, Value: "enable"),
                    (Type: PropertyType.EditorVersion, Value: Program.Version.ToBasicVersionString()),
                    (Type: PropertyType.IsEditorOnly, Value: "false"),
                    (Type: PropertyType.ImplicitUsings, Value: "disabled"),
                    (Type: PropertyType.Deterministic, Value: "true"),
                }
           .ToFrozenDictionary(keySelector: x => x.Type, elementSelector: x => x.Value);

    private static readonly TagValue[] _defaultReferenceTags = [new TagValue(Tag: MetadataTagType.Private, Value: "false", AddAsAttribute: true)];

    private static readonly Reference[] _defaultReferences =
        [
            new Reference(type: ItemType.EditorReference, include: "Core.dll", tags: _defaultReferenceTags),
            new Reference(type: ItemType.EditorReference, include: "Logging.dll", tags: _defaultReferenceTags),
            new Reference(type: ItemType.EditorReference, include: "Graphics.dll", tags: _defaultReferenceTags),
            new Reference(type: ItemType.EditorReference, include: "Graphics.Compat.dll", tags: _defaultReferenceTags),
        ];

    // Note : we are trying to stay platform-agnostic with directories, and so we use unix path separators
    private static readonly Condition _releaseConfigCondition = new(ConditionVarName: "Configuration", RequiredValue: "Release", IfEqual: true);
    private const string IncludeAllStr = "**/*";

    private const string FileIncludeFmt = IncludeAllStr + @"{0}";
    internal const string DependenciesFolder = FileLocations.DependenciesFolder;

    /// <summary>Operator files live in the project's Symbols folder; the release output re-links them by extension.</summary>
    private static string CreateSymbolsIncludePath(string fileExtension)
        => CreateIncludePath(FileLocations.SymbolsSubfolder, string.Format(FileIncludeFmt, fileExtension));

    private static readonly ContentInclude.Group[] _defaultContent =
        [
            new ContentInclude.Group(Condition: null, Content: new ContentInclude(include: CreateIncludePath(args: [".", DependenciesFolder, IncludeAllStr]))),
            // No Exclude needed: bin/obj/Export/... live at the project root, outside both the
            // Assets and Symbols folders these includes are rooted in
            new ContentInclude.Group(Condition: _releaseConfigCondition, Content:
                [
                    new ContentInclude(include: CreateIncludePath(args: [FileLocations.AssetsSubfolder, IncludeAllStr]),
                                       linkDirectory: FileLocations.AssetsSubfolder),
                    new ContentInclude(include: CreateSymbolsIncludePath(SymbolPackage.SymbolExtension),
                                       linkDirectory: FileLocations.SymbolsSubfolder),
                    new ContentInclude(include: CreateSymbolsIncludePath(EditorSymbolPackage.SymbolUiExtension),
                                       linkDirectory: FileLocations.SymbolUiSubFolder),
                    new ContentInclude(include: CreateSymbolsIncludePath(EditorSymbolPackage.SourceCodeExtension),
                                       linkDirectory: FileLocations.SourceCodeSubFolder)
                ])
        ];

    private static string CreateIncludePath(params string[] args) => string.Join(separator: AssetRegistry.PathSeparator, value: args);

    private readonly record struct Using(string Name, string? Alias = null, bool Static = false);

    // Goal: No operator should need a Using statement for a slot type or operator duplication
    private static readonly Using[] _defaultUsingStatements =
        [
            // default System includes
            new(Name: "System"),
            new(Name: "System.Numerics"),
            new(Name: "System.Linq"),
            new(Name: "System.Linq.Enumerable", Static: true),
            new(Name: "System.Collections"),
            new(Name: "System.Linq.Expressions"),
            new(Name: "System.Collections.Generic"),
            new(Name: "System.Text"),
            new(Name: "System.Net"),
            new(Name: "System.Net.Http"),
            new(Name: "System.Threading.Tasks"),
            new(Name: "System.IO"),

            // T3 convenience includes
            new(Name: "T3.Core.Logging"),
            new(Name: "System.Runtime.InteropServices"),
            new(Name: "T3.Core.Operator"),
            new(Name: "T3.Core.Operator.Attributes"),
            new(Name: "T3.Core.Operator.Slots"),
            new(Name: "T3.Core.DataTypes"),
            new(Name: "T3.Core.Operator.Interfaces"),
            new(Name: "T3.Core.Resource"),

            // The graphics facade's types, which replaced SharpDX's
            new(Name: "T3.Graphics.Compat.Buffer", Alias: "Buffer"),
            new(Name: "T3.Graphics.Compat.ShaderResourceView", Alias: "ShaderResourceView"),
            new(Name: "T3.Graphics.Compat.UnorderedAccessView", Alias: "UnorderedAccessView"),
            new(Name: "T3.Graphics.Compat.CullMode", Alias: "CullMode"),
            new(Name: "T3.Graphics.Compat.FillMode", Alias: "FillMode"),
            new(Name: "T3.Graphics.Compat.TextureAddressMode", Alias: "TextureAddressMode"),
            new(Name: "T3.Graphics.Compat.Filter", Alias: "Filter"),
            new(Name: "T3.Graphics.Format", Alias: "Format"),
            new(Name: "T3.Graphics.Compat.Texture2DDescription", Alias: "Texture2DDescription"),
            new(Name: "T3.Graphics.Compat.Texture3DDescription", Alias: "Texture3DDescription"),
            new(Name: "T3.Graphics.Compat.RenderTargetBlendDescription", Alias: "RenderTargetBlendDescription"),
            new(Name: "T3.Graphics.Compat.SamplerState", Alias: "SamplerState"),
            new(Name: "T3.Graphics.Compat.UnorderedAccessViewBufferFlags", Alias: "UnorderedAccessViewBufferFlags"),
            new(Name: "T3.Graphics.ScissorRect", Alias: "ScissorRect"),
            new(Name: "T3.Graphics.Viewport", Alias: "Viewport"),
            new(Name: "T3.Graphics.Compat.ResourceUsage", Alias: "ResourceUsage"),
            new(Name: "T3.Graphics.Compat.ResourceOptionFlags", Alias: "ResourceOptionFlags"),
            new(Name: "T3.Graphics.Compat.InputLayout", Alias: "InputLayout"),
            new(Name: "T3.Graphics.Compat.PrimitiveTopology", Alias: "PrimitiveTopology"),
            new(Name: "T3.Graphics.Compat.BlendState", Alias: "BlendState"),
            new(Name: "T3.Graphics.Compat.StateGroups", Alias: "StateGroups"),
            new(Name: "T3.Graphics.Compat.Comparison", Alias: "Comparison"),
            new(Name: "T3.Graphics.Compat.BlendOption", Alias: "BlendOption"),
            new(Name: "T3.Graphics.Compat.BlendOperation", Alias: "BlendOperation"),
            new(Name: "T3.Graphics.Compat.BindFlags", Alias: "BindFlags"),
            new(Name: "T3.Graphics.Compat.ColorWriteMaskFlags", Alias: "ColorWriteMaskFlags"),
            new(Name: "T3.Graphics.Compat.CpuAccessFlags", Alias: "CpuAccessFlags"),
            new(Name: "T3.Graphics.Compat.DepthStencilView", Alias: "DepthStencilView"),
            new(Name: "T3.Graphics.Compat.DepthStencilState", Alias: "DepthStencilState"),
            new(Name: "T3.Graphics.Compat.RenderTargetView", Alias: "RenderTargetView"),
            new(Name: "T3.Graphics.Compat.RasterizerState", Alias: "RasterizerState"),

            // T3 types
            new(Name: "T3.Core.DataTypes.Point", Alias: "Point"),
            new(Name: "T3.Core.DataTypes.Texture2D", Alias: "Texture2D"),
            new(Name: "T3.Core.DataTypes.Texture3D", Alias: "Texture3D"),
            new(Name: "System.Numerics.Vector2", Alias: "Vector2"),
            new(Name: "System.Numerics.Vector3", Alias: "Vector3"),
            new(Name: "System.Numerics.Vector4", Alias: "Vector4"),
            new(Name: "System.Numerics.Matrix4x4", Alias: "Matrix4x4"),
            new(Name: "System.Numerics.Quaternion", Alias: "Quaternion"),
            new(Name: "T3.Core.DataTypes.Vector.Int2", Alias: "Int2"),
            new(Name: "T3.Core.DataTypes.Vector.Int3", Alias: "Int3"),
            new(Name: "T3.Core.DataTypes.Vector.Int4", Alias: "Int4"),
            new(Name: "T3.Core.Resource.ResourceManager", Alias: "ResourceManager"),
            new(Name: "T3.Core.DataTypes.ComputeShader", Alias: "ComputeShader"),
            new(Name: "T3.Core.DataTypes.PixelShader", Alias: "PixelShader"),
            new(Name: "T3.Core.DataTypes.VertexShader", Alias: "VertexShader"),
            new(Name: "T3.Core.DataTypes.GeometryShader", Alias: "GeometryShader")
        ];
}

#region CsProjectFile Xml Tag Types
internal enum PropertyType
{
    RootNamespace,
    TargetFramework,
    DisableTransitiveProjectReferences,
    VersionPrefix,
    Nullable,
    HomeGuid,
    PackageId,
    EditorVersion,
    AssemblyName,
    IsEditorOnly,
    ImplicitUsings,
    Deterministic, 
    OutputPath,
    IsArchived,
    ProjectFormatVersion,
    TixlExtensionId,
    Title,
    Description,
    PackageLicenseExpression,
}

internal enum ItemType
{
    ProjectReference,
    PackageReference,
    DllReference,

    /// <summary>
    /// Not technically a type seen in MSBuild, but used in T3 to refer to assemblies references from the t3 editor at runtime
    /// using <see cref="ProjectSetup.EnvironmentVariableName"/>. See <see cref="ProjectXml._itemTypeNames"/>.
    /// </summary>
    EditorReference,
    OperatorPackage,
    Content
}

internal enum MetadataTagType
{
    Include,
    Exclude,
    Link,
    CopyToOutputDirectory,
    Private,
    Label,
}
#endregion CsProjectFile Xml Tag Types
#region Utility Types for consistent handling
internal readonly record struct TagValue(MetadataTagType Tag, string Value, bool AddAsAttribute);

internal readonly struct Reference(ItemType type, string include, params TagValue[]? tags)
{
    public readonly ItemType Type = type;

    public readonly string Include = type == ItemType.EditorReference
                                         ? Path.Combine(ProjectXml.UnevaluatedVariable(ProjectSetup.EnvironmentVariableName), include)
                                         : include;

    public readonly TagValue[] Tags = tags ?? Array.Empty<TagValue>();
}

internal readonly record struct Condition(string ConditionVarName, string RequiredValue, bool IfEqual)
{
    public override string ToString() => $"'{ProjectXml.UnevaluatedVariable(ConditionVarName)}' {(IfEqual ? "==" : "!=")} '{RequiredValue}'";
}

internal readonly record struct ContentInclude
{
    public ContentInclude(string include, string? linkDirectory = null, string copyMode = "PreserveNewest", params string?[]? exclude)
    {
        _include = new TagValue(MetadataTagType.Include, include, true);

        linkDirectory = linkDirectory == null ? "" : linkDirectory + '/';
        _link = new TagValue(MetadataTagType.Link, linkDirectory + @"%(RecursiveDir)%(Filename)%(Extension)", false);

        _exclude = exclude is { Length: > 0 }
                       ? new TagValue(MetadataTagType.Exclude, string.Join(";", exclude), true)
                       : null;

        _copyMode = new TagValue(MetadataTagType.CopyToOutputDirectory, copyMode, true);
    }

    public IEnumerable<TagValue> GetTags()
    {
        yield return _link;
        yield return _copyMode;
    }

    public bool TryGetExclude([NotNullWhen(true)] out string? exclude)
    {
        exclude = _exclude?.Value;
        return _exclude is not null;
    }

    public string Include => _include.Value;
    private readonly TagValue _include;
    private readonly TagValue? _exclude;
    private readonly TagValue _link;
    private readonly TagValue _copyMode;

    public readonly record struct Group(Condition? Condition, params ContentInclude[] Content);
}
#endregion Utility Types for consistent handling