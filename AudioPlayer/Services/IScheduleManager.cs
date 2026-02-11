using System;
using System.Collections.Generic;
using AudioPlayer.Models;

namespace AudioPlayer.Services
{
    public interface IScheduleManager
    {
        Task<List<Schedule>> GetSchedulesAsync();
        Task AddScheduleAsync(Schedule schedule);
        Task UpdateScheduleAsync(Schedule schedule);
        Task DeleteScheduleAsync(string scheduleId);
        event EventHandler<Schedule>? ScheduleTriggered;
        void StartMonitoring();
        void StopMonitoring();
    }
}