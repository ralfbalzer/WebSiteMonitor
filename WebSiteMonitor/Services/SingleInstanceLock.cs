namespace WebSiteMonitor.Services;

public sealed class SingleInstanceLock : IDisposable
{
    public const string ApplicationMutexName = @"Local\WebSiteMonitor";

    private readonly Mutex _mutex;
    private bool _disposed;

    private SingleInstanceLock(Mutex mutex)
    {
        _mutex = mutex;
    }

    public static SingleInstanceLock? TryAcquire(string mutexName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mutexName);

        var mutex = new Mutex(initiallyOwned: true, mutexName, out var createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            return null;
        }

        return new SingleInstanceLock(mutex);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            _mutex.ReleaseMutex();
        }
        finally
        {
            _mutex.Dispose();
        }
    }
}