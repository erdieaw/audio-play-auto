using System;
using System.Collections.Generic;

namespace AudioPlayer.Models
{
    public class Schedule
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = "";
        public TimeSpan Time { get; set; }
        public List<string> AudioFilePaths { get; set; } = new();
        public bool IsActive { get; set; } = true;
        public bool IsRepeatDaily { get; set; } = true;
        public DateTime? LastPlayed { get; set; }
        public int Volume { get; set; } = 80;
    }
}
