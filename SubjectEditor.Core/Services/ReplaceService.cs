using System.Text.RegularExpressions;
using SubjectEditor.Models;

namespace SubjectEditor.Services;

public static class ReplaceService
{
    #region Public Methods

    public static Regex CreateRegex(Replacings replacings)
    {
        return new Regex(
            pattern: replacings.UseRegex
                ? replacings.Search.Normalize()
                : Regex.Escape(replacings.Search.Normalize()),
            options: replacings.MatchCase ? RegexOptions.None : RegexOptions.IgnoreCase,
            matchTimeout: TimeSpan.FromSeconds(1));
    }

    /// <summary>Checks old and new subject, so replaced rows stay visible in a search.</summary>
    public static bool IsMatch(Row row, Regex regex)
    {
        // Outlook may hold decomposed umlauts (U + combining diaeresis)
        return regex.IsMatch(row.Original.Normalize())
            || regex.IsMatch(row.Subject.Normalize());
    }

    /// <summary>Replaces in the current (possibly already edited) subjects.</summary>
    /// <returns>Number of rows modified by this step.</returns>
    public static int Replace(IEnumerable<Row> rows, Replacings replacings)
    {
        if (replacings.Search.Length == 0)
        {
            return 0;
        }

        var regex = CreateRegex(replacings);

        var replacement = replacings.UseRegex
            ? replacings.Replacement
            : replacings.Replacement.Replace(
                oldValue: "$",
                newValue: "$$");

        var result = 0;

        foreach (var row in rows)
        {
            var input = row.Subject.Normalize();
            var subject = regex.Replace(
                input: input,
                replacement: replacement);

            // Normalization alone does not count as a change
            if (string.Equals(
                    a: subject,
                    b: input,
                    comparisonType: StringComparison.Ordinal))
            {
                continue;
            }

            row.Subject = subject;
            result++;
        }

        return result;
    }

    /// <summary>Prepares the reversal of an earlier run, based on its log.</summary>
    /// <returns>Number of rows set back to their old values.</returns>
    public static int Restore(IEnumerable<Row> rows, IEnumerable<Change> log)
    {
        var changes = log.ToDictionary(c => c.Key);
        var result = 0;

        foreach (var row in rows)
        {
            if (!changes.TryGetValue(
                    key: row.Key,
                    value: out var change)
                || !IsStored(
                    row: row,
                    change: change))
            {
                continue;
            }

            row.Subject = change.OldSubject;
            row.IsPrivate = change.OldPrivate ?? row.IsPrivate;
            row.Categories = change.OldCategories ?? row.Categories;
            result++;
        }

        return result;
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>Checks that nothing has been changed since the logged run.</summary>
    private static bool IsStored(Row row, Change change)
    {
        return change.NewSubject == row.Original
            && (change.NewPrivate is null || change.NewPrivate == row.OriginalPrivate)
            && (change.NewCategories is null || CategoryService.IsSame(
                first: change.NewCategories,
                second: row.OriginalCategories));
    }

    #endregion Private Methods
}
