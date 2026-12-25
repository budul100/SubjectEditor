namespace SubjectEditor.Services;

public static class CategoryService
{
    #region Public Methods

    public static bool IsSame(IEnumerable<string> first, IEnumerable<string> second)
    {
        return first
            .ToHashSet(StringComparer.CurrentCultureIgnoreCase)
            .SetEquals(second);
    }

    /// <summary>The separator depends on the regional settings.</summary>
    public static string[] Split(string? categories)
    {
        return (categories ?? string.Empty)
            .Split(
                separator: [',', ';'],
                options: StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }

    #endregion Public Methods
}
