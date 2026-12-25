namespace SubjectEditor.Models;

public class Category(string name)
{
    #region Public Properties

    public bool IsSelected { get; set; }

    public string Name { get; } = name;

    #endregion Public Properties
}
