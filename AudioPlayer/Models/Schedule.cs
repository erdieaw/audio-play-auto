using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace AudioPlayer.Models
{
    public class Schedule : INotifyPropertyChanged
    {
        private string? _id;

        public string Id
        {
            get => _id ??= Guid.NewGuid().ToString();
            set
            {
                _id = value;
                OnPropertyChanged();
            }
        }

        private string _name = "";

        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                OnPropertyChanged();
            }
        }

        private TimeSpan _time;

        public TimeSpan Time
        {
            get => _time;
            set
            {
                if (value < TimeSpan.Zero)
                {
                    throw new ArgumentOutOfRangeException(nameof(Time), "Time cannot be negative");
                }

                _time = value.TotalDays >= 1 ? TimeSpan.FromDays(value.TotalDays % 1) : value;
                OnPropertyChanged();
            }
        }

        private ObservableCollection<string> _audioFilePaths = [];

        public ObservableCollection<string> AudioFilePaths
        {
            get => _audioFilePaths;
            set
            {
                if (_audioFilePaths == value)
                {
                    return;
                }

                if (_audioFilePaths != null)
                {
                    _audioFilePaths.CollectionChanged -= AudioFilePaths_CollectionChanged;
                }

                _audioFilePaths = value ?? [];
                _audioFilePaths.CollectionChanged += AudioFilePaths_CollectionChanged;
                OnPropertyChanged();
                OnPropertyChanged(nameof(AudioFileCount));
            }
        }

        public int AudioFileCount => AudioFilePaths.Count;

        private bool _isActive = true;

        public bool IsActive
        {
            get => _isActive;
            set
            {
                _isActive = value;
                OnPropertyChanged();
            }
        }

        private bool _isRepeatDaily = true;

        public bool IsRepeatDaily
        {
            get => _isRepeatDaily;
            set
            {
                _isRepeatDaily = value;
                OnPropertyChanged();
            }
        }

        private DateTime? _lastPlayed;

        public DateTime? LastPlayed
        {
            get => _lastPlayed;
            set
            {
                _lastPlayed = value;
                OnPropertyChanged();
            }
        }

        private DayOfWeek? _scheduledDay;

        public DayOfWeek? ScheduledDay
        {
            get => _scheduledDay;
            set
            {
                _scheduledDay = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ScheduledDaysDisplay));
            }
        }

        private ObservableCollection<DayOfWeek> _scheduledDays = [];

        public ObservableCollection<DayOfWeek> ScheduledDays
        {
            get => _scheduledDays;
            set
            {
                if (_scheduledDays == value)
                {
                    return;
                }

                if (_scheduledDays != null)
                {
                    _scheduledDays.CollectionChanged -= ScheduledDays_CollectionChanged;
                }

                _scheduledDays = value ?? [];
                _scheduledDays.CollectionChanged += ScheduledDays_CollectionChanged;
                OnPropertyChanged();
                OnScheduledDaysUpdated();
            }
        }

        public string ScheduledDaysDisplay => ScheduledDays.Count == 0
            ? (ScheduledDay.HasValue ? GetDayLabel(ScheduledDay.Value) : "Setiap hari")
            : string.Join(", ", ScheduledDays
                .OrderBy(static d => ((int)d + 6) % 7)
                .Select(GetDayLabel));

        public bool IsMondaySelected
        {
            get => ScheduledDays.Contains(DayOfWeek.Monday);
            set => SetDaySelected(DayOfWeek.Monday, value);
        }

        public bool IsTuesdaySelected
        {
            get => ScheduledDays.Contains(DayOfWeek.Tuesday);
            set => SetDaySelected(DayOfWeek.Tuesday, value);
        }

        public bool IsWednesdaySelected
        {
            get => ScheduledDays.Contains(DayOfWeek.Wednesday);
            set => SetDaySelected(DayOfWeek.Wednesday, value);
        }

        public bool IsThursdaySelected
        {
            get => ScheduledDays.Contains(DayOfWeek.Thursday);
            set => SetDaySelected(DayOfWeek.Thursday, value);
        }

        public bool IsFridaySelected
        {
            get => ScheduledDays.Contains(DayOfWeek.Friday);
            set => SetDaySelected(DayOfWeek.Friday, value);
        }

        public bool IsSaturdaySelected
        {
            get => ScheduledDays.Contains(DayOfWeek.Saturday);
            set => SetDaySelected(DayOfWeek.Saturday, value);
        }

        public bool IsSundaySelected
        {
            get => ScheduledDays.Contains(DayOfWeek.Sunday);
            set => SetDaySelected(DayOfWeek.Sunday, value);
        }

        private int _volume = 80;
        public int Volume
        {
            get => _volume;
            set
            {
                _volume = Math.Clamp(value, 0, 100);
                OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public Schedule()
        {
            _audioFilePaths.CollectionChanged += AudioFilePaths_CollectionChanged;
            _scheduledDays.CollectionChanged += ScheduledDays_CollectionChanged;
        }

        public void AddAudioFiles(IEnumerable<string> files)
        {
            foreach (var file in files.Where(path => !string.IsNullOrWhiteSpace(path)))
            {
                AudioFilePaths.Add(file);
            }
        }

        public void RemoveLastAudioFile()
        {
            if (AudioFilePaths.Count == 0)
            {
                return;
            }

            AudioFilePaths.RemoveAt(AudioFilePaths.Count - 1);
        }

        private void AudioFilePaths_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(AudioFileCount));
        }

        private void ScheduledDays_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            OnScheduledDaysUpdated();
        }

        private void SetDaySelected(DayOfWeek day, bool selected)
        {
            if (selected)
            {
                if (!ScheduledDays.Contains(day))
                {
                    ScheduledDays.Add(day);
                }

                return;
            }

            if (ScheduledDays.Contains(day))
            {
                ScheduledDays.Remove(day);
            }
        }

        private void OnScheduledDaysUpdated()
        {
            OnPropertyChanged(nameof(ScheduledDaysDisplay));
            OnPropertyChanged(nameof(IsMondaySelected));
            OnPropertyChanged(nameof(IsTuesdaySelected));
            OnPropertyChanged(nameof(IsWednesdaySelected));
            OnPropertyChanged(nameof(IsThursdaySelected));
            OnPropertyChanged(nameof(IsFridaySelected));
            OnPropertyChanged(nameof(IsSaturdaySelected));
            OnPropertyChanged(nameof(IsSundaySelected));
        }

        private static string GetDayLabel(DayOfWeek day)
        {
            return day switch
            {
                DayOfWeek.Monday => "Sen",
                DayOfWeek.Tuesday => "Sel",
                DayOfWeek.Wednesday => "Rab",
                DayOfWeek.Thursday => "Kam",
                DayOfWeek.Friday => "Jum",
                DayOfWeek.Saturday => "Sab",
                DayOfWeek.Sunday => "Min",
                _ => day.ToString()
            };
        }

        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
