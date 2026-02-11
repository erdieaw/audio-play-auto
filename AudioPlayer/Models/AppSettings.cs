using System.Collections.Generic;

namespace AudioPlayer.Models
{
    public class AppSettings
    {
        public int SchemaVersion { get; set; } = 1;
        public List<Schedule> Schedules { get; set; } = new();
        public bool MinimizeToTray { get; set; } = true;
        public bool AutoStartWithWindows { get; set; } = true;
        public bool ShowNotifications { get; set; } = true;
    }
}
