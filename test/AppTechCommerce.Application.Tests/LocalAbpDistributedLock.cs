using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.DistributedLocking;

namespace AppTechCommerce;

/// <summary>
/// In-process distributed lock for tests. Replaces MedallionAbpDistributedLock
/// which requires an external IDistributedLockProvider (e.g. Redis).
/// </summary>
public class LocalAbpDistributedLock : IAbpDistributedLock
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Semaphores = new();

    public async Task<IAbpDistributedLockHandle?> TryAcquireAsync(
        string name,
        TimeSpan timeout = default,
        CancellationToken cancellationToken = default)
    {
        var semaphore = Semaphores.GetOrAdd(name, _ => new SemaphoreSlim(1, 1));
        var acquired = await semaphore.WaitAsync(
            timeout == default ? TimeSpan.Zero : timeout,
            cancellationToken);

        return acquired ? new LocalAbpDistributedLockHandle(semaphore) : null;
    }
}

public class LocalAbpDistributedLockHandle : IAbpDistributedLockHandle
{
    private readonly SemaphoreSlim _semaphore;

    public LocalAbpDistributedLockHandle(SemaphoreSlim semaphore)
    {
        _semaphore = semaphore;
    }

    public ValueTask DisposeAsync()
    {
        _semaphore.Release();
        return ValueTask.CompletedTask;
    }
}
