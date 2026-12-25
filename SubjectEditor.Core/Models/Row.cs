using System.ComponentModel;
using System.Text.RegularExpressions;
using SubjectEditor.Services;

namespace SubjectEditor.Models;

public class Row
    : INotifyPropertyChanged
{
    #region Private Fields

    private string[] categories;
    private bool isPrivate;
    private bool isSelected;
    private Regex? mark;
    private string subject;

    #endregion Private Fields

    #region Public Constructors

    public Row(string key, DateTime start, string original, bool isPrivate = false, string[]? categories = null)
    {
        Key = key;
        Start = start;
        Original = original;
        OriginalPrivate = isPrivate;
        OriginalCategories = categories ?? [];

        subject = original;
        this.isPrivate = isPrivate;
        this.categories = OriginalCategories;
    }

    #endregion Public Constructors

    #region Public Events

    public event PropertyChangedEventHandler? PropertyChanged;

    #endregion Public Events

    #region Public Properties

    public string[] Categories
    {
        get => categories;
        set
        {
            categories = value;
            Edited();
        }
    }

    public string CategoriesText => string.Join(
        separator: ", ",
        value: Categories);

    public bool IsCategoriesChanged => !CategoryService.IsSame(
        first: Categories,
        second: OriginalCategories);

    public bool IsChanged => IsSubjectChanged
        || IsPrivateChanged
        || IsCategoriesChanged;

    public bool IsMeeting { get; init; }

    public bool IsPrivate
    {
        get => isPrivate;
        set
        {
            isPrivate = value;
            Edited();
        }
    }

    public bool IsPrivateChanged => IsPrivate != OriginalPrivate;

    public bool IsSelected
    {
        get => isSelected;
        set
        {
            isSelected = value;
            Notify(nameof(IsSelected));
        }
    }

    public bool IsSeries { get; init; }

    public bool IsSubjectChanged => !string.Equals(
        a: Subject,
        b: Original,
        comparisonType: StringComparison.Ordinal);

    public string Key { get; }

    /// <summary>Search whose matches are marked in the old subject.</summary>
    public Regex? Mark
    {
        get => mark;
        set
        {
            mark = value;

            // Not an edit, so the selection must stay as it is
            Notify(nameof(OriginalSegments));
        }
    }

    public string Original { get; private set; }

    public string[] OriginalCategories { get; private set; }

    public bool OriginalPrivate { get; private set; }

    public Segment[] OriginalSegments => MarkService.GetMatches(
        text: Original,
        regex: Mark);

    public DateTime Start { get; }

    public string Subject
    {
        get => subject;
        set
        {
            subject = value ?? string.Empty;
            Edited();
        }
    }

    public Segment[] SubjectSegments => MarkService.GetChanges(
        original: Original,
        subject: Subject);

    #endregion Public Properties

    #region Public Methods

    /// <summary>Takes over the current values as the stored ones.</summary>
    public void Commit()
    {
        Original = Subject;
        OriginalPrivate = IsPrivate;
        OriginalCategories = Categories;
        Edited();
    }

    public void Revert()
    {
        subject = Original;
        isPrivate = OriginalPrivate;
        categories = OriginalCategories;
        Edited();
    }

    public Change ToChange()
    {
        return new Change(
            Key: Key,
            Start: Start,
            OldSubject: Original,
            NewSubject: Subject,
            OldPrivate: IsPrivateChanged ? OriginalPrivate : null,
            NewPrivate: IsPrivateChanged ? IsPrivate : null,
            OldCategories: IsCategoriesChanged ? OriginalCategories : null,
            NewCategories: IsCategoriesChanged ? Categories : null);
    }

    #endregion Public Methods

    #region Private Methods

    // Editing a row selects it for writing, reverting it deselects it
    private void Edited()
    {
        isSelected = IsChanged;

        // An empty name refreshes all bindings
        Notify(string.Empty);
    }

    private void Notify(string name)
    {
        PropertyChanged?.Invoke(
            sender: this,
            e: new PropertyChangedEventArgs(name));
    }

    #endregion Private Methods
}
