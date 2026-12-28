#nullable enable
using Lib.Utils;

namespace Lib.geometry.generate;

/// <summary>
/// Extrudes the polygons of a Geometry along their normals, with quad walls. KeepTogether extrudes neighboring faces
/// whose normals differ by at most NormalThreshold as one group with walls only around its border; Individual extrudes
/// every face on its own. Without the start cap, extrusions share the points at their start, so they connect to one
/// surface. Faces outside the Selection are copied unchanged. Inset and Scale taper the extrusion along the Profile,
/// TwistAngle twists it, and every Depth gives the same faces. SetCap and SetSides name the attributes that mark the moved faces and the walls,
/// and SetPosition stores where along the extrusion a point is. Curves stay as they are; use [ExtrudeCurves] for them.
/// </summary>
[Guid("64b69f74-aeb3-4775-8fa7-8e676f50a898")]
internal sealed class ExtrudeFaces : Instance<ExtrudeFaces>, IStatusProvider, ICustomDropdownHolder
{
    [Output(Guid = "5519e1de-c1d5-41c3-ad6f-e32e0c7f689d")]
    public readonly Slot<Geometry?> Result = new();

    public ExtrudeFaces()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var depth = Depth.GetValue(context);
        var depthAttribute = DepthFromAttribute.GetValue(context);
        var positionAttribute = SetPosition.GetValue(context)?.Trim() ?? string.Empty;
        var capAttribute = SetCap.GetValue(context)?.Trim() ?? string.Empty;
        var sideAttribute = SetSides.GetValue(context)?.Trim() ?? string.Empty;
        var keepTogether = (Modes)Mode.GetValue(context) == Modes.KeepTogether;
        var normalThreshold = Math.Clamp(NormalThreshold.GetValue(context), 0f, 180f);
        var options = new GeometryExtrusionBuilder.Options(Math.Clamp(Segments.GetValue(context), 1, 64),
                                                           Distribution.GetValue(context),
                                                           Scale.GetValue(context),
                                                           Inset.GetValue(context),
                                                           Profile.GetValue(context),
                                                           TwistAngle.GetValue(context) * MathF.PI / 180f,
                                                           StartCap.GetValue(context),
                                                           EndCap.GetValue(context),
                                                           Sides.GetValue(context));
        _statusMessage = string.Empty;
        _lastSource = source;

        if (source == null || source.PrimitiveCount == 0)
        {
            Result.Value = null;
            return;
        }

        CollectFaceNormals(source);
        CollectDepthFactors(source, depthAttribute);
        var selectionValue = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);
        _selection.Collect(source, AttributeDomain.Primitive, selectionValue);
        if (_selection.MissingName.Length > 0)
            _statusMessage = $"No float attribute '{_selection.MissingName}'; nothing is extruded.";

        _builder.Begin(source, options);
        if (_statusMessage.Length == 0 && _builder.IsProfileFlat && (options.Inset != 0 || options.EndScale != 1))
            _statusMessage = "Inset and Scale have no effect because Profile stays at 1.\nLet the curve fall to 0, or reset it.";

        var minCos = normalThreshold <= 0f ? 1f - 1e-6f : MathF.Cos(normalThreshold * MathF.PI / 180f);
        _partSources.Clear();
        var hasParts = source.Parts.Length > 0;
        var partCount = hasParts ? source.Parts.Length : 1;
        for (var partIndex = 0; partIndex < partCount; partIndex++)
        {
            var part = hasParts ? source.Parts[partIndex] : new PrimitivePart(0, source.PrimitiveCount, Vector3.Zero, 0, 0);
            var partEnd = part.PrimitiveStart + part.PrimitiveCount;
            var outputStart = _builder.PrimitiveCount;
            CollectUnselectedFaces(part.PrimitiveStart, partEnd);
            _builder.AddUnchangedFaces(_group, _faceNormals);
            for (var face = part.PrimitiveStart; face < partEnd; face++)
            {
                if (_isDone[face])
                    continue;

                CollectGroup(source, part.PrimitiveStart, partEnd, face, keepTogether, minCos);
                var factor = 0f;
                foreach (var groupFace in _group)
                    factor = MathF.Max(factor, _depthFactors[groupFace]);

                _builder.AddGroup(_group, _faceNormals, depth * factor);
            }

            var count = _builder.PrimitiveCount - outputStart;
            if (count == 0)
                continue;

            _builder.AddPart(new PrimitivePart(outputStart, count, part.Pivot, part.Id, part.SeedIndex), partIndex);
            _partSources.Add(partIndex);
        }

        if (_builder.PrimitiveCount == 0)
        {
            _statusMessage = options is { StartCap: false, EndCap: false, Sides: false }
                                 ? "StartCap, EndCap and Sides are all off."
                                 : "No polygons to extrude.";
            if (!source.HasCurves())
            {
                Result.Value = null;
                return;
            }
        }

        // A Selection without any selected face would silently disable the ops that follow
        if (!options.EndCap && GeometryAttributeChoices.WritesSelection(capAttribute))
            capAttribute = string.Empty;

        if (!options.Sides && GeometryAttributeChoices.WritesSelection(sideAttribute))
            sideAttribute = string.Empty;

        if (positionAttribute.Length > 0 && (IsSameName(positionAttribute, capAttribute) || IsSameName(positionAttribute, sideAttribute)))
        {
            _statusMessage = $"'{positionAttribute}' is set for both points and faces. Use different names in Set Attributes.";
            positionAttribute = string.Empty;
        }

        _builder.Finish(positionAttribute, capAttribute, sideAttribute);
        Result.Value = _passThrough.AddCurves(_builder.Output, source, _partSources);
    }

    private static bool IsSameName(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Normals of all polygons; curves and polygons without an area are marked as done.</summary>
    private void CollectFaceNormals(Geometry source)
    {
        var primitiveCount = source.PrimitiveCount;
        if (_faceNormals.Length < primitiveCount)
        {
            _faceNormals = new Vector3[primitiveCount];
            _isDone = new bool[primitiveCount];
            _depthFactors = new float[primitiveCount];
        }

        for (var face = 0; face < primitiveCount; face++)
        {
            var normal = Vector3.Zero;
            if (source.PrimitiveKind[face] == PrimitiveKinds.Polygon)
            {
                normal = PolygonTriangulator.GetFaceNormal(source.Positions, source.VertexPoints, source.PrimitiveVertexOffsets[face],
                                                           source.PrimitiveVertexOffsets[face + 1]);
            }

            _isDone[face] = normal.LengthSquared() <= 1e-20f;
            _faceNormals[face] = _isDone[face] ? Vector3.Zero : Vector3.Normalize(normal);
        }
    }

    private void CollectDepthFactors(Geometry source, string? attributeName)
    {
        if (!string.IsNullOrWhiteSpace(attributeName))
        {
            if (_pointWeights.Length < source.PointCount)
                _pointWeights = new float[source.PointCount];

            if (GeometryElements.TryGetWeights(source, AttributeDomain.Primitive, attributeName, _depthFactors, _pointWeights))
                return;

            _statusMessage = $"No float attribute '{attributeName}'; every face uses Depth.";
        }

        Array.Fill(_depthFactors, 1, 0, source.PrimitiveCount);
    }

    /// <summary>The unselected faces of a part, marked as done.</summary>
    private void CollectUnselectedFaces(int partStart, int partEnd)
    {
        _group.Clear();
        for (var face = partStart; face < partEnd; face++)
        {
            if (_isDone[face] || _selection.IsSelected(face))
                continue;

            _isDone[face] = true;
            _group.Add(face);
        }
    }

    /// <summary>The face itself, or the faces connected to it over edges flatter than the threshold.</summary>
    private void CollectGroup(Geometry source, int partStart, int partEnd, int firstFace, bool keepTogether, float minCos)
    {
        _group.Clear();
        _group.Add(firstFace);
        _isDone[firstFace] = true;
        if (!keepTogether)
            return;

        var edges = source.Edges;
        for (var index = 0; index < _group.Count; index++)
        {
            var face = _group[index];
            for (var corner = source.PrimitiveVertexOffsets[face]; corner < source.PrimitiveVertexOffsets[face + 1]; corner++)
            {
                var edge = edges.Edges[edges.CornerEdgeIndices[corner]];
                var other = edge.Face0 == face ? edge.Face1 : edge.Face0;
                if (other < partStart || other >= partEnd || _isDone[other] || Vector3.Dot(_faceNormals[face], _faceNormals[other]) < minCos)
                    continue;

                _isDone[other] = true;
                _group.Add(other);
            }
        }
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return string.IsNullOrEmpty(_statusMessage) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    }

    public string GetStatusMessage() => _statusMessage;

    #region ICustomDropdownHolder - float attributes of the last input
    string ICustomDropdownHolder.GetValueForInput(Guid inputId)
    {
        return inputId == Selection.Input.InputDefinition.Id
                   ? GeometryAttributeChoices.GetSelectionDisplayValue(Selection.GetCurrentValue(), _lastSource)
                   : DepthFromAttribute.GetCurrentValue();
    }

    IEnumerable<string> ICustomDropdownHolder.GetOptionsForInput(Guid inputId)
    {
        return inputId == Selection.Input.InputDefinition.Id
                   ? GeometryAttributeChoices.GetSelectionOptions(_lastSource)
                   : GeometryAttributeChoices.GetAttributeNames(_lastSource, null, floatsOnly: true);
    }

    void ICustomDropdownHolder.HandleResultForInput(Guid inputId, string? selected, bool isAListItem)
    {
        if (selected == null)
            return;

        if (inputId == DepthFromAttribute.Input.InputDefinition.Id)
            DepthFromAttribute.SetTypedInputValue(selected);
        else if (inputId == Selection.Input.InputDefinition.Id)
            Selection.SetTypedInputValue(GeometryAttributeChoices.ToSelectionValue(selected));
    }
    #endregion

    private enum Modes
    {
        KeepTogether,
        Individual,
    }

    private readonly GeometryExtrusionBuilder _builder = new();
    private readonly GeometrySelection _selection = new();
    private readonly GeometryPassThrough _passThrough = new();
    private readonly List<int> _group = [];

    /** Per output part: its index in the source. */
    private readonly List<int> _partSources = [];

    private Vector3[] _faceNormals = [];
    private float[] _depthFactors = [];
    private float[] _pointWeights = [];

    /** Faces that belong to a group already or can't be extruded. */
    private bool[] _isDone = [];

    private Geometry? _lastSource;
    private string _statusMessage = string.Empty;

        [Input(Guid = "2d7529ce-dca5-4bc4-a4df-682482ea1ff2")]
        public readonly InputSlot<T3.Core.DataTypes.Geometry> Geometry = new InputSlot<T3.Core.DataTypes.Geometry>();

        [Input(Guid = "5a2f8e17-0b9d-4c64-83a1-d7e60f4b9c28")]
        public readonly InputSlot<string> Selection = new InputSlot<string>();

        [Input(Guid = "032ecbda-2acb-4c8a-8a9d-dd569b87779c")]
        public readonly InputSlot<float> Depth = new InputSlot<float>();

        [Input(Guid = "b94f2c70-6d1e-4a83-9e57-0c8a3f61d2b5")]
        public readonly InputSlot<string> DepthFromAttribute = new InputSlot<string>();

        [Input(Guid = "4c1e8d73-95b2-4fa6-8d30-b7a2e5c60f19")]
        public readonly InputSlot<float> Inset = new InputSlot<float>();

        [Input(Guid = "1b6d94e2-7a3c-4f58-b0c9-5e82d1f7a463")]
        public readonly InputSlot<float> Scale = new InputSlot<float>();

        [Input(Guid = "81c6e4f9-a35b-4d20-97fe-5b0d2c7a8e36", MappedType = typeof(Modes))]
        public readonly InputSlot<int> Mode = new InputSlot<int>();

        [Input(Guid = "0cac2990-cb3e-4f52-9877-a9fc99d6ecb5")]
        public readonly InputSlot<float> NormalThreshold = new InputSlot<float>();

        [Input(Guid = "21db3864-f5b2-4b68-94c9-2a585a32d54e")]
        public readonly InputSlot<int> Segments = new InputSlot<int>();

        [Input(Guid = "88bb2788-b55e-4a22-a3f6-eb83c2eaa1dc")]
        public readonly InputSlot<System.Numerics.Vector2> Distribution = new InputSlot<System.Numerics.Vector2>();

        [Input(Guid = "cc5beeab-8eeb-43e7-b76a-dc27d496559e")]
        public readonly InputSlot<T3.Core.DataTypes.Curve> Profile = new InputSlot<T3.Core.DataTypes.Curve>();

        [Input(Guid = "6fd80b3a-19e5-4c72-b4d6-a27e05c8f913")]
        public readonly InputSlot<float> TwistAngle = new InputSlot<float>();

        [Input(Guid = "cb2d2b98-f070-4817-af43-1b8174267153")]
        public readonly InputSlot<bool> StartCap = new InputSlot<bool>();

        [Input(Guid = "4a86f5d9-a6cd-4343-8e07-051aaa53d15f")]
        public readonly InputSlot<bool> EndCap = new InputSlot<bool>();

        [Input(Guid = "7fde32fa-85c5-4afe-94b8-b544e1571546")]
        public readonly InputSlot<bool> Sides = new InputSlot<bool>();

        [Input(Guid = "d18f3b6a-72c4-4e59-a0b7-95e2c46f7d01")]
        public readonly InputSlot<string> SetCap = new InputSlot<string>();

        [Input(Guid = "f5c9027d-1e6b-43a8-8d92-3b70e4a8c516")]
        public readonly InputSlot<string> SetSides = new InputSlot<string>();

        [Input(Guid = "3e7a51d8-c2f4-4b96-8a0d-f51b9e6c4d27")]
        public readonly InputSlot<string> SetPosition = new InputSlot<string>();
}
