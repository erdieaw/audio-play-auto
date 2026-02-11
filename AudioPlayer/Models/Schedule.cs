using System;
using System.Collections.Generic;

namespace AudioPlayer.Models
{
    public class Schedule
    {
        private string? _id;
        public string Id
        {
            get => _id ??= Guid.NewGuid().ToString();
            set => _id = value;
        }
        public string Name { get; set; } = "";

        private TimeSpan _time;
        public TimeSpan Time
        {
            get => _time;
            set 
            {
                if (value < TimeSpan.Zero)
                    throw new ArgumentOutOfRangeException(nameof(Time), "Time cannot be negative");
                _time = value.TotalDays >= 1 ? TimeSpan.FromDays(value.TotalDays % 1) : value;
            }
        }

        public List<string> AudioFilePaths { get; set; } = new();
        public bool IsActive { get; set; } = true;
        public bool IsRepeatDaily { get; set; } = true;
        public DateTime? LastPlayed { get; set; }

        private int _volume = 80;
        public int Volume
        {
            get => _volume;
            set => _volume = Math.Clamp(value, 0, 100);
        }
    }
}
