using AudioPlayer.Models;
using AudioPlayer.Services;

namespace AudioPlayer.Tests;

public class ScheduleManagerTests
{
    [Fact]
    public async Task AddUpdateDelete_WorksAgainstStorage()
    {
        var storage = new InMemoryScheduleStorage();
        var manager = new ScheduleManager(storage);

        var schedule = new Schedule
        {
            Name = "Morning",
            Time = TimeSpan.FromHours(7),
            AudioFilePaths = ["bell.wav"]
        };

        await manager.AddScheduleAsync(schedule);
        var afterAdd = await manager.GetSchedulesAsync();
        Assert.Single(afterAdd);

        schedule.Name = "Morning Updated";
        await manager.UpdateScheduleAsync(schedule);
        var afterUpdate = await manager.GetSchedulesAsync();
        Assert.Equal("Morning Updated", afterUpdate[0].Name);

        await manager.DeleteScheduleAsync(schedule.Id);
        var afterDelete = await manager.GetSchedulesAsync();
        Assert.Empty(afterDelete);

        manager.Dispose();
    }

    [Fact]
    public async Task Monitoring_TriggersScheduleWithinWindow()
    {
        var storage = new InMemoryScheduleStorage();
        var manager = new ScheduleManager(storage);
        var tcs = new TaskCompletionSource<Schedule>(TaskCreationOptions.RunContinuationsAsynchronously);

        var schedule = new Schedule
        {
            Name = "TriggerTest",
            Time = DateTime.Now.AddSeconds(-10).TimeOfDay,
            AudioFilePaths = ["bell.wav"],
            IsActive = true,
            IsRepeatDaily = true
        };

        await manager.AddScheduleAsync(schedule);
        await manager.GetSchedulesAsync();

        manager.ScheduleTriggered += (_, s) => tcs.TrySetResult(s);
        manager.StartMonitoring();

        var completed = await Task.WhenAny(tcs.Task, Task.Delay(2500));
        manager.StopMonitoring();
        manager.Dispose();

        Assert.Equal(tcs.Task, completed);
        var triggered = await tcs.Task;
        Assert.Equal(schedule.Id, triggered.Id);
    }

    private sealed class InMemoryScheduleStorage : IScheduleStorage
    {
        private AppSettings _settings = new();

        public Task<AppSettings> LoadSettingsAsync()
        {
            var clone = new AppSettings
            {
                Schedules = _settings.Schedules
                    .Select(s => new Schedule
                    {
                        Id = s.Id,
                        Name = s.Name,
                        Time = s.Time,
                        AudioFilePaths = [.. s.AudioFilePaths],
                        IsActive = s.IsActive,
                        IsRepeatDaily = s.IsRepeatDaily,
                        ScheduledDay = s.ScheduledDay,
                        ScheduledDays = [.. s.ScheduledDays],
                        LastPlayed = s.LastPlayed,
                        Volume = s.Volume
                    })
                    .ToList(),
                MinimizeToTray = _settings.MinimizeToTray,
                AutoStartWithWindows = _settings.AutoStartWithWindows,
                ShowNotifications = _settings.ShowNotifications
            };

            return Task.FromResult(clone);
        }

        public Task SaveSettingsAsync(AppSettings settings)
        {
            _settings = settings;
            return Task.CompletedTask;
        }

        public string GetConfigFilePath() => "memory";
    }
}
