#nullable enable
using System;
using System.Text;

namespace Lib.Utils;

/// <summary>
/// Selects indices by a text in the number syntax of Houdini's groups: terms separated by spaces add up.
/// `5` one index, `0-10` a range including both ends, `0-10:2` every second of it, `0-10:2,3` the first two of every
/// three, `*` everything. `!` in front of a term selects everything else, `^` removes the term from the terms before
/// it and `&amp;` keeps only what is in both.
/// </summary>
internal static class IndexPattern
{
    /// <param name="error">What's wrong with the first term that can't be read, or null. Such terms are skipped.</param>
    public static void Evaluate(string pattern, bool[] isSelected, int count, out string? error)
    {
        error = null;
        Array.Clear(isSelected, 0, count);
        var rest = pattern.AsSpan();
        while (true)
        {
            rest = rest.TrimStart();
            if (rest.IsEmpty)
                return;

            var length = 0;
            while (length < rest.Length && !char.IsWhiteSpace(rest[length]))
                length++;

            var term = rest[..length];
            rest = rest[length..];
            if (!TryApply(term, isSelected, count))
                error ??= $"Can't read '{term}' in the pattern. Use numbers and ranges separated by spaces, e.g. 0-10:2 15.";
        }
    }

    /// <summary>The shortest way this syntax offers for listing some indices: evenly spaced ones become ranges.</summary>
    /// <param name="indices">In ascending order.</param>
    public static string Write(ReadOnlySpan<int> indices)
    {
        var text = new StringBuilder();
        var position = 0;
        while (position < indices.Length)
        {
            if (text.Length > 0)
                text.Append(' ');

            var end = position + 1;
            var step = end < indices.Length ? indices[end] - indices[position] : 0;
            while (end < indices.Length && indices[end] - indices[end - 1] == step)
                end++;

            // Steps are harder to read, so they have to save more
            if (end - position < (step == 1 ? 3 : 4))
            {
                text.Append(indices[position]);
                position++;
                continue;
            }

            text.Append(indices[position]).Append('-').Append(indices[end - 1]);
            if (step > 1)
                text.Append(':').Append(step);

            position = end;
        }

        return text.ToString();
    }

    private static bool TryApply(ReadOnlySpan<char> term, bool[] isSelected, int count)
    {
        var operation = '+';
        if (term[0] is '^' or '&')
        {
            operation = term[0];
            term = term[1..];
        }

        var isInverted = !term.IsEmpty && term[0] == '!';
        if (isInverted)
            term = term[1..];

        if (!TryParseRange(term, count, out var start, out var end, out var keep, out var step))
            return false;

        // Terms that only add or remove their own range don't change anything outside of it
        var isLimited = operation != '&' && !isInverted;
        var first = isLimited ? start : 0;
        var last = isLimited ? Math.Min(end, count - 1) : count - 1;
        for (var index = first; index <= last; index++)
        {
            var isInTerm = index >= start && index <= end && (index - start) % step < keep;
            if (isInverted)
                isInTerm = !isInTerm;

            isSelected[index] = operation switch
                                    {
                                        '^' => isSelected[index] && !isInTerm,
                                        '&' => isSelected[index] && isInTerm,
                                        _   => isSelected[index] || isInTerm,
                                    };
        }

        return true;
    }

    private static bool TryParseRange(ReadOnlySpan<char> term, int count, out int start, out int end, out int keep, out int step)
    {
        start = 0;
        end = count - 1;
        keep = 1;
        step = 1;

        var colon = term.IndexOf(':');
        if (colon >= 0)
        {
            var steps = term[(colon + 1)..];
            term = term[..colon];
            var comma = steps.IndexOf(',');
            if (comma >= 0 && !TryParseNumber(steps[..comma], out keep))
                return false;

            if (!TryParseNumber(steps[(comma + 1)..], out step) || step < 1)
                return false;
        }

        if (term is "*")
            return true;

        var dash = term.IndexOf('-');
        if (dash < 0)
        {
            // A step needs a range
            var isNumber = colon < 0 && TryParseNumber(term, out start);
            end = start;
            return isNumber;
        }

        if (!TryParseNumber(term[..dash], out start) || !TryParseNumber(term[(dash + 1)..], out end))
            return false;

        if (end < start)
            (start, end) = (end, start);

        return true;
    }

    private static bool TryParseNumber(ReadOnlySpan<char> text, out int number)
    {
        return int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out number);
    }
}
