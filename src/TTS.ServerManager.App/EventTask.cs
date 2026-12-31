namespace TTS.ServerManager.App;

internal static class EventTask
{
    /// <summary>
    /// Lets an event handler start <paramref name="task"/> without async void, whose exception would end the app.
    /// A failure goes to <paramref name="onError"/>, on the UI thread when the handler runs on it.
    /// </summary>
    public static void FireAndForget(Task task, Action<Exception> onError)
    {
        _ = task.ContinueWith(t => Report(t.Exception, onError), CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted,
            SynchronizationContext.Current is null ? TaskScheduler.Default : TaskScheduler.FromCurrentSynchronizationContext());
    }

    private static void Report(AggregateException? failure, Action<Exception> onError)
    {
        if (failure is not null)
        {
            onError(failure.GetBaseException());
        }
    }
}
