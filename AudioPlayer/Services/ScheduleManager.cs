using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Timers;
using System.Threading.Tasks;
using Timer = System.Timers.Timer;
using AudioPlayer.Models;

namespace AudioPlayer.Services
{
    public class ScheduleManager : IScheduleManager, IDisposable
    {
        private static readonly TimeSpan TriggerWindow = TimeSpan.FromMinutes(1);
        private readonly IScheduleStorage _storage;
        private readonly Timer _checkTimer;
        private readonly SemaphoreSlim _checkLock = new(1, 1);
        private List<Schedule> _schedules = new();

        public event EventHandler<Schedule>? ScheduleTriggered;

        public ScheduleManager(IScheduleStorage storage)
        {
            _storage = storage;
            _checkTimer = new Timer(1000);
            _checkTimer.Elapsed += CheckSchedules;
        }

        public async Task<List<Schedule>> GetSchedulesAsync()
        {
            var settings = await _storage.LoadSettingsAsync();
            _schedules = settings.Schedules.ToList();
            return new List<Schedule>(_schedules);
        }

        public async Task AddScheduleAsync(Schedule schedule)
        {
            var settings = await _storage.LoadSettingsAsync();
            settings.Schedules.Add(schedule);
            await _storage.SaveSettingsAsync(settings);
            _schedules = settings.Schedules.ToList();
        }

        public async Task UpdateScheduleAsync(Schedule schedule)
        {
            var settings = await _storage.LoadSettingsAsync();
            var index = settings.Schedules.FindIndex(s => s.Id == schedule.Id);
            if (index >= 0)
            {
                settings.Schedules[index] = schedule;
                await _storage.SaveSettingsAsync(settings);
                _schedules = settings.Schedules.ToList();
            }
        }

        public async Task DeleteScheduleAsync(string scheduleId)
        {
            var settings = await _storage.LoadSettingsAsync();
            settings.Schedules.RemoveAll(s => s.Id == scheduleId);
            await _storage.SaveSettingsAsync(settings);
            _schedules = settings.Schedules.ToList();
        }

        public void StartMonitoring()
        {
            _checkTimer.Start();
        }

        public void StopMonitoring()
        {
            _checkTimer.Stop();
        }

        private async void CheckSchedules(object? sender, ElapsedEventArgs e)
        {
            if (!await _checkLock.WaitAsync(0))
            {
                return;
            }

            try
            {
                var now = e.SignalTime;
                foreach (var schedule in _schedules.ToList())
                {
                    if (!ScheduleTriggerEvaluator.ShouldTrigger(schedule, now, TriggerWindow))
                    {
                        continue;
                    }

                    schedule.LastPlayed = now;
                    await UpdateScheduleAsync(schedule);
                    ScheduleTriggered?.Invoke(this, schedule);
                }
            }
            finally
            {
                _checkLock.Release();
            }
        }

        public void Dispose()
        {
            _checkLock.Dispose();
            _checkTimer?.Dispose();
        }
    }
}
