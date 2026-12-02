using Jellyfin.Plugin.Julekalender;
using Xunit;

namespace Jellyfin.Plugin.Julekalender.Tests;

public class UnlockScheduleTests
{
    [Theory]
    [InlineData(2026, 12, 1, 1)]
    [InlineData(2026, 12, 2, 2)]
    [InlineData(2026, 12, 23, 23)]
    [InlineData(2026, 12, 24, int.MaxValue)]
    [InlineData(2026, 12, 31, int.MaxValue)]
    [InlineData(2026, 11, 30, int.MaxValue)]
    [InlineData(2027, 1, 1, int.MaxValue)]
    public void OpenUpTo_DefaultRules(int y, int m, int d, int expected)
        => Assert.Equal(expected, UnlockSchedule.OpenUpTo(new DateTime(y, m, d), 24, false));

    [Theory]
    [InlineData(11, 30, 0)]
    [InlineData(1, 15, 0)]
    [InlineData(12, 5, 5)]
    public void OpenUpTo_LockedOutsideDecember(int m, int d, int expected)
        => Assert.Equal(expected, UnlockSchedule.OpenUpTo(new DateTime(2026, m, d), 24, true));

    [Fact]
    public void OpenUpTo_CustomLastDay()
    {
        Assert.Equal(24, UnlockSchedule.OpenUpTo(new DateTime(2026, 12, 24), 25, false));
        Assert.Equal(int.MaxValue, UnlockSchedule.OpenUpTo(new DateTime(2026, 12, 25), 25, false));
    }

    [Fact]
    public void Today_UsesTimeZone_NotServerClock()
    {
        // 23:30 UTC on 1 December is already 2 December in Copenhagen.
        var utc = new DateTime(2026, 12, 1, 23, 30, 0, DateTimeKind.Utc);
        Assert.Equal(new DateTime(2026, 12, 2), UnlockSchedule.Today(utc, "Europe/Copenhagen"));
        Assert.Equal(new DateTime(2026, 12, 1), UnlockSchedule.Today(utc, "UTC"));
    }

    [Fact]
    public void Today_UnknownZone_FallsBackToServerTime()
    {
        var utc = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal(utc.ToLocalTime().Date, UnlockSchedule.Today(utc, "Not/AZone"));
    }

    [Theory]
    [InlineData(7, "whatever.mkv", 7)]
    [InlineData(null, "/m/Jul på vesterbro - Ep07.mkv", 7)]
    [InlineData(null, "Show.S01E12.1080p.mkv", 12)]
    [InlineData(null, "Afsnit 3.mkv", 3)]
    [InlineData(null, "Julekalender episode 24.mp4", 24)]
    [InlineData(null, "Pagten (2009).mkv", null)]
    [InlineData(0, null, null)]
    public void EpisodeNumber_FromMetadataOrFileName(int? index, string? path, int? expected)
        => Assert.Equal(expected, UnlockSchedule.EpisodeNumber(index, path));

    [Theory]
    [InlineData("Julekalendere", true)]
    [InlineData("Christmas", true)]
    [InlineData("Adventskalender", true)]
    [InlineData("Film", false)]
    public void LooksLikeChristmasLibrary(string name, bool expected)
        => Assert.Equal(expected, UnlockSchedule.LooksLikeChristmasLibrary(name));
}
