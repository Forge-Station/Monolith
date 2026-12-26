using System.Threading.Tasks;

namespace Content.Server._Forge.Database;

/// <summary>
/// Runs work for the same key one at a time, in the order it was asked for. Work for different keys is not held up.
/// </summary>
/// <remarks>
/// Saving a character replaces its child rows. Two saves of one player running together both delete the same rows, the
/// second one finds them gone and fails, and the newer profile is lost.
/// </remarks>
public sealed class ForgeSerialQueue<TKey> where TKey : notnull
{
    private readonly Dictionary<TKey, Task> _tails = new();

    public Task Run(TKey key, Func<Task> work)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task? previous;

        // The place in line is taken here, on the caller, before anything can run out of order.
        lock (_tails)
        {
            _tails.TryGetValue(key, out previous);
            _tails[key] = done.Task;
        }

        return RunAfter(previous, key, done, work);
    }

    private async Task RunAfter(Task? previous, TKey key, TaskCompletionSource done, Func<Task> work)
    {
        try
        {
            // Never faults: it only marks the end of the previous work, whose own caller gets its exception.
            if (previous != null)
                await previous.ConfigureAwait(false);

            await work();
        }
        finally
        {
            lock (_tails)
            {
                if (_tails.TryGetValue(key, out var tail) && tail == done.Task)
                    _tails.Remove(key);
            }

            done.SetResult();
        }
    }
}
