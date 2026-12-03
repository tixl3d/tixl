#nullable enable
using System.Globalization;
using System.Text.Json;
using Microsoft.VisualBasic.FileIO;
using T3.Core.Resource;
using T3.Core.Resource.Assets;
using T3.Core.Stats;
using T3.Core.Utils;

namespace Lib.point.io;

/// <summary>
///     Converts point data from CSV or JSON files into a GPU structured buffer of <see cref="Point" /> objects.
///     It supports custom column mapping for CSV files and can export the converted points back to CSV or JSON.
/// </summary>
[Guid("a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d")]
public sealed class DataPointConverter : Instance<DataPointConverter>, IStatusProvider, ICustomDropdownHolder
{
    [Input(Guid = "3c4d5e6f-7a8b-4c1d-8e9f-3a4b5c6d7e8f")]
    public readonly InputSlot<bool> Convert = new();

    [Input(Guid = "1a2b3c4d-5e6f-4a1b-8c9d-1e2f3a4b5c6d")]
    public readonly InputSlot<string> FilePath = new("points.json");

    [Input(Guid = "2b3c4d5e-6f7a-4b1c-9d8e-2f3a4b5c6d7e")]
    public readonly InputSlot<string> ExportFilePath = new("exported_points.json");

    [Input(Guid = "4d5e6f7a-8b9c-4d1e-9f8a-4b5c6d7e8f9a")]
    public readonly InputSlot<bool> Export = new();

    [Input(Guid = "4c7e6d5a-8f9b-4c1d-9e2a-3b4c5d6e7f8a")]
    public readonly InputSlot<string> PositionX = new("Position X");

    [Input(Guid = "5d6f7a8b-9c1d-4e2f-8a3b-5c4d6e7f8a9b")]
    public readonly InputSlot<string> PositionY = new("Position Y");

    [Input(Guid = "6e5a4b3c-9d2e-4f3a-8b4c-5d6e7f8a9b1c")]
    public readonly InputSlot<string> PositionZ = new("Position Z");

    [Input(Guid = "c4e5f6a7-b8c9-4d0e-8f2a-9b8c7d6e5f4d")]
    public readonly InputSlot<string> RotationW = new("Rotation W");

    [Input(Guid = "7f4b5c6d-8e3f-4a1b-9c2d-3e4f5a6b7c8d")]
    public readonly InputSlot<string> RotationX = new("Rotation X");

    [Input(Guid = "8a3c2d1e-9f4a-4b5c-d6e7-f8a9b0c1d2e3")]
    public readonly InputSlot<string> RotationY = new("Rotation Y");

    [Input(Guid = "9b2d3e4f-5a6b-4c7d-8e9f-0a1b2c3d4e5f")]
    public readonly InputSlot<string> RotationZ = new("Rotation Z");

    [Input(Guid = "a2c1e3d4-f5a6-4b7c-8d9e-0f1a2b3c4d5e")]
    public readonly InputSlot<string> ScaleX = new("Scale X");

    [Input(Guid = "b3d4e5f6-a7b8-4c9d-2e1f-0a9b8c7d6e5f")]
    public readonly InputSlot<string> ScaleY = new("Scale Y");

    [Input(Guid = "c4e5f6a7-b8c9-4d0e-8f2a-9b8c7d6e5f4c")]
    public readonly InputSlot<string> ScaleZ = new("Scale Z");

    [Input(Guid = "43FE8337-005B-48A0-BCCF-2BCBF8EBCBFF")]
    public readonly InputSlot<string> ColorR = new("Red");

    [Input(Guid = "30D0FE6B-685A-4C3C-8D1F-3F848EB5436E")]
    public readonly InputSlot<string> ColorG = new("Green");

    [Input(Guid = "D8120DC4-72C3-4711-AE4F-F107BEF344E5")]
    public readonly InputSlot<string> ColorB = new("Blue");

    [Input(Guid = "A5425444-C1B7-4C84-8781-51A188E2172F")]
    public readonly InputSlot<string> ColorA = new("Alpha");

    [Input(Guid = "7CA9DC6C-4D15-4C54-9416-D5CF8FCF32F1")]
    public readonly InputSlot<bool> ColorIsZeroTo255 = new();

    [Input(Guid = "d5f6a7b8-c9d0-4e1f-2a3b-8c7d6e5f4a3b")]
    public readonly InputSlot<string> F1 = new("F1");

    [Input(Guid = "17106EF9-EEFC-4E90-A0EB-42BA0FA6EC54")]
    public readonly InputSlot<string> F2 = new("F2");

    [Output(Guid = "5e6f7a8b-9c1d-4e2f-8a3b-5c4d6e7f8a9b")]
    public readonly Slot<BufferWithViews?> PointBuffer = new();

    public DataPointConverter()
    {
        _parsedData = new Resource<ParsedData>(FilePath, TryLoad);
        _parsedData.AddDependentSlots(PointBuffer);
        _parsedData.Changed += OnParsedDataChanged;
        PointBuffer.UpdateAction += Update;
        Convert.UpdateAction += OnConvertTrigger;
    }

    IStatusProvider.StatusLevel IStatusProvider.GetStatusLevel() => _status.Level;

    string? IStatusProvider.GetStatusMessage() => _status.Message;

    private void OnConvertTrigger(EvaluationContext context)
    {
        _parsedData.MarkFileAsChanged();
    }

    private void OnParsedDataChanged()
    {
        lock (_headerLock)
        {
            _headerVersion++;
            _headerSourcePath = string.Empty;
            _columnOptions = EmptyColumnOptions;
        }
    }

    private void Update(EvaluationContext context)
    {
        try
        {
            PullTrigger(Convert, ref _convertTriggered, context);

            // The resource pulls the path slot itself; reading it first would clear the dirty flag
            // and make the resource keep its previous address.
            var data = _parsedData.GetValue(context);
            var filePath = FilePath.Value ?? string.Empty;
            var mapping = ResolveMapping(context);

            if (data == null)
            {
                ClearOutputs();

                if (string.IsNullOrWhiteSpace(filePath))
                {
                    this.ClearErrorState();
                    SetStatus("No file selected.", IStatusProvider.StatusLevel.Notice);
                }
                else
                {
                    if (!OperatorDiagnostics.TryGetOwnProblem(this, out _))
                    {
                        this.LogErrorState($"Failed to read file '{filePath}'.");
                    }

                    SetStatus($"Failed to read file '{filePath}'.", IStatusProvider.StatusLevel.Error);
                }
            }
            else if (!ReferenceEquals(data, _appliedData)
                     || !mapping.Equals(_appliedMapping))
            {
                var points = BuildPoints(data, mapping);
                UpdateGpuBufferWithPoints(ref _pointBuffer, points);
                _lastConvertedPoints = points;
                _appliedData = data;
                _appliedMapping = mapping;
                this.ClearErrorState();
                PublishColumnOptions(data);

                SetStatus(points.Count == 0
                              ? "The file has no data rows."
                              : $"Loaded {points.Count} points.",
                          points.Count == 0
                              ? IStatusProvider.StatusLevel.Warning
                              : IStatusProvider.StatusLevel.Success);
            }

            if (PullTrigger(Export, ref _exportTriggered, context))
            {
                ExportFile(context);
            }

            PointBuffer.Value = _pointBuffer;
        }
        catch (Exception exception)
        {
            ClearOutputs();
            this.LogErrorState($"Failed to convert data: {exception.Message}");
            SetStatus($"Failed to convert data: {exception.Message}", IStatusProvider.StatusLevel.Error);
            PointBuffer.Value = _pointBuffer;
        }
    }

    private void ClearOutputs()
    {
        UpdateGpuBufferWithPoints(ref _pointBuffer, new List<Point>());
        _lastConvertedPoints = null;
        _appliedData = null;
    }

    private bool TryLoad(FileResource file, ParsedData? currentValue,
                         [NotNullWhen(true)] out ParsedData? newValue,
                         [NotNullWhen(false)] out string? failureReason)
    {
        newValue = null;
        if (!file.TryOpenFileStream(out var stream, out failureReason, FileAccess.Read))
        {
            return false;
        }

        try
        {
            using var fileStream = stream;
            var extension = Path.GetExtension(file.AbsolutePath).ToLowerInvariant();
            switch (extension)
            {
                case ".csv":
                    newValue = LoadCsv(fileStream);
                    return true;
                case ".json":
                    newValue = LoadJson(fileStream);
                    return true;
                default:
                    failureReason = $"Unsupported file format '{extension}'. Please use .csv or .json.";
                    return false;
            }
        }
        catch (Exception exception)
        {
            failureReason = $"Failed to parse '{file.AbsolutePath}': {exception.Message}";
            newValue = null;
            return false;
        }
    }

    private void ExportFile(EvaluationContext context)
    {
        var filePath = ExportFilePath.GetValue(context);
        if (string.IsNullOrWhiteSpace(filePath))
        {
            Log.Warning("Export file path is empty.", this);
            return;
        }

        if (_lastConvertedPoints == null || _lastConvertedPoints.Count == 0)
        {
            Log.Warning("No points available to export. Please convert data first.", this);
            return;
        }

        if (!AssetRegistry.TryResolveAddressForWriting(filePath, this, out var resolvedFilePath, out var failureReason))
        {
            Log.Warning($"Can't export: {failureReason}", this);
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(resolvedFilePath)!);
            var extension = Path.GetExtension(resolvedFilePath).ToLowerInvariant();
            Log.Debug($"Starting export to '{resolvedFilePath}'...", this);

            switch (extension)
            {
                case ".json":
                    SaveToJson(resolvedFilePath, _lastConvertedPoints);
                    break;
                case ".csv":
                    SaveToCsv(resolvedFilePath, _lastConvertedPoints);
                    break;
                default:
                    throw new NotSupportedException($"Unsupported export format '{extension}'. Please use .csv or .json.");
            }

            SetStatus($"Exported {_lastConvertedPoints.Count} points.", IStatusProvider.StatusLevel.Success);
        }
        catch (Exception exception)
        {
            this.LogErrorState($"Failed to export data: {exception.Message}");
            SetStatus($"Failed to export data: {exception.Message}", IStatusProvider.StatusLevel.Error);
        }
    }













    private ColumnMapping ResolveMapping(EvaluationContext context)
    {
        return new ColumnMapping(GetMapping(PositionX, context, "PosX"),
                                 GetMapping(PositionY, context, "PosY"),
                                 GetMapping(PositionZ, context, "PosZ"),
                                 GetMapping(RotationX, context, "RotX"),
                                 GetMapping(RotationY, context, "RotY"),
                                 GetMapping(RotationZ, context, "RotZ"),
                                 GetMapping(RotationW, context, "RotW"),
                                 GetMapping(F1, context, "F1"),
                                 GetMapping(F2, context, "F2"),
                                 GetMapping(ScaleX, context, "ScaleX"),
                                 GetMapping(ScaleY, context, "ScaleY"),
                                 GetMapping(ScaleZ, context, "ScaleZ"),
                                 GetMapping(ColorR, context, "Red"),
                                 GetMapping(ColorG, context, "Green"),
                                 GetMapping(ColorB, context, "Blue"),
                                 GetMapping(ColorA, context, "Alpha"),
                                 ColorIsZeroTo255.GetValue(context));
    }

    private static string GetMapping(InputSlot<string> slot, EvaluationContext context, string fallback)
    {
        var value = slot.GetValue(context);
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private static bool PullTrigger(InputSlot<bool> slot, ref bool latch, EvaluationContext context)
    {
        var triggered = slot.GetValue(context);
        if (slot.HasInputConnections || (slot.DirtyFlag.Trigger & DirtyFlagTrigger.Animated) != 0)
        {
            return MathUtils.WasTriggered(triggered, ref latch);
        }

        latch = false;
        if (!triggered)
            return false;

        slot.SetTypedInputValue(false);
        slot.DirtyFlag.Clear();
        return true;
    }


    private void UpdateGpuBufferWithPoints(ref BufferWithViews? buffer, List<Point> list)
    {
        var count = list.Count;
        var currentCount = buffer?.Buffer != null ? buffer.Buffer.Description.SizeInBytes / Point.Stride : 0;

        if (count != currentCount)
        {
            buffer?.Dispose();
            buffer = null;
        }

        if (count == 0) return;

        var array = list.ToArray();
        if (buffer == null)
        {
            buffer = new BufferWithViews();
            ResourceManager.SetupStructuredBuffer(array, Point.Stride * count, Point.Stride, ref buffer.Buffer);
            ResourceManager.CreateStructuredBufferSrv(buffer.Buffer, ref buffer.Srv);
            ResourceManager.CreateStructuredBufferUav(buffer.Buffer, UnorderedAccessViewBufferFlags.None, ref buffer.Uav);
        }
        else if (buffer.Buffer != null)
        {
            ResourceManager.Device.ImmediateContext.UpdateSubresource(array, buffer.Buffer);
        }
    }

    string? ICustomDropdownHolder.GetValueForInput(Guid inputId)
    {
        return GetMappingSlot(inputId)?.Value ?? string.Empty;
    }

    IEnumerable<string> ICustomDropdownHolder.GetOptionsForInput(Guid inputId)
    {
        var path = FilePath.Value ?? string.Empty;
        if (!string.Equals(path, _headerSourcePath, StringComparison.Ordinal))
        {
            LoadHeaderOptions(path);
        }

        // Published as a whole and never mutated, so the UI can enumerate it while evaluation updates it.
        return _columnOptions;
    }

    void ICustomDropdownHolder.HandleResultForInput(Guid inputId, string? selected, bool isAListItem)
    {
        var slot = GetMappingSlot(inputId);
        if (slot == null || selected == null)
        {
            return;
        }

        slot.SetTypedInputValue(selected == NoColumnOption ? string.Empty : selected);
    }

    private InputSlot<string>? GetMappingSlot(Guid inputId)
    {
        if (inputId == PositionX.Id) return PositionX;
        if (inputId == PositionY.Id) return PositionY;
        if (inputId == PositionZ.Id) return PositionZ;
        if (inputId == RotationW.Id) return RotationW;
        if (inputId == RotationX.Id) return RotationX;
        if (inputId == RotationY.Id) return RotationY;
        if (inputId == RotationZ.Id) return RotationZ;
        if (inputId == ScaleX.Id) return ScaleX;
        if (inputId == ScaleY.Id) return ScaleY;
        if (inputId == ScaleZ.Id) return ScaleZ;
        if (inputId == ColorR.Id) return ColorR;
        if (inputId == ColorG.Id) return ColorG;
        if (inputId == ColorB.Id) return ColorB;
        if (inputId == ColorA.Id) return ColorA;
        if (inputId == F1.Id) return F1;
        if (inputId == F2.Id) return F2;
        return null;
    }

    /// <summary>
    /// Reads the first CSV record for the dropdown when the file has not been loaded yet.
    /// Failures are cached as an empty list, so a missing file is not reopened every frame.
    /// </summary>
    private void LoadHeaderOptions(string path)
    {
        int version;
        lock (_headerLock)
        {
            version = ++_headerVersion;
            _headerSourcePath = path;
        }

        var options = EmptyColumnOptions;
        var hasResult = false;

        if (string.IsNullOrWhiteSpace(path))
        {
            hasResult = true;
        }
        else if (TryGetFilePath(path, out var resolvedPath))
        {
            try
            {
                using var stream = new FileStream(resolvedPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                using var parser = new TextFieldParser(stream)
                                       {
                                           TextFieldType = FieldType.Delimited,
                                           Delimiters = [","],
                                           HasFieldsEnclosedInQuotes = true,
                                           TrimWhiteSpace = false,
                                       };

                if (parser.ReadFields() is { } header)
                {
                    options = BuildColumnOptions(header);
                }

                hasResult = true;
            }
            catch
            {
                // The evaluation pass reports unreadable files; the dropdown stays empty until then.
            }
        }

        lock (_headerLock)
        {
            if (version != _headerVersion || !string.Equals(_headerSourcePath, path, StringComparison.Ordinal))
            {
                return;
            }

            if (hasResult)
            {
                _columnOptions = options;
            }
            else
            {
                _headerSourcePath = string.Empty;
            }
        }
    }

    private void PublishColumnOptions(ParsedData data)
    {
        var options = BuildColumnOptions(data.Headers);
        lock (_headerLock)
        {
            _headerVersion++;
            _headerSourcePath = FilePath.Value ?? string.Empty;
            _columnOptions = options;
        }
    }

    private static string[] BuildColumnOptions(IReadOnlyList<string> headers)
    {
        var options = new List<string>(headers.Count + 1) { NoColumnOption };
        for (var i = 0; i < headers.Count; i++)
        {
            var header = NormalizeHeader(headers[i]);
            if (header.Length > 0)
            {
                options.Add(header);
            }
        }

        return options.ToArray();
    }

    private void SetStatus(string message, IStatusProvider.StatusLevel level)
    {
        var status = _status;
        if (status.Level == level && string.Equals(status.Message, message, StringComparison.Ordinal))
            return;

        _status = new StatusSnapshot(message, level);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pointBuffer?.Dispose();
            _pointBuffer = null;
            _lastConvertedPoints = null;
        }

        base.Dispose(disposing);
    }



    private readonly Resource<ParsedData> _parsedData;

    // Read by the UI thread; replaced as a whole, never mutated.
    private readonly object _headerLock = new();
    private volatile string[] _columnOptions = EmptyColumnOptions;
    private volatile string _headerSourcePath = string.Empty;
    private int _headerVersion;

    private ParsedData? _appliedData;
    private ColumnMapping _appliedMapping;
    private List<Point>? _lastConvertedPoints;
    private BufferWithViews? _pointBuffer;
    private bool _convertTriggered;
    private bool _exportTriggered;
    private volatile StatusSnapshot _status = new("Not converted yet.", IStatusProvider.StatusLevel.Notice);

    private const string NoColumnOption = "(none)";
    private static readonly string[] EmptyColumnOptions = [NoColumnOption];

    private static ParsedData LoadCsv(Stream stream)
    {
        var result = new ParsedData();
        using var parser = new TextFieldParser(stream)
                               {
                                   TextFieldType = FieldType.Delimited,
                                   Delimiters = [","],
                                   HasFieldsEnclosedInQuotes = true,
                                   TrimWhiteSpace = false,
                               };

        if (parser.ReadFields() is { } header)
        {
            for (var i = 0; i < header.Length; i++)
            {
                var normalized = NormalizeHeader(header[i]);
                header[i] = normalized;
                result.Headers.Add(normalized);
                if (normalized.Length > 0)
                {
                    result.HeaderIndices.TryAdd(normalized, i);
                }
            }
        }

        while (parser.ReadFields() is { } fields)
        {
            result.CsvRows.Add(fields);
        }

        return result;
    }


    private static ParsedData LoadJson(Stream stream)
    {
        using var reader = new StreamReader(stream);
        var jsonString = reader.ReadToEnd();
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var records = JsonSerializer.Deserialize<List<Dictionary<string, JsonElement>>>(jsonString, options)
                      ?? new List<Dictionary<string, JsonElement>>();

        var result = new ParsedData { IsJson = true };
        result.JsonRows.AddRange(records);
        if (records.Count > 0)
        {
            foreach (var key in records[0].Keys)
            {
                result.Headers.Add(key);
            }
        }

        return result;
    }


    private static List<Point> BuildPoints(ParsedData data, ColumnMapping mapping)
    {
        if (data.IsJson)
        {
            var jsonPoints = new List<Point>(data.JsonRows.Count);
            foreach (var record in data.JsonRows)
            {
                jsonPoints.Add(ParseJsonRecord(record, mapping));
            }

            return jsonPoints;
        }

        var csvPoints = new List<Point>(data.CsvRows.Count);
        foreach (var row in data.CsvRows)
        {
            csvPoints.Add(ParseCsvRecord(row, data, mapping));
        }

        return csvPoints;
    }


    private static void SaveToJson(string filePath, List<Point> points)
    {
        var jsonPoints = points.Select(p => new
                                                {
                                                    Position = new { p.Position.X, p.Position.Y, p.Position.Z },
                                                    Orientation = new { p.Orientation.W, p.Orientation.X, p.Orientation.Y, p.Orientation.Z },
                                                    Scale = new { p.Scale.X, p.Scale.Y, p.Scale.Z },
                                                    p.F1,
                                                    p.F2,
                                                    Color = new { p.Color.X, p.Color.Y, p.Color.Z, p.Color.W }
                                                }).ToList();

        var options = new JsonSerializerOptions { WriteIndented = true };
        var jsonString = JsonSerializer.Serialize(jsonPoints, options);
        File.WriteAllText(filePath, jsonString);
    }


    private static void SaveToCsv(string filePath, List<Point> points)
    {
        using var writer = new StreamWriter(filePath);
        writer.WriteLine("Position X,Position Y,Position Z,Rotation X,Rotation Y,Rotation Z,F1,Scale X,Scale Y,Scale Z,Red,Green,Blue,Alpha,F2");

        foreach (var p in points)
        {
            var euler = ToEulerAngles(p.Orientation);
            var line = string.Format(CultureInfo.InvariantCulture,
                                     "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14}",
                                     p.Position.X, p.Position.Y, p.Position.Z,
                                     euler.X, euler.Y, euler.Z,
                                     p.F1,
                                     p.Scale.X, p.Scale.Y, p.Scale.Z,
                                     p.Color.X, p.Color.Y, p.Color.Z, p.Color.W,
                                     p.F2);
            writer.WriteLine(line);
        }
    }


    private static Point ParseJsonRecord(IReadOnlyDictionary<string, JsonElement> record, ColumnMapping mapping)
    {
        // Position
        var posX = GetFloatFromJson(record, mapping.PosX);
        var posY = GetFloatFromJson(record, mapping.PosY);
        var posZ = GetFloatFromJson(record, mapping.PosZ);

        // Rotation
        var rotX = GetFloatFromJson(record, mapping.RotX);
        var rotY = GetFloatFromJson(record, mapping.RotY);
        var rotZ = GetFloatFromJson(record, mapping.RotZ);

        Quaternion orientation;
        var haveQuaternion = !string.IsNullOrEmpty(mapping.RotW) && record.ContainsKey(mapping.RotW);
        if (haveQuaternion)
        {
            var rotW = GetFloatFromJson(record, mapping.RotW);
            orientation = BuildQuaternion(rotW, rotX, rotY, rotZ);
        }
        else
        {
            orientation = Quaternion.CreateFromYawPitchRoll(rotY, rotX, rotZ);
        }

        // Scale
        var scaleX = GetFloatFromJson(record, mapping.ScaleX, 1);
        var scaleY = GetFloatFromJson(record, mapping.ScaleY, 1);
        var scaleZ = GetFloatFromJson(record, mapping.ScaleZ, 1);

        return new Point
                   {
                       Position = new Vector3(posX, posY, posZ),
                       Orientation = orientation,
                       Scale = new Vector3(scaleX, scaleY, scaleZ),
                       F1 = GetFloatFromJson(record, mapping.F1),
                       F2 = GetFloatFromJson(record, mapping.F2),
                       Color = new Vector4(GetColorFromJson(record, mapping.ColorR, mapping.ColorIsZeroTo255),
                                           GetColorFromJson(record, mapping.ColorG, mapping.ColorIsZeroTo255),
                                           GetColorFromJson(record, mapping.ColorB, mapping.ColorIsZeroTo255),
                                           GetColorFromJson(record, mapping.ColorA, mapping.ColorIsZeroTo255))
                   };
    }


    private static Point ParseCsvRecord(string[] values, ParsedData data, ColumnMapping mapping)
    {
        // Position
        var posX = GetFloatFromCsv(values, ResolveIndex(data, mapping.PosX));
        var posY = GetFloatFromCsv(values, ResolveIndex(data, mapping.PosY));
        var posZ = GetFloatFromCsv(values, ResolveIndex(data, mapping.PosZ));

        // Rotation
        var rotX = GetFloatFromCsv(values, ResolveIndex(data, mapping.RotX));
        var rotY = GetFloatFromCsv(values, ResolveIndex(data, mapping.RotY));
        var rotZ = GetFloatFromCsv(values, ResolveIndex(data, mapping.RotZ));

        Quaternion orientation;
        var rotWIndex = ResolveIndex(data, mapping.RotW);
        if (rotWIndex != -1)
        {
            var rotW = GetFloatFromCsv(values, rotWIndex);
            orientation = BuildQuaternion(rotW, rotX, rotY, rotZ);
        }
        else
        {
            orientation = Quaternion.CreateFromYawPitchRoll(rotY, rotX, rotZ);
        }

        // Scale
        var scaleX = GetFloatFromCsv(values, ResolveIndex(data, mapping.ScaleX), 1);
        var scaleY = GetFloatFromCsv(values, ResolveIndex(data, mapping.ScaleY), 1);
        var scaleZ = GetFloatFromCsv(values, ResolveIndex(data, mapping.ScaleZ), 1);

        return new Point
                   {
                       Position = new Vector3(posX, posY, posZ),
                       Orientation = orientation,
                       Scale = new Vector3(scaleX, scaleY, scaleZ),
                       F1 = GetFloatFromCsv(values, ResolveIndex(data, mapping.F1)),
                       F2 = GetFloatFromCsv(values, ResolveIndex(data, mapping.F2)),
                       Color = new Vector4(GetColorFromCsv(values, ResolveIndex(data, mapping.ColorR), mapping.ColorIsZeroTo255),
                                           GetColorFromCsv(values, ResolveIndex(data, mapping.ColorG), mapping.ColorIsZeroTo255),
                                           GetColorFromCsv(values, ResolveIndex(data, mapping.ColorB), mapping.ColorIsZeroTo255),
                                           GetColorFromCsv(values, ResolveIndex(data, mapping.ColorA), mapping.ColorIsZeroTo255))
                   };
    }


    private static int ResolveIndex(ParsedData data, string columnName)
    {
        return data.HeaderIndices.TryGetValue(columnName, out var index) ? index : -1;
    }


    private static float GetFloatFromJson(IReadOnlyDictionary<string, JsonElement> record, string? key, float defaultValue = 0f)
    {
        if (string.IsNullOrWhiteSpace(key) || !record.TryGetValue(key, out var element))
            return defaultValue;

        if (element.ValueKind == JsonValueKind.Number && element.TryGetSingle(out var num))
            return float.IsFinite(num) ? num : defaultValue;

        var raw = element.GetString();
        return ParseFloatString(raw) ?? defaultValue;
    }


    private static float GetFloatFromCsv(string[] values, int index, float defaultValue = 0f)
    {
        if (index < 0 || index >= values.Length)
            return defaultValue;

        var raw = values[index];
        return ParseFloatString(raw) ?? defaultValue;
    }


    private static Quaternion BuildQuaternion(float w, float x, float y, float z)
    {
        if (!float.IsFinite(w) || !float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z))
            return Quaternion.Identity;

        // Quaternions are used as authored: normalizing would discard intentional scale.
        return new Quaternion(x, y, z, w);
    }


    private static float GetColorFromJson(IReadOnlyDictionary<string, JsonElement> record, string? key, bool colorIs0To255)
    {
        var raw = GetFloatFromJson(record, key, 1);
        return colorIs0To255 ? raw / 255f : raw;
    }


    private static float GetColorFromCsv(string[] values, int index, bool colorIs0To255)
    {
        var raw = GetFloatFromCsv(values, index, 1);
        return colorIs0To255 ? raw / 255f : raw;
    }


    private static float? ParseFloatString(string? raw)
    {
        var cleaned = raw?.Replace("m", string.Empty).Replace("°", string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
            return null;

        return float.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) && float.IsFinite(parsed)
                   ? parsed
                   : null;
    }


    private static string NormalizeHeader(string raw)
    {
        return raw.AsSpan().TrimStart('\uFEFF').Trim().ToString();
    }


    private static Vector3 ToEulerAngles(Quaternion q)
    {
        Vector3 angles = new();
        double sinrCosp = 2 * (q.W * q.X + q.Y * q.Z);
        double cosrCosp = 1 - 2 * (q.X * q.X + q.Y * q.Y);
        angles.X = (float)Math.Atan2(sinrCosp, cosrCosp);

        double sinp = 2 * (q.W * q.Y - q.Z * q.X);
        if (Math.Abs(sinp) >= 1)
            angles.Y = (float)Math.CopySign(Math.PI / 2, sinp);
        else
            angles.Y = (float)Math.Asin(sinp);

        double sinyCosp = 2 * (q.W * q.Z + q.X * q.Y);
        double cosyCosp = 1 - 2 * (q.Y * q.Y + q.Z * q.Z);
        angles.Z = (float)Math.Atan2(sinyCosp, cosyCosp);
        return angles;
    }


    private sealed class ParsedData
    {
        public bool IsJson;
        public readonly List<string> Headers = new();
        public readonly List<string[]> CsvRows = new();
        public readonly List<Dictionary<string, JsonElement>> JsonRows = new();
        public readonly Dictionary<string, int> HeaderIndices = new(StringComparer.OrdinalIgnoreCase);
    }


    private readonly record struct ColumnMapping(string PosX, string PosY, string PosZ,
                                                 string RotX, string RotY, string RotZ, string RotW,
                                                 string F1, string F2,
                                                 string ScaleX, string ScaleY, string ScaleZ,
                                                 string ColorR, string ColorG, string ColorB, string ColorA,
                                                 bool ColorIsZeroTo255);

    private sealed class StatusSnapshot
    {
        public readonly string Message;
        public readonly IStatusProvider.StatusLevel Level;

        public StatusSnapshot(string message, IStatusProvider.StatusLevel level)
        {
            Message = message;
            Level = level;
        }
    }
}
