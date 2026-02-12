using AudioPlayer.Models;

namespace AudioPlayer.Tests;

public class ScheduleModelTests
{
    [Fact]
    public void Id_IsStableAcrossReads()
    {
        var schedule = new Schedule();

        var first = schedule.Id;
        var second = schedule.Id;

        Assert.Equal(first, second);
    }

    [Fact]
    public void Time_ThrowsForNegativeValue()
    {
        var schedule = new Schedule();

        Assert.Throws<ArgumentOutOfRangeException>(() => schedule.Time = TimeSpan.FromMinutes(-1));
    }

    [Fact]
    public void Time_Wraps_WhenGreaterThanOneDay()
    {
        var schedule = new Schedule();

        schedule.Time = TimeSpan.FromHours(26);

        Assert.InRange((schedule.Time - TimeSpan.FromHours(2)).Duration(), TimeSpan.Zero, TimeSpan.FromTicks(1));
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(50, 50)]
    [InlineData(250, 100)]
    public void Volume_IsClampedToRange(int input, int expected)
    {
        var schedule = new Schedule();

        schedule.Volume = input;

        Assert.Equal(expected, schedule.Volume);
    }

    [Fact]
    public void ScheduledDaysDisplay_UsesIndonesianAbbreviations()
    {
        var schedule = new Schedule();
        schedule.ScheduledDays.Add(DayOfWeek.Monday);
        schedule.ScheduledDays.Add(DayOfWeek.Thursday);

        Assert.Equal("Sen, Kam", schedule.ScheduledDaysDisplay);
    }

    [Fact]
    public void ScheduledDaysDisplay_UsesSetiapHari_WhenNoDaySelected()
    {
        var schedule = new Schedule();

        Assert.Equal("Setiap hari", schedule.ScheduledDaysDisplay);
    }
}
