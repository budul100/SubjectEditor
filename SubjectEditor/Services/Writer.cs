using System.Globalization;
using System.Runtime.InteropServices;
using SubjectEditor.Models;

namespace SubjectEditor.Services;

/// <summary>Writes the pending changes to Outlook items and keeps track of the outcome.</summary>
public class Writer(Change[] changes, IProgress<Step> progress)
{
    #region Private Fields

    private const int NormalSensitivity = 0;
    private const int PrivateSensitivity = 2;

    private readonly Dictionary<string, Change> pending = changes.ToDictionary(c => c.Key);
    private readonly List<string> problems = [];
    private readonly List<string> written = [];

    #endregion Private Fields

    #region Public Properties

    public bool IsDone => pending.Count == 0;

    #endregion Public Properties

    #region Public Methods

    public void Fail(string key, string reason)
    {
        if (pending.Remove(
                key: key,
                value: out var change))
        {
            problems.Add($"{change.OldSubject}: {reason}");
        }
    }

    public ApplyResult GetResult(bool isCancelled)
    {
        var isAborted = isCancelled && !IsDone;

        if (!isAborted)
        {
            problems.AddRange(pending.Values.Select(c => $"Not found: {c.OldSubject}"));
        }

        return new ApplyResult(
            Written: written.ToArray(),
            Problems: problems.ToArray(),
            Cancelled: isAborted);
    }

    /// <summary>Ignores items without a pending change.</summary>
    public void Write(string key, object item)
    {
        if (!pending.TryGetValue(
                key: key,
                value: out var change))
        {
            return;
        }

        dynamic appointment = item;

        if (IsModified(
                item: item,
                change: change))
        {
            Fail(
                key: key,
                reason: "Modified in Outlook meanwhile");
            return;
        }

        try
        {
            Apply(
                item: item,
                change: change);
            appointment.Save();   // sends no meeting update
            written.Add(key);
            pending.Remove(key);
            progress.Report(new Step(
                Text: $"Writing {written.Count} of {changes.Length} ...",
                Fraction: (double)written.Count / changes.Length));
        }
        catch (COMException exception)
        {
            Fail(
                key: key,
                reason: exception.Message);
        }
    }

    #endregion Public Methods

    #region Private Methods

    private static void Apply(object item, Change change)
    {
        dynamic appointment = item;

        if (change.NewSubject != change.OldSubject)
        {
            appointment.Subject = change.NewSubject;
        }

        if (change.NewPrivate is { } isPrivate)
        {
            appointment.Sensitivity = isPrivate ? PrivateSensitivity : NormalSensitivity;
        }

        if (change.NewCategories is { } categories)
        {
            appointment.Categories = string.Join(
                separator: CultureInfo.CurrentCulture.TextInfo.ListSeparator,
                value: categories);
        }
    }

    private static bool IsModified(object item, Change change)
    {
        dynamic appointment = item;

        return (string)(appointment.Subject ?? string.Empty) != change.OldSubject
            || (change.OldPrivate is { } isPrivate
                && ((int)appointment.Sensitivity == PrivateSensitivity) != isPrivate)
            || (change.OldCategories is { } categories
                && !CategoryService.IsSame(
                    first: CategoryService.Split((string?)appointment.Categories),
                    second: categories));
    }

    #endregion Private Methods
}
