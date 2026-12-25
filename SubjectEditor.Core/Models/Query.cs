namespace SubjectEditor.Models;

/// <param name="To">Exclusive end of the date range.</param>
public record Query(
    DateTime From,
    DateTime To,
    Mode Mode,
    bool PrivateOnly,
    string[] Categories);
