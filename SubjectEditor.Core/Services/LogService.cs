using System.Text.Encodings.Web;
using System.Text.Json;
using SubjectEditor.Models;

namespace SubjectEditor.Services;

public static class LogService
{
    #region Private Fields

    private static readonly JsonSerializerOptions Options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true,
    };

    #endregion Private Fields

    #region Public Methods

    public static Change[] Read(string path)
    {
        return JsonSerializer.Deserialize<Change[]>(File.ReadAllText(path)) ?? [];
    }

    public static string Write(string folder, Change[] changes)
    {
        Directory.CreateDirectory(folder);

        var result = Path.Combine(
            path1: folder,
            path2: $"rename-{DateTime.Now:yyyyMMdd-HHmmss-fff}.json");

        File.WriteAllText(
            path: result,
            contents: JsonSerializer.Serialize(
                value: changes,
                options: Options));

        return result;
    }

    #endregion Public Methods
}
