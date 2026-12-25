using System.Text.RegularExpressions;
using SubjectEditor.Models;
using SubjectEditor.Services;

namespace SubjectEditor.Tests;

public partial class MarkServiceTests
{
    #region Public Methods

    [Fact]
    public void GetChanges_ReplacedWord_IsMarked()
    {
        var result = MarkService.GetChanges(
            original: "\u00DCbernachtung: Hotel XYZ",
            subject: "Stay: Hotel XYZ");

        Assert.Equal(
            expected:
            [
                new Segment(
                    Text: "Stay",
                    IsMarked: true),
                new Segment(
                    Text: ": Hotel XYZ",
                    IsMarked: false),
            ],
            actual: result);
    }

    [Fact]
    public void GetMatches_Search_IsMarked()
    {
        var result = MarkService.GetMatches(
            text: "Trip: Berlin",
            regex: TripRegex());

        Assert.Equal(
            expected:
            [
                new Segment(
                    Text: "Trip",
                    IsMarked: true),
                new Segment(
                    Text: ": Berlin",
                    IsMarked: false),
            ],
            actual: result);
    }

    #endregion Public Methods

    #region Private Methods

    [GeneratedRegex("Trip")]
    private static partial Regex TripRegex();

    #endregion Private Methods
}
