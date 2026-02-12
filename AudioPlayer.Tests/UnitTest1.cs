using AudioPlayer.Models;
using AudioPlayer.Services;
using NAudio.Wave;

namespace AudioPlayer.Tests;

public class ScheduleTriggerEvaluatorTests
{
    [Fact]
    public void ShouldTrigger_WhenNowExactlyAtScheduledTime()
    {
        var schedule = CreateSchedule(TimeSpan.FromHours(10), isRepeatDaily: true, lastPlayed: null);
        var now = DateTime.Today.AddHours(10);

        var result = ScheduleTriggerEvaluator.ShouldTrigger(schedule, now, TimeSpan.FromMinutes(1));

        Assert.True(result);
    }

    [Fact]
    public void ShouldTrigger_WhenNowIsWithinToleranceAfterScheduledTime()
    {
        var schedule = CreateSchedule(TimeSpan.FromHours(10), isRepeatDaily: true, lastPlayed: null);
        var now = DateTime.Today.AddHours(10).AddSeconds(40);

        var result = ScheduleTriggerEvaluator.ShouldTrigger(schedule, now, TimeSpan.FromMinutes(1));

        Assert.True(result);
    }

    [Fact]
    public void ShouldNotTrigger_WhenNowIsBeforeScheduledTime()
    {
        var schedule = CreateSchedule(TimeSpan.FromHours(10), isRepeatDaily: true, lastPlayed: null);
        var now = DateTime.Today.AddHours(9).AddMinutes(59).AddSeconds(30);

        var result = ScheduleTriggerEvaluator.ShouldTrigger(schedule, now, TimeSpan.FromMinutes(1));

        Assert.False(result);
    }

    [Fact]
    public void ShouldNotTrigger_WhenNowOutsideToleranceWindow()
    {
        var schedule = CreateSchedule(TimeSpan.FromHours(10), isRepeatDaily: true, lastPlayed: null);
        var now = DateTime.Today.AddHours(10).AddMinutes(2);

        var result = ScheduleTriggerEvaluator.ShouldTrigger(schedule, now, TimeSpan.FromMinutes(1));

        Assert.False(result);
    }

    [Fact]
    public void ShouldNotTrigger_DailyScheduleAlreadyPlayedToday()
    {
        var schedule = CreateSchedule(TimeSpan.FromHours(10), isRepeatDaily: true, lastPlayed: DateTime.Today.AddHours(9));
        var now = DateTime.Today.AddHours(10).AddSeconds(10);

        var result = ScheduleTriggerEvaluator.ShouldTrigger(schedule, now, TimeSpan.FromMinutes(1));

        Assert.False(result);
    }

    [Fact]
    public void ShouldNotTrigger_OneTimeScheduleAlreadyPlayed()
    {
        var schedule = CreateSchedule(TimeSpan.FromHours(10), isRepeatDaily: false, lastPlayed: DateTime.Today.AddDays(-1));
        var now = DateTime.Today.AddHours(10).AddSeconds(10);

        var result = ScheduleTriggerEvaluator.ShouldTrigger(schedule, now, TimeSpan.FromMinutes(1));

        Assert.False(result);
    }

    [Fact]
    public void ShouldNotTrigger_WhenScheduledDayDoesNotMatch()
    {
        var schedule = CreateSchedule(TimeSpan.FromHours(10), isRepeatDaily: true, lastPlayed: null);
        schedule.ScheduledDays.Add(DayOfWeek.Monday);
        var now = DateTime.Today.AddHours(10).AddSeconds(5);

        if (now.DayOfWeek == DayOfWeek.Monday)
        {
            now = now.AddDays(1);
        }

        var result = ScheduleTriggerEvaluator.ShouldTrigger(schedule, now, TimeSpan.FromMinutes(1));

        Assert.False(result);
    }

    [Fact]
    public void ShouldTrigger_WhenScheduledDayMatches()
    {
        var schedule = CreateSchedule(TimeSpan.FromHours(10), isRepeatDaily: true, lastPlayed: null);
        var now = DateTime.Today.AddHours(10).AddSeconds(5);
        schedule.ScheduledDays.Add(now.DayOfWeek);

        var result = ScheduleTriggerEvaluator.ShouldTrigger(schedule, now, TimeSpan.FromMinutes(1));

        Assert.True(result);
    }

    [Fact]
    public void ShouldTrigger_WhenTodayIsOneOfMultipleScheduledDays()
    {
        var schedule = CreateSchedule(TimeSpan.FromHours(10), isRepeatDaily: true, lastPlayed: null);
        var now = DateTime.Today.AddHours(10).AddSeconds(5);

        schedule.ScheduledDays.Add(DayOfWeek.Monday);
        schedule.ScheduledDays.Add(DayOfWeek.Thursday);
        if (now.DayOfWeek != DayOfWeek.Monday && now.DayOfWeek != DayOfWeek.Thursday)
        {
            now = now.AddDays((DayOfWeek.Monday - now.DayOfWeek + 7) % 7);
        }

        var result = ScheduleTriggerEvaluator.ShouldTrigger(schedule, now, TimeSpan.FromMinutes(1));

        Assert.True(result);
    }

    private static Schedule CreateSchedule(TimeSpan time, bool isRepeatDaily, DateTime? lastPlayed)
    {
        return new Schedule
        {
            Time = time,
            IsActive = true,
            IsRepeatDaily = isRepeatDaily,
            LastPlayed = lastPlayed
        };
    }
}

public class AudioPlaybackServiceTests
{
    [Fact]
    public async Task StopDuringPlayback_DoesNotThrow()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"audioplayer-test-{Guid.NewGuid():N}.wav");
        CreateSilentWaveFile(tempFile, milliseconds: 800);

        try
        {
            using var service = new AudioPlaybackService();
            var playTask = service.PlayFilesAsync(new[] { tempFile }, 50);

            await Task.Delay(100);
            await service.StopAsync();

            var exception = await Record.ExceptionAsync(() => playTask);
            Assert.Null(exception);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }

    private static void CreateSilentWaveFile(string path, int milliseconds)
    {
        var format = new WaveFormat(8000, 16, 1);
        var totalSamples = format.SampleRate * milliseconds / 1000;
        var buffer = new byte[totalSamples * format.BlockAlign];

        using var writer = new WaveFileWriter(path, format);
        writer.Write(buffer, 0, buffer.Length);
    }
}
