namespace SubjectEditor.Models;

/// <param name="Fraction">Between 0 and 1, null if unknown.</param>
public record Step(
    string Text,
    double? Fraction);
