namespace BunkerGame.Server.Game;

public class DiscussionTimer
{
    private readonly object _timerLock = new();
    private CancellationTokenSource? _timerCts;

    public void Start(CancellationToken serverToken, Func<Task<bool>> onTickAsync)
    {
        CancellationTokenSource linkedCts;
        lock (_timerLock)
        {
            _timerCts?.Cancel();
            _timerCts?.Dispose();
            _timerCts = CancellationTokenSource.CreateLinkedTokenSource(serverToken);
            linkedCts = _timerCts;
        }

        _ = Task.Run(() => RunLoopAsync(linkedCts.Token, onTickAsync), linkedCts.Token);
    }

    public void Cancel()
    {
        lock (_timerLock)
        {
            _timerCts?.Cancel();
            _timerCts?.Dispose();
            _timerCts = null;
        }
    }

    private static async Task RunLoopAsync(CancellationToken token, Func<Task<bool>> onTickAsync)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(1000, token);
                bool shouldContinue = await onTickAsync();
                if (!shouldContinue)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
