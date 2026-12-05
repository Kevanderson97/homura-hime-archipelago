using HomuraHimeAP.Core;
using Xunit;

namespace HomuraHimeAP.Tests;

public class LockWatchTests
{
    private static int FramesUntilRelease(LockWatch watch, bool held, bool switchedOff, int limit = 200)
    {
        for (var frame = 1; frame <= limit; frame++)
            if (watch.ShouldRelease(held, switchedOff)) return frame;
        return -1;
    }

    [Fact]
    public void ALockHeldBySomethingSwitchedOffIsReleasedAfterTheGracePeriod() =>
        Assert.Equal(60, FramesUntilRelease(new LockWatch(60), held: true, switchedOff: true));

    [Fact]
    public void ALockHeldByARunningHolderIsNeverReleased() =>
        Assert.Equal(-1, FramesUntilRelease(new LockWatch(60), held: true, switchedOff: false));

    [Fact]
    public void NoLockMeansNothingToRelease() =>
        Assert.Equal(-1, FramesUntilRelease(new LockWatch(60), held: false, switchedOff: true));

    [Fact]
    public void AHolderThatComesBackBeforeTheGracePeriodEndsIsLeftAlone()
    {
        var watch = new LockWatch(60);
        for (var i = 0; i < 59; i++) Assert.False(watch.ShouldRelease(true, true));

        Assert.False(watch.ShouldRelease(true, false)); // switched on again: the count starts over
        for (var i = 0; i < 59; i++) Assert.False(watch.ShouldRelease(true, true));
        Assert.True(watch.ShouldRelease(true, true));
    }

    [Fact]
    public void TheReleaseIsGivenOnce()
    {
        var watch = new LockWatch(3);
        Assert.False(watch.ShouldRelease(true, true));
        Assert.False(watch.ShouldRelease(true, true));
        Assert.True(watch.ShouldRelease(true, true));
        Assert.False(watch.ShouldRelease(true, true)); // the count restarts
    }
}
