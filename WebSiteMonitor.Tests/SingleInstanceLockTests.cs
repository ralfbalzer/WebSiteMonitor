using WebSiteMonitor.Services;
using Xunit;

namespace WebSiteMonitor.Tests;

public sealed class SingleInstanceLockTests
{
    [Fact]
    public void TryAcquireRejectsASecondInstance()
    {
        var mutexName = CreateMutexName();
        using var first = SingleInstanceLock.TryAcquire(mutexName);

        Assert.NotNull(first);
        Assert.Null(SingleInstanceLock.TryAcquire(mutexName));
    }

    [Fact]
    public void TryAcquireSucceedsAfterTheFirstInstanceIsDisposed()
    {
        var mutexName = CreateMutexName();
        var first = SingleInstanceLock.TryAcquire(mutexName);
        Assert.NotNull(first);

        first.Dispose();

        using var reacquired = SingleInstanceLock.TryAcquire(mutexName);
        Assert.NotNull(reacquired);
    }

    private static string CreateMutexName() => $@"Local\WebSiteMonitor.Tests.{Guid.NewGuid():N}";
}