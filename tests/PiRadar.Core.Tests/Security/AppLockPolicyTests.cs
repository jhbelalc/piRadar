using PiRadar.Core.Security;

namespace PiRadar.Core.Tests.Security;

public class AppLockPolicyTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("1", true)]
    [InlineData(" 1 ", true)]
    [InlineData("0", false)]
    [InlineData("true", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ParseEnabled_IsTolerant(string? value, bool expected) =>
        Assert.Equal(expected, AppLockPolicy.ParseEnabled(value));

    [Theory]
    [InlineData("0", 0)]
    [InlineData("60", 60)]
    [InlineData("300", 300)]
    [InlineData("120", 60)]
    [InlineData("-5", 60)]
    [InlineData("abc", 60)]
    [InlineData("", 60)]
    [InlineData(null, 60)]
    public void ParseTimeout_UnknownFallsBackToDefault(string? value, int expectedSeconds) =>
        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), AppLockPolicy.ParseTimeout(value));

    [Fact]
    public void FormatTimeout_RoundTrips()
    {
        foreach (var option in AppLockPolicy.TimeoutOptions)
        {
            Assert.Equal(option, AppLockPolicy.ParseTimeout(AppLockPolicy.FormatTimeout(option)));
        }
    }

    [Fact]
    public void ShouldLock_DisabledOrNeverBackgrounded_DoesNotLock()
    {
        Assert.False(AppLockPolicy.ShouldLock(false, TimeSpan.Zero, Now.AddHours(-1), Now));
        Assert.False(AppLockPolicy.ShouldLock(true, TimeSpan.Zero, null, Now));
    }

    [Fact]
    public void ShouldLock_ZeroTimeout_AlwaysLocks() =>
        Assert.True(AppLockPolicy.ShouldLock(true, TimeSpan.Zero, Now, Now));

    [Fact]
    public void ShouldLock_LocksOnlyAfterTimeout()
    {
        var timeout = TimeSpan.FromSeconds(60);
        Assert.False(AppLockPolicy.ShouldLock(true, timeout, Now.AddSeconds(-59), Now));
        Assert.True(AppLockPolicy.ShouldLock(true, timeout, Now.AddSeconds(-60), Now));
        Assert.True(AppLockPolicy.ShouldLock(true, timeout, Now.AddMinutes(-10), Now));
    }

    [Fact]
    public void ShouldLock_ClockMovedBackwards_Locks() =>
        Assert.True(AppLockPolicy.ShouldLock(true, TimeSpan.FromSeconds(300), Now.AddMinutes(5), Now));

    [Theory]
    [InlineData(0, false, 0)]
    [InlineData(60, false, 60)]
    [InlineData(0, true, 300)]
    [InlineData(60, true, 300)]
    [InlineData(300, true, 300)]
    public void EffectiveTimeout_ExternalFlowHasAFiveMinuteFloor(int seconds, bool external, int expectedSeconds) =>
        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds),
            AppLockPolicy.EffectiveTimeout(TimeSpan.FromSeconds(seconds), external));

    [Fact]
    public void ShouldLock_AfterExternalFlow_LocksOnlyPastTheFloor()
    {
        var effective = AppLockPolicy.EffectiveTimeout(TimeSpan.Zero, true);
        Assert.False(AppLockPolicy.ShouldLock(true, effective, Now.AddMinutes(-2), Now));
        Assert.True(AppLockPolicy.ShouldLock(true, effective, Now.AddHours(-1), Now));
    }
}
