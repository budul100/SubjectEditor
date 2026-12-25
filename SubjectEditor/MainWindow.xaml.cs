using System.ComponentModel;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;
using SubjectEditor.Models;
using SubjectEditor.Services;

namespace SubjectEditor;

public partial class MainWindow : Window
{
    #region Private Fields

    private static readonly string LogFolder = Path.Combine(
        path1: Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        path2: "SubjectEditor");

    private CancellationTokenSource? cancellation;
    private Category[] categories = [];
    private Query? query;
    private Row[] rows = [];
    private Regex? search;

    #endregion Private Fields

    #region Public Constructors

    public MainWindow()
    {
        InitializeComponent();

        FromDate.SelectedDate = new DateTime(
            year: DateTime.Today.Year,
            month: 1,
            day: 1);
        ToDate.SelectedDate = new DateTime(
            year: DateTime.Today.Year,
            month: 12,
            day: 31);
        ModeBox.ItemsSource = Enum.GetValues<Mode>();
        ModeBox.SelectedItem = Mode.All;
    }

    #endregion Public Constructors

    #region Protected Methods

    protected override void OnClosing(CancelEventArgs e)
    {
        CommitEdits();
        e.Cancel = cancellation is not null || !ConfirmDiscard();

        base.OnClosing(e);
    }

    #endregion Protected Methods

    #region Private Methods

    private static void SetCategory(Row row, string name, bool isSet)
    {
        var others = row.Categories
            .Where(c => !string.Equals(
                a: c,
                b: name,
                comparisonType: StringComparison.CurrentCultureIgnoreCase));

        row.Categories = isSet
            ? others.Append(name).ToArray()
            : others.ToArray();
    }

    private void CommitEdits()
    {
        RowGrid.CommitEdit(
            editingUnit: DataGridEditingUnit.Row,
            exitEditingMode: true);
    }

    private void CommitRows(string[] keys)
    {
        var written = keys.ToHashSet();

        foreach (var row in rows.Where(r => written.Contains(r.Key)))
        {
            row.Commit();
        }

        RefreshFilter();
    }

    private bool Confirm(string message)
    {
        return MessageBox.Show(
            owner: this,
            messageBoxText: message,
            caption: Title,
            button: MessageBoxButton.YesNo,
            icon: MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }

    private bool ConfirmDiscard()
    {
        return !rows.Any(r => r.IsChanged)
            || Confirm("Discard the changes which have not been written to Outlook?");
    }

    private Row[] GetHighlighted()
    {
        return RowGrid.SelectedItems
            .OfType<Row>()
            .ToArray();
    }

    private Replacings GetReplacings()
    {
        return new Replacings(
            Search: SearchBox.Text,
            Replacement: ReplaceBox.Text,
            UseRegex: RegexBox.IsChecked == true,
            MatchCase: CaseBox.IsChecked == true);
    }

    private Row[] GetVisible()
    {
        return RowGrid.Items
            .OfType<Row>()
            .ToArray();
    }

    private bool IsShown(Row row)
    {
        return (ChangedBox.IsChecked != true || row.IsChanged)
            && (search is null || ReplaceService.IsMatch(
                row: row,
                regex: search));
    }

    private async Task LoadRowsAsync(Query current, CancellationToken token)
    {
        var progress = new Progress<Step>(ShowStep);
        var loaded = await StaService.RunAsync(() => OutlookService.Load(
            query: current,
            progress: progress,
            token: token));

        // View filters of the previous result would hide the new rows
        search = null;
        ChangedBox.IsChecked = false;
        rows = loaded;
        query = current;
        RowGrid.ItemsSource = rows;
        RefreshFilter();
    }

    private void OnAddCategory(object sender, RoutedEventArgs e)
    {
        ShowBulkMenu(
            button: (Button)sender,
            isAdd: true);
    }

    private void OnCancel(object sender, RoutedEventArgs e)
    {
        cancellation?.Cancel();
    }

    private void OnCategoryCell(object sender, RoutedEventArgs e)
    {
        // A button of a recycled or refreshed row has no row anymore
        if (((Button)sender).DataContext is not Row row)
        {
            return;
        }

        CommitEdits();

        // Not attached to the button, which can be replaced by the commit
        var menu = new ContextMenu
        {
            Placement = PlacementMode.MousePoint,
            PlacementTarget = RowGrid,
        };
        var previous = row.Categories;

        var names = categories
            .Select(c => c.Name)
            .Union(
                second: row.Categories,
                comparer: StringComparer.CurrentCultureIgnoreCase);

        foreach (var name in names)
        {
            var item = new MenuItem
            {
                Header = new TextBlock { Text = name },
                IsCheckable = true,
                IsChecked = row.Categories.Contains(
                    value: name,
                    comparer: StringComparer.CurrentCultureIgnoreCase),
                StaysOpenOnClick = true,
            };

            item.Click += (_, _) => SetCategory(
                row: row,
                name: name,
                isSet: item.IsChecked);
            menu.Items.Add(item);
        }

        // Refreshing rebuilds all rows, so only do it after a change
        menu.Closed += (_, _) =>
        {
            if (!ReferenceEquals(previous, row.Categories))
            {
                RefreshFilter();
            }
        };
        menu.IsOpen = true;
    }

    private void OnCheckAll(object sender, RoutedEventArgs e)
    {
        CommitEdits();

        foreach (var row in GetVisible())
        {
            row.IsSelected = row.IsChanged;
        }
    }

    private void OnCheckNone(object sender, RoutedEventArgs e)
    {
        CommitEdits();

        foreach (var row in GetVisible())
        {
            row.IsSelected = false;
        }
    }

    private void OnClearSearch(object sender, RoutedEventArgs e)
    {
        CommitEdits();
        SearchBox.Clear();
        search = null;
        SetMark(null);
        ChangedBox.IsChecked = false;
        RefreshFilter();
        Status.Text = $"{rows.Length} appointment(s) shown.";
    }

    private void OnEditorLoaded(object sender, RoutedEventArgs e)
    {
        ((TextBox)sender).Focus();
    }

    private void OnFilter(object sender, RoutedEventArgs e)
    {
        CommitEdits();
        RefreshFilter();
    }

    private async void OnLoad(object sender, RoutedEventArgs e)
    {
        CommitEdits();

        if (FromDate.SelectedDate is not { } from || ToDate.SelectedDate is not { } to || to < from)
        {
            Status.Text = "Please select a valid date range.";
            return;
        }

        if (!ConfirmDiscard())
        {
            return;
        }

        var current = new Query(
            From: from,
            To: to.AddDays(1),
            Mode: (Mode)ModeBox.SelectedItem,
            PrivateOnly: PrivateBox.IsChecked == true,
            Categories: categories
                .Where(c => c.IsSelected)
                .Select(c => c.Name)
                .ToArray());

        await RunAsync(async token =>
        {
            await LoadRowsAsync(
                current: current,
                token: token);
            Status.Text = $"{rows.Length} appointment(s) loaded.";
        });
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await RunAsync(async _ =>
        {
            var names = await StaService.RunAsync(OutlookService.GetCategories);

            categories = names
                .Select(n => new Category(n))
                .ToArray();
            CategoryMenu.ItemsSource = categories;
        });
    }

    private void OnPrivate(object sender, RoutedEventArgs e)
    {
        SetPrivate(true);
    }

    private void OnPublic(object sender, RoutedEventArgs e)
    {
        SetPrivate(false);
    }

    private void OnRemoveCategory(object sender, RoutedEventArgs e)
    {
        ShowBulkMenu(
            button: (Button)sender,
            isAdd: false);
    }

    private void OnReplace(object sender, RoutedEventArgs e)
    {
        CommitEdits();

        try
        {
            var count = ReplaceService.Replace(
                rows: HighlightedBox.IsChecked == true ? GetHighlighted() : GetVisible(),
                replacings: GetReplacings());

            if (SearchBox.Text.Length > 0)
            {
                SetMark(ReplaceService.CreateRegex(GetReplacings()));
            }

            RefreshFilter();
            Status.Text = $"{count} subject(s) modified in the preview.";
        }
        catch (Exception exception)
        {
            Status.Text = exception.Message;
        }
    }

    private void OnRestore(object sender, RoutedEventArgs e)
    {
        CommitEdits();

        var dialog = new OpenFileDialog
        {
            Filter = "Log files (*.json)|*.json",
            InitialDirectory = LogFolder,
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        try
        {
            var count = ReplaceService.Restore(
                rows: rows,
                log: LogService.Read(dialog.FileName));

            RefreshFilter();
            Status.Text = $"{count} appointment(s) restored in the preview.";
        }
        catch (Exception exception)
        {
            Status.Text = exception.Message;
        }
    }

    private void OnRevert(object sender, RoutedEventArgs e)
    {
        CommitEdits();

        var highlighted = GetHighlighted();

        foreach (var row in highlighted.Length > 0 ? highlighted : GetVisible())
        {
            row.Revert();
        }

        RefreshFilter();
    }

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        CommitEdits();

        if (query is not { } current)
        {
            return;
        }

        var changes = rows
            .Where(r => r.IsSelected && r.IsChanged)
            .Select(r => r.ToChange())
            .ToArray();

        if (changes.Length == 0)
        {
            Status.Text = "Nothing to write.";
            return;
        }

        var warning = current.Mode == Mode.Occurrence
            ? "\n\nEach changed occurrence becomes an exception of its series."
            : string.Empty;

        var hidden = rows.Count(r => r.IsSelected && r.IsChanged && !IsShown(r));

        if (!Confirm($"Write {changes.Length} appointment(s) to Outlook ({hidden} of them hidden by a filter)?{warning}"))
        {
            return;
        }

        await RunAsync(async token =>
        {
            // Written first, so the log exists even if Outlook fails halfway
            var log = LogService.Write(
                folder: LogFolder,
                changes: changes);

            var progress = new Progress<Step>(ShowStep);
            var result = await StaService.RunAsync(() => OutlookService.Save(
                query: current,
                changes: changes,
                progress: progress,
                token: token));

            CommitRows(result.Written);

            var state = result.Cancelled ? "Cancelled, " : string.Empty;
            Status.Text = $"{state}{result.Written.Length} changed, {result.Problems.Length} problem(s). Log: {log}";

            if (result.Problems.Length > 0)
            {
                MessageBox.Show(
                    owner: this,
                    messageBoxText: string.Join(
                        separator: Environment.NewLine,
                        values: result.Problems.Take(20)),
                    caption: Title);
            }
        });
    }

    private void OnSearch(object sender, RoutedEventArgs e)
    {
        Search();
    }

    private void OnSearchKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Search();
        }
    }

    private void OnTextClick(object sender, MouseButtonEventArgs e)
    {
        var box = (TextBox)sender;

        // Otherwise the mouse click would remove the selection right away
        if (!box.IsKeyboardFocusWithin)
        {
            box.Focus();
            e.Handled = true;
        }
    }

    private void OnTextFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        ((TextBox)sender).SelectAll();
    }

    private void RefreshFilter()
    {
        var view = CollectionViewSource.GetDefaultView(rows);

        view.Filter = item => IsShown((Row)item);
        view.Refresh();
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        using var source = new CancellationTokenSource();

        cancellation = source;
        SetBusy(true);

        try
        {
            await action(source.Token);
        }
        catch (OperationCanceledException)
        {
            Status.Text = "Cancelled.";
        }
        catch (Exception exception)
        {
            Status.Text = exception.Message;
        }
        finally
        {
            cancellation = null;
            SetBusy(false);
        }
    }

    private void Search()
    {
        CommitEdits();

        if (query is null)
        {
            Status.Text = "Load appointments first.";
            return;
        }

        try
        {
            search = SearchBox.Text.Length == 0
                ? null
                : ReplaceService.CreateRegex(GetReplacings());

            SetMark(search);
            RefreshFilter();
            Status.Text = $"{GetVisible().Length} of {rows.Length} appointment(s) shown.";
        }
        catch (Exception exception)
        {
            Status.Text = exception.Message;
        }
    }

    private void SetBusy(bool isBusy)
    {
        FilterPanel.IsEnabled = !isBusy;
        SearchPanel.IsEnabled = !isBusy;
        ActionPanel.IsEnabled = !isBusy;
        RowGrid.IsEnabled = !isBusy;
        Progress.IsIndeterminate = isBusy;
        ProgressPanel.Visibility = isBusy ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SetCategories(Row[] targets, string name, bool isSet)
    {
        foreach (var row in targets)
        {
            SetCategory(
                row: row,
                name: name,
                isSet: isSet);
        }

        RefreshFilter();
        Status.Text = $"{targets.Length} highlighted row(s) set.";
    }

    private void SetMark(Regex? regex)
    {
        foreach (var row in rows)
        {
            row.Mark = regex;
        }
    }

    private void SetPrivate(bool isPrivate)
    {
        CommitEdits();

        var highlighted = GetHighlighted();

        foreach (var row in highlighted)
        {
            row.IsPrivate = isPrivate;
        }

        RefreshFilter();
        Status.Text = $"{highlighted.Length} highlighted row(s) set.";
    }

    private void ShowBulkMenu(Button button, bool isAdd)
    {
        CommitEdits();

        var highlighted = GetHighlighted();

        if (highlighted.Length == 0)
        {
            Status.Text = "Highlight rows first.";
            return;
        }

        var menu = new ContextMenu { PlacementTarget = button };

        foreach (var category in categories)
        {
            // A TextBlock keeps underscores in category names
            var item = new MenuItem { Header = new TextBlock { Text = category.Name } };

            item.Click += (_, _) => SetCategories(
                targets: highlighted,
                name: category.Name,
                isSet: isAdd);
            menu.Items.Add(item);
        }

        menu.IsOpen = true;
    }

    private void ShowStep(Step step)
    {
        Status.Text = step.Text;
        Progress.IsIndeterminate = step.Fraction is null;
        Progress.Value = step.Fraction ?? 0;
    }

    #endregion Private Methods
}
