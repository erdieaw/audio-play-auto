using System;
using System.Collections.Generic;
using System.Linq;
using System.Timers;
using System.Threading.Tasks;
using Timer = System.Timers.Timer;
using AudioPlayer.Models;

namespace AudioPlayer.Services
{
    public class ScheduleManager : IScheduleManager, IDisposable
    {
        private readonly IScheduleStorage _storage;
        private readonly Timer _checkTimer;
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
            var currentTime = DateTime.Now.TimeOfDay;
            var currentDate = DateTime.Now.Date;

            foreach (var schedule in _schedules.Where(s => s.IsActive))
            {
                var shouldPlay = false;

                if (schedule.IsRepeatDaily)
                {
                    if (schedule.Time == currentTime && 
                        (!schedule.LastPlayed.HasValue || schedule.LastPlayed.Value.Date < currentDate))
                    {
                        shouldPlay = true;
                    }
                }
                else
                {
                    if (schedule.Time == currentTime && !schedule.LastPlayed.HasValue)
                    {
                        shouldPlay = true;
                    }
                }

                if (shouldPlay)
                {
                    schedule.LastPlayed = DateTime.Now;
                    await UpdateScheduleAsync(schedule);
                    ScheduleTriggered?.Invoke(this, schedule);
                }
            }
        }

        public void Dispose()
        {
            _checkTimer?.Dispose();
        }
    }
}