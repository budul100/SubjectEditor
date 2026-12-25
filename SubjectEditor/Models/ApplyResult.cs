namespace SubjectEditor.Models;

public record ApplyResult(
    string[] Written,
    string[] Problems,
    bool Cancelled);
