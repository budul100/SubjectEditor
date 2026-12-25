# Subject Editor

Bulk editing of appointment subjects in classic Outlook (COM). Requires Windows and the .NET 10 SDK.

## Run

    dotnet run --project SubjectEditor
    dotnet test SubjectEditor.Tests

`publish.bat` creates `publish\SubjectEditor.exe` (needs the .NET 10 Desktop Runtime).

## Workflow

1. Set date range, type, private and categories, then load.
2. Optionally search (Enter) to narrow the preview, replace then only affects the shown rows.
3. Replace (repeatable, each step works on the current preview) or edit the "New" column by hand.
4. Check the rows to write, then upload.

Every write creates a log in `Documents\SubjectEditor`. To undo, load the same selection,
open the log and write again. Series exceptions created in "Occurrence" mode remain.

Meeting updates are never sent. Only the default calendar is used.
