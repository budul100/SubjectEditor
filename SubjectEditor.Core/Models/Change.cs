namespace SubjectEditor.Models;

/// <summary>Private and category values are null if they stay as they are.</summary>
public record Change(
    string Key,
    DateTime Start,
    string OldSubject,
    string NewSubject,
    bool? OldPrivate = null,
    bool? NewPrivate = null,
    string[]? OldCategories = null,
    string[]? NewCategories = null);
