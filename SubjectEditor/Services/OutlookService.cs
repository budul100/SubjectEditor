using System.Globalization;
using System.Runtime.InteropServices;
using SubjectEditor.Models;

namespace SubjectEditor.Services;

/// <summary>Late-bound COM access to classic Outlook. All methods require an STA thread.</summary>
public static class OutlookService
{
    #region Private Fields

    private const int CalendarFolder = 9;
    private const int PrivateSensitivity = 2;

    #endregion Private Fields

    #region Public Methods

    public static string[] GetCategories()
    {
        var session = GetSession();
        var result = new List<string>();

        foreach (var category in session.Categories)
        {
            result.Add((string)category.Name);
        }

        return result
            .Order()
            .ToArray();
    }

    public static Row[] Load(Query query, IProgress<Step> progress, CancellationToken token)
    {
        var session = GetSession();
        var rows = new Dictionary<string, Row>();

        progress.Report(new Step(
            Text: "Querying Outlook ...",
            Fraction: null));

        foreach (var item in GetItems(
                     session: (object)session,
                     query: query))
        {
            token.ThrowIfCancellationRequested();

            Read(
                item: (object)item,
                query: query,
                rows: rows);

            ReportRead(
                progress: progress,
                query: query,
                item: (object)item,
                read: rows.Count);

            Release((object)item);
        }

        return rows.Values
            .OrderBy(r => r.Start)
            .ToArray();
    }

    public static ApplyResult Save(Query query, Change[] changes, IProgress<Step> progress,
        CancellationToken token)
    {
        var session = GetSession();
        var writer = new Writer(
            changes: changes,
            progress: progress);

        if (query.Mode == Mode.Occurrence)
        {
            WriteOccurrences(
                session: (object)session,
                query: query,
                writer: writer,
                token: token);
        }
        else
        {
            WriteById(
                session: (object)session,
                changes: changes,
                writer: writer,
                token: token);
        }

        return writer.GetResult(token.IsCancellationRequested);
    }

    #endregion Public Methods

    #region Private Methods

    private static dynamic GetItems(object session, Query query)
    {
        dynamic mapi = session;
        dynamic items = mapi.GetDefaultFolder(CalendarFolder).Items;

        // Order matters: sort, then expand series, then restrict
        items.Sort("[Start]");
        items.IncludeRecurrences = true;

        var from = query.From.ToString(
            format: "g",
            provider: CultureInfo.CurrentCulture);
        var to = query.To.ToString(
            format: "g",
            provider: CultureInfo.CurrentCulture);

        return items.Restrict($"[Start] < '{to}' AND [End] > '{from}'");
    }

    private static string GetKey(object item, Mode mode)
    {
        dynamic appointment = item;

        // Occurrences share the ID of their series, so the start time tells them apart
        return mode == Mode.Occurrence
            ? $"{(string)appointment.EntryID}|{(DateTime)appointment.Start:O}"
            : (string)appointment.EntryID;
    }

    private static dynamic GetSession()
    {
        var type = Type.GetTypeFromProgID("Outlook.Application")
            ?? throw new InvalidOperationException("Classic Outlook is not installed.");

        dynamic application = Activator.CreateInstance(type)!;

        return application.GetNamespace("MAPI");
    }

    private static bool HasCategory(object item, string[] categories)
    {
        dynamic appointment = item;

        return CategoryService
            .Split((string?)appointment.Categories)
            .Any(c => categories.Contains(
                value: c,
                comparer: StringComparer.CurrentCultureIgnoreCase));
    }

    private static bool IsMatch(object item, Query query)
    {
        dynamic appointment = item;

        if (query.PrivateOnly && (int)appointment.Sensitivity != PrivateSensitivity)
        {
            return false;
        }

        return query.Categories.Length == 0
            || HasCategory(
                item: item,
                categories: query.Categories);
    }

    private static bool IsRequested(Mode mode, bool isSingle)
    {
        return mode == Mode.All
            || isSingle == (mode == Mode.Single);
    }

    private static void Read(object item, Query query, Dictionary<string, Row> rows)
    {
        dynamic appointment = item;

        // RecurrenceState: 0 = single, 1 = master, 2 = occurrence, 3 = exception
        var isSingle = (int)appointment.RecurrenceState == 0;
        if (!IsRequested(
                mode: query.Mode,
                isSingle: isSingle))
        {
            return;
        }

        // Series are edited on their master, unless single occurrences are requested
        var isMaster = !isSingle && query.Mode != Mode.Occurrence;
        object target = isMaster
            ? (object)appointment.Parent
            : item;

        var key = GetKey(
            item: target,
            mode: query.Mode);

        if (!rows.ContainsKey(key)
            && IsMatch(
                item: target,
                query: query))
        {
            rows.Add(
                key: key,
                value: ToRow(
                    key: key,
                    item: target));
        }

        if (isMaster)
        {
            Release(target);
        }
    }

    /// <summary>Exchange limits the number of open items, so each one is closed right away.</summary>
    private static void Release(object item)
    {
        Marshal.ReleaseComObject(item);
    }

    private static void ReportRead(IProgress<Step> progress, Query query, object item, int read)
    {
        dynamic appointment = item;

        // Outlook has no usable count, but the items are sorted by start
        var fraction = ((DateTime)appointment.Start - query.From) / (query.To - query.From);

        progress.Report(new Step(
            Text: $"Reading, {read} appointment(s) found ...",
            Fraction: Math.Clamp(
                value: fraction,
                min: 0,
                max: 1)));
    }

    private static Row ToRow(string key, object item)
    {
        dynamic appointment = item;

        var result = new Row(
            key: key,
            start: (DateTime)appointment.Start,
            original: (string)(appointment.Subject ?? string.Empty),
            isPrivate: (int)appointment.Sensitivity == PrivateSensitivity,
            categories: CategoryService.Split((string?)appointment.Categories))
        {
            IsMeeting = (int)appointment.MeetingStatus != 0,
            IsSeries = (int)appointment.RecurrenceState != 0,
        };

        return result;
    }

    private static void WriteById(object session, Change[] changes, Writer writer, CancellationToken token)
    {
        dynamic mapi = session;

        foreach (var change in changes)
        {
            if (token.IsCancellationRequested)
            {
                return;
            }

            try
            {
                object item = mapi.GetItemFromID(change.Key);

                writer.Write(
                    key: change.Key,
                    item: item);
                Release(item);
            }
            catch (COMException exception)
            {
                writer.Fail(
                    key: change.Key,
                    reason: exception.Message);
            }
        }
    }

    private static void WriteOccurrences(object session, Query query, Writer writer, CancellationToken token)
    {
        // Subjects do not affect sorting or restriction, so saving while enumerating is safe
        foreach (var item in GetItems(
                     session: session,
                     query: query))
        {
            if (token.IsCancellationRequested || writer.IsDone)
            {
                return;
            }

            if ((int)item.RecurrenceState != 0)
            {
                writer.Write(
                    key: GetKey(
                        item: (object)item,
                        mode: query.Mode),
                    item: (object)item);
            }

            Release((object)item);
        }
    }

    #endregion Private Methods
}
