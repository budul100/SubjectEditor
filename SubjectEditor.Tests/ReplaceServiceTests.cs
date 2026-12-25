using SubjectEditor.Models;
using SubjectEditor.Services;

namespace SubjectEditor.Tests;

public class ReplaceServiceTests
{
    #region Public Methods

    [Fact]
    public void IsMatch_ReplacedRow_StillMatchesOldSearch()
    {
        var row = CreateRow("Trip: Berlin");
        var regex = ReplaceService.CreateRegex(new Replacings(
            Search: "trip",
            Replacement: string.Empty,
            UseRegex: false,
            MatchCase: false));

        row.Subject = "Journey: Berlin";

        Assert.True(ReplaceService.IsMatch(
            row: row,
            regex: regex));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Replace_DecomposedUmlaut_IsFound(bool useRegex)
    {
        var row = CreateRow("U\u0308bernachtung");

        ReplaceService.Replace(
            rows: [row],
            replacings: new Replacings(
                Search: "\u00DCbernachtung",
                Replacement: "Hotel",
                UseRegex: useRegex,
                MatchCase: false));

        Assert.Equal(
            expected: "Hotel",
            actual: row.Subject);
    }

    [Fact]
    public void Replace_PlainText_KeepsDollarSigns()
    {
        var row = CreateRow("Fee (old)");

        ReplaceService.Replace(
            rows: [row],
            replacings: new Replacings(
                Search: "(old)",
                Replacement: "$1",
                UseRegex: false,
                MatchCase: false));

        Assert.Equal(
            expected: "Fee $1",
            actual: row.Subject);
        Assert.True(row.IsSelected);
    }

    [Fact]
    public void Replace_SecondStep_WorksOnEditedSubject()
    {
        var row = CreateRow("A \u009D\u279D  B");

        ReplaceService.Replace(
            rows: [row],
            replacings: new Replacings(
                Search: @"[\s\u009D]*\u279D[\s\u009D]*",
                Replacement: " > ",
                UseRegex: true,
                MatchCase: false));
        ReplaceService.Replace(
            rows: [row],
            replacings: new Replacings(
                Search: "b",
                Replacement: "C",
                UseRegex: false,
                MatchCase: false));

        Assert.Equal(
            expected: "A > C",
            actual: row.Subject);
    }

    [Fact]
    public void Restore_SetsOldPrivateAndCategories()
    {
        var row = new Row(
            key: "key",
            start: DateTime.Today,
            original: "subject")
        {
            IsPrivate = true,
            Categories = ["Travel"]
        };

        var change = row.ToChange();
        row.Commit();

        ReplaceService.Restore(
            rows: [row],
            log: [change]);

        Assert.False(row.IsPrivate);
        Assert.Empty(row.Categories);
        Assert.True(row.IsSelected);
    }

    [Fact]
    public void Restore_SetsOldSubject_OnlyIfUnchangedSinceThen()
    {
        var matching = CreateRow("new");
        var other = new Row(
            key: "other",
            start: DateTime.Today,
            original: "edited later");

        var result = ReplaceService.Restore(
            rows: [matching, other],
            log:
            [
                new Change(
                    Key: "key",
                    Start: DateTime.Today,
                    OldSubject: "old",
                    NewSubject: "new"),
                new Change(
                    Key: "other",
                    Start: DateTime.Today,
                    OldSubject: "old",
                    NewSubject: "new"),
            ]);

        Assert.Equal(
            expected: 1,
            actual: result);
        Assert.Equal(
            expected: "old",
            actual: matching.Subject);
    }

    [Fact]
    public void ToChange_UntouchedFields_StayNull()
    {
        var row = CreateRow("old");

        row.Subject = "new";

        Assert.Null(row.ToChange().NewPrivate);
        Assert.Null(row.ToChange().NewCategories);
    }

    #endregion Public Methods

    #region Private Methods

    private static Row CreateRow(string subject)
    {
        return new Row(
            key: "key",
            start: DateTime.Today,
            original: subject);
    }

    #endregion Private Methods
}
