using System.Text;
using System.Text.RegularExpressions;
using SubjectEditor.Models;

namespace SubjectEditor.Services;

/// <summary>Splits subjects into plain and marked parts for the preview.</summary>
public static partial class MarkService
{
    #region Public Methods

    /// <summary>Marks the words of the new subject which are not part of the old one.</summary>
    public static Segment[] GetChanges(string original, string subject)
    {
        var before = Tokenize(original);
        var after = Tokenize(subject);

        // Longest common subsequence of the words, everything else is new
        var lengths = new int[before.Length + 1, after.Length + 1];

        for (var i = before.Length - 1; i >= 0; i--)
        {
            for (var j = after.Length - 1; j >= 0; j--)
            {
                lengths[i, j] = before[i] == after[j]
                    ? lengths[i + 1, j + 1] + 1
                    : Math.Max(
                        val1: lengths[i + 1, j],
                        val2: lengths[i, j + 1]);
            }
        }

        var result = new List<Segment>();
        var x = 0;
        var y = 0;

        while (y < after.Length)
        {
            if (x < before.Length && before[x] == after[y])
            {
                Add(
                    segments: result,
                    text: after[y],
                    isMarked: false);
                x++;
                y++;
            }
            else if (x < before.Length && lengths[x + 1, y] >= lengths[x, y + 1])
            {
                x++;
            }
            else
            {
                Add(
                    segments: result,
                    text: after[y],
                    isMarked: true);
                y++;
            }
        }

        return result.ToArray();
    }

    /// <summary>Marks all matches of the search.</summary>
    public static Segment[] GetMatches(string text, Regex? regex)
    {
        if (regex is null)
        {
            return [new Segment(
                Text: text,
                IsMarked: false)];
        }

        var input = text.Normalize();
        var result = new List<Segment>();
        var position = 0;

        foreach (Match match in regex.Matches(input))
        {
            Add(
                segments: result,
                text: input[position..match.Index],
                isMarked: false);
            Add(
                segments: result,
                text: match.Value,
                isMarked: true);
            position = match.Index + match.Length;
        }

        Add(
            segments: result,
            text: input[position..],
            isMarked: false);

        return result.ToArray();
    }

    #endregion Public Methods

    #region Private Methods

    private static void Add(List<Segment> segments, string text, bool isMarked)
    {
        if (text.Length == 0)
        {
            return;
        }

        // Neighbours of the same kind are merged
        if (segments.Count > 0 && segments[^1].IsMarked == isMarked)
        {
            text = new StringBuilder(segments[^1].Text)
                .Append(text)
                .ToString();
            segments.RemoveAt(segments.Count - 1);
        }

        segments.Add(new Segment(
            Text: text,
            IsMarked: isMarked));
    }

    private static string[] Tokenize(string text)
    {
        return TokenRegex()
            .Matches(text)
            .Select(m => m.Value)
            .ToArray();
    }

    [GeneratedRegex(@"\w+|\s+|.", RegexOptions.Singleline)]
    private static partial Regex TokenRegex();

    #endregion Private Methods
}
