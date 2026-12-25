namespace SubjectEditor.Services;

/// <summary>Runs COM work on a separate STA thread to keep the UI responsive.</summary>
public static class StaService
{
    #region Public Methods

    public static Task<T> RunAsync<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => Execute(
            action: action,
            completion: completion));

        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();

        return completion.Task;
    }

    #endregion Public Methods

    #region Private Methods

    private static void Execute<T>(Func<T> action, TaskCompletionSource<T> completion)
    {
        try
        {
            completion.SetResult(action());
        }
        catch (Exception exception)
        {
            completion.SetException(exception);
        }
        finally
        {
            // Releases the runtime callable wrappers of the Outlook objects
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }

    #endregion Private Methods
}
