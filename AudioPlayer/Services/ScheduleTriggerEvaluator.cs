using System;
using AudioPlayer.Models;

namespace AudioPlayer.Services
{
    public static class ScheduleTriggerEvaluator
    {
        public static bool ShouldTrigger(Schedule schedule, DateTime now, TimeSpan triggerWindow)
        {
            if (!schedule.IsActive)
            {
                return false;
            }

            if (schedule.ScheduledDays.Count > 0)
            {
                if (!schedule.ScheduledDays.Contains(now.DayOfWeek))
                {
                    return false;
                }
            }
            else if (schedule.ScheduledDay.HasValue && schedule.ScheduledDay.Value != now.DayOfWeek)
            {
                return false;
            }

            var scheduledDateTime = now.Date.Add(schedule.Time);
            if (now < scheduledDateTime)
            {
                return false;
            }

            if (now - scheduledDateTime > triggerWindow)
            {
                return false;
            }

            if (schedule.IsRepeatDaily)
            {
                return !schedule.LastPlayed.HasValue || schedule.LastPlayed.Value.Date < now.Date;
            }

            return !schedule.LastPlayed.HasValue;
        }
    }
}
