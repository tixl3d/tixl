#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Lib.Utils.Solids;

/// <summary>Finds points that are closer to each other than a tolerance.</summary>
internal sealed class PositionWelder
{
    /// <summary>Joins the groups of all points closer than the tolerance.</summary>
    /// <returns>Whether any were.</returns>
    public bool Join(Vector3[] positions, IReadOnlyCollection<int> points, float tolerance, DisjointSets groups)
    {
        _cells.Clear();
        if (_nextInCell.Length < positions.Length)
            _nextInCell = new int[positions.Length];

        var origin = new Vector3(float.MaxValue);
        foreach (var point in points)
            origin = Vector3.Min(origin, positions[point]);

        // Most points then only have to look into a single cell
        var cellSize = Math.Max(tolerance, float.Epsilon) * 16;
        var hasJoined = false;
        foreach (var point in points)
        {
            var position = positions[point];
            var from = GetCell(position - new Vector3(tolerance) - origin, cellSize);
            var to = GetCell(position + new Vector3(tolerance) - origin, cellSize);
            for (var x = from.X; x <= to.X; x++)
            {
                for (var y = from.Y; y <= to.Y; y++)
                {
                    for (var z = from.Z; z <= to.Z; z++)
                    {
                        if (!_cells.TryGetValue(new Int3(x, y, z), out var other))
                            continue;

                        for (; other >= 0; other = _nextInCell[other])
                        {
                            if (Vector3.DistanceSquared(positions[other], position) > tolerance * tolerance)
                                continue;

                            groups.Join(point, other);
                            hasJoined = true;
                        }
                    }
                }
            }

            var cell = GetCell(position - origin, cellSize);
            _nextInCell[point] = _cells.TryGetValue(cell, out var first) ? first : -1;
            _cells[cell] = point;
        }

        return hasJoined;
    }

    private static Int3 GetCell(Vector3 offset, float size)
    {
        return new Int3((int)MathF.Floor(offset.X / size), (int)MathF.Floor(offset.Y / size), (int)MathF.Floor(offset.Z / size));
    }

    private readonly Dictionary<Int3, int> _cells = [];
    private int[] _nextInCell = [];
}
