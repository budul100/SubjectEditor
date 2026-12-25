namespace SubjectEditor.Models;

public record Replacings(
    string Search,
    string Replacement,
    bool UseRegex,
    bool MatchCase);
