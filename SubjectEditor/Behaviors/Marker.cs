using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using SubjectEditor.Models;

namespace SubjectEditor.Behaviors;

/// <summary>Shows segments in a TextBlock, marked ones in bold.</summary>
public static class Marker
{
    #region Public Fields

    public static readonly DependencyProperty SegmentsProperty = DependencyProperty.RegisterAttached(
        name: "Segments",
        propertyType: typeof(object),
        ownerType: typeof(Marker),
        defaultMetadata: new PropertyMetadata(OnSegmentsChanged));

    #endregion Public Fields

    #region Public Methods

    // Typed as object, XAML does not allow bindings to array properties in templates
    public static object? GetSegments(DependencyObject target)
    {
        return target.GetValue(SegmentsProperty);
    }

    public static void SetSegments(DependencyObject target, object? value)
    {
        target.SetValue(
            dp: SegmentsProperty,
            value: value);
    }

    #endregion Public Methods

    #region Private Methods

    private static void OnSegmentsChanged(DependencyObject target, DependencyPropertyChangedEventArgs e)
    {
        var block = (TextBlock)target;

        block.Inlines.Clear();

        foreach (var segment in (Segment[]?)e.NewValue ?? [])
        {
            block.Inlines.Add(new Run(segment.Text)
            {
                FontWeight = segment.IsMarked ? FontWeights.Bold : FontWeights.Normal,
            });
        }
    }

    #endregion Private Methods
}
