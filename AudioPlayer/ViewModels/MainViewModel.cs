using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using AudioPlayer.Models;
using AudioPlayer.Services;

namespace AudioPlayer.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly IScheduleManager _scheduleManager;
        private readonly IAudioPlaybackService _audioService;
        private readonly IAutoRunManager _autoRunManager;
        private Schedule? _selectedSchedule;
        private Schedule? _editBackup;
        private bool _isPlaying;
        private bool _isEditMode;
        private string _notificationMessage = "Siap";
        private string _formTitle = "Lihat Jadwal";
        private string? _selectedAudioFilePath;

        public ObservableCollection<Schedule> Schedules { get; } = new();

        public Schedule? SelectedSchedule
        {
            get => _selectedSchedule;
            set
            {
                _selectedSchedule = value;
                OnPropertyChanged();
                if (!_isEditMode)
                {
                    FormTitle = "Lihat Jadwal";
                }

                CommandManager.InvalidateRequerySuggested();
            }
        }

        public bool IsPlaying
        {
            get => _isPlaying;
            set
            {
                _isPlaying = value;
                OnPropertyChanged();
            }
        }

        public bool IsEditMode
        {
            get => _isEditMode;
            private set
            {
                _isEditMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsViewMode));
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public bool IsViewMode => !IsEditMode;

        public string NotificationMessage
        {
            get => _notificationMessage;
            private set
            {
                _notificationMessage = value;
                OnPropertyChanged();
            }
        }

        public string FormTitle
        {
            get => _formTitle;
            private set
            {
                _formTitle = value;
                OnPropertyChanged();
            }
        }

        public string? SelectedAudioFilePath
        {
            get => _selectedAudioFilePath;
            set
            {
                _selectedAudioFilePath = value;
                OnPropertyChanged();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public ICommand AddScheduleCommand { get; }
        public ICommand EditScheduleCommand { get; }
        public ICommand DeleteScheduleCommand { get; }
        public ICommand TestPlayCommand { get; }
        public ICommand SaveScheduleCommand { get; }
        public ICommand CancelEditCommand { get; }
        public ICommand MoveAudioUpCommand { get; }
        public ICommand MoveAudioDownCommand { get; }
        public ICommand RemoveSelectedAudioFileCommand { get; }
        public ICommand ToggleAutoRunCommand { get; }

        public MainViewModel(
            IScheduleManager scheduleManager,
            IAudioPlaybackService audioService,
            IAutoRunManager autoRunManager)
        {
            _scheduleManager = scheduleManager;
            _audioService = audioService;
            _autoRunManager = autoRunManager;

            AddScheduleCommand = new RelayCommand(AddSchedule);
            EditScheduleCommand = new RelayCommand(EditSchedule, CanEditOrDelete);
            DeleteScheduleCommand = new RelayCommand(DeleteSchedule, CanEditOrDelete);
            TestPlayCommand = new RelayCommand(TestPlay, CanTestPlay);
            SaveScheduleCommand = new RelayCommand(SaveSchedule, CanSave);
            CancelEditCommand = new RelayCommand(CancelEdit, CanCancelEdit);
            MoveAudioUpCommand = new RelayCommand(MoveSelectedAudioUp, CanMoveSelectedAudioUp);
            MoveAudioDownCommand = new RelayCommand(MoveSelectedAudioDown, CanMoveSelectedAudioDown);
            RemoveSelectedAudioFileCommand = new RelayCommand(RemoveSelectedAudioFile, CanRemoveSelectedAudioFile);
            ToggleAutoRunCommand = new RelayCommand(ToggleAutoRun);

            _scheduleManager.ScheduleTriggered += OnScheduleTriggered;
            _scheduleManager.StartMonitoring();

            LoadSchedulesAsync();
        }

        private async void LoadSchedulesAsync()
        {
            var schedules = await _scheduleManager.GetSchedulesAsync();
            Schedules.Clear();
            foreach (var schedule in schedules)
            {
                Schedules.Add(schedule);
            }

            SetNotification($"{Schedules.Count} jadwal dimuat");
        }

        private void AddSchedule()
        {
            var newSchedule = new Schedule
            {
                Name = "Jadwal Baru",
                Time = DateTime.Now.TimeOfDay,
                IsActive = true
            };

            Schedules.Add(newSchedule);
            SelectedSchedule = newSchedule;
            _editBackup = CloneSchedule(newSchedule);
            IsEditMode = true;
            FormTitle = "Buat Jadwal";
            SetNotification("Jadwal baru dibuat. Lengkapi data lalu klik Simpan.");
        }

        private void EditSchedule()
        {
            if (SelectedSchedule == null)
            {
                return;
            }

            _editBackup = CloneSchedule(SelectedSchedule);
            IsEditMode = true;
            FormTitle = "Edit Jadwal";
            SetNotification("Mode edit aktif.");
        }

        private async void DeleteSchedule()
        {
            if (SelectedSchedule == null)
            {
                return;
            }

            await _scheduleManager.DeleteScheduleAsync(SelectedSchedule.Id);
            Schedules.Remove(SelectedSchedule);
            SelectedSchedule = null;
            SelectedAudioFilePath = null;
            IsEditMode = false;
            FormTitle = "Lihat Jadwal";
            SetNotification("Jadwal dihapus.");
        }

        private async void TestPlay()
        {
            if (SelectedSchedule == null || SelectedSchedule.AudioFilePaths.Count == 0)
            {
                return;
            }

            IsPlaying = true;
            await _audioService.PlayFilesAsync(SelectedSchedule.AudioFilePaths.ToArray(), SelectedSchedule.Volume);
            IsPlaying = false;
            SetNotification("Tes audio selesai.");
        }

        private async void SaveSchedule()
        {
            if (SelectedSchedule == null)
            {
                return;
            }

            var existing = await _scheduleManager.GetSchedulesAsync();
            if (existing.Any(s => s.Id == SelectedSchedule.Id))
            {
                await _scheduleManager.UpdateScheduleAsync(SelectedSchedule);
            }
            else
            {
                await _scheduleManager.AddScheduleAsync(SelectedSchedule);
            }

            IsEditMode = false;
            _editBackup = null;
            FormTitle = "Lihat Jadwal";
            SetNotification("Jadwal berhasil disimpan.");
            CommandManager.InvalidateRequerySuggested();
        }

        private void CancelEdit()
        {
            if (!IsEditMode || SelectedSchedule == null)
            {
                return;
            }

            if (_editBackup != null)
            {
                ApplyScheduleState(_editBackup, SelectedSchedule);
            }

            IsEditMode = false;
            FormTitle = "Lihat Jadwal";
            SetNotification("Edit dibatalkan.");
            CommandManager.InvalidateRequerySuggested();
        }

        private void ToggleAutoRun()
        {
            if (_autoRunManager.IsAutoRunEnabled())
            {
                _autoRunManager.DisableAutoRun();
            }
            else
            {
                _autoRunManager.EnableAutoRun();
            }

            SetNotification("Pengaturan jalan otomatis diperbarui.");
        }

        private bool CanEditOrDelete() => SelectedSchedule != null;

        private bool CanTestPlay() => SelectedSchedule != null && SelectedSchedule.AudioFilePaths.Count > 0;

        private bool CanSave() => SelectedSchedule != null && IsEditMode;

        private bool CanCancelEdit() => SelectedSchedule != null && IsEditMode;

        public void AddAudioFilesToSelectedSchedule(IEnumerable<string> files)
        {
            if (SelectedSchedule == null)
            {
                return;
            }

            var existing = SelectedSchedule.AudioFileCount;
            SelectedSchedule.AddAudioFiles(files);
            var added = SelectedSchedule.AudioFileCount - existing;
            if (added > 0)
            {
                SelectedAudioFilePath = SelectedSchedule.AudioFilePaths.LastOrDefault();
                SetNotification($"{added} file audio ditambahkan.");
            }

            CommandManager.InvalidateRequerySuggested();
        }

        public void RemoveLastAudioFileFromSelectedSchedule()
        {
            if (SelectedSchedule == null || SelectedSchedule.AudioFileCount == 0)
            {
                return;
            }

            SelectedSchedule.RemoveLastAudioFile();
            SelectedAudioFilePath = SelectedSchedule.AudioFilePaths.LastOrDefault();
            SetNotification("Satu file audio dihapus.");
            CommandManager.InvalidateRequerySuggested();
        }

        public void ReplaceSelectedAudioFile(string replacementPath)
        {
            if (SelectedSchedule == null || string.IsNullOrWhiteSpace(replacementPath))
            {
                return;
            }

            var index = GetSelectedAudioIndex();
            if (index < 0)
            {
                return;
            }

            SelectedSchedule.AudioFilePaths[index] = replacementPath;
            SelectedAudioFilePath = replacementPath;
            SetNotification("Audio terpilih diperbarui.");
            CommandManager.InvalidateRequerySuggested();
        }

        private void MoveSelectedAudioUp()
        {
            if (SelectedSchedule == null)
            {
                return;
            }

            var index = GetSelectedAudioIndex();
            if (index <= 0)
            {
                return;
            }

            var item = SelectedSchedule.AudioFilePaths[index];
            SelectedSchedule.AudioFilePaths.RemoveAt(index);
            SelectedSchedule.AudioFilePaths.Insert(index - 1, item);
            SelectedAudioFilePath = item;
            SetNotification("Urutan audio diperbarui.");
        }

        private void MoveSelectedAudioDown()
        {
            if (SelectedSchedule == null)
            {
                return;
            }

            var index = GetSelectedAudioIndex();
            if (index < 0 || index >= SelectedSchedule.AudioFilePaths.Count - 1)
            {
                return;
            }

            var item = SelectedSchedule.AudioFilePaths[index];
            SelectedSchedule.AudioFilePaths.RemoveAt(index);
            SelectedSchedule.AudioFilePaths.Insert(index + 1, item);
            SelectedAudioFilePath = item;
            SetNotification("Urutan audio diperbarui.");
        }

        private void RemoveSelectedAudioFile()
        {
            if (SelectedSchedule == null)
            {
                return;
            }

            var index = GetSelectedAudioIndex();
            if (index < 0)
            {
                return;
            }

            SelectedSchedule.AudioFilePaths.RemoveAt(index);
            SelectedAudioFilePath = index < SelectedSchedule.AudioFilePaths.Count
                ? SelectedSchedule.AudioFilePaths[index]
                : SelectedSchedule.AudioFilePaths.LastOrDefault();

            SetNotification("Audio terpilih dihapus.");
        }

        private int GetSelectedAudioIndex()
        {
            if (SelectedSchedule == null || string.IsNullOrWhiteSpace(SelectedAudioFilePath))
            {
                return -1;
            }

            return SelectedSchedule.AudioFilePaths.IndexOf(SelectedAudioFilePath);
        }

        private bool CanMoveSelectedAudioUp()
        {
            var index = GetSelectedAudioIndex();
            return SelectedSchedule != null && index > 0;
        }

        private bool CanMoveSelectedAudioDown()
        {
            var index = GetSelectedAudioIndex();
            return SelectedSchedule != null && index >= 0 && index < SelectedSchedule.AudioFilePaths.Count - 1;
        }

        private bool CanRemoveSelectedAudioFile()
        {
            return SelectedSchedule != null && GetSelectedAudioIndex() >= 0;
        }

        private async void OnScheduleTriggered(object? sender, Schedule schedule)
        {
            IsPlaying = true;
            await _audioService.PlayFilesAsync(schedule.AudioFilePaths.ToArray(), schedule.Volume);
            IsPlaying = false;
            SetNotification($"Terpicu: {schedule.Name}");
        }

        private void SetNotification(string message)
        {
            NotificationMessage = message;
        }

        private static Schedule CloneSchedule(Schedule source)
        {
            return new Schedule
            {
                Id = source.Id,
                Name = source.Name,
                Time = source.Time,
                AudioFilePaths = [.. source.AudioFilePaths],
                IsActive = source.IsActive,
                IsRepeatDaily = source.IsRepeatDaily,
                ScheduledDay = source.ScheduledDay,
                ScheduledDays = [.. source.ScheduledDays],
                LastPlayed = source.LastPlayed,
                Volume = source.Volume
            };
        }

        private static void ApplyScheduleState(Schedule source, Schedule target)
        {
            target.Name = source.Name;
            target.Time = source.Time;
            target.AudioFilePaths = [.. source.AudioFilePaths];
            target.IsActive = source.IsActive;
            target.IsRepeatDaily = source.IsRepeatDaily;
            target.ScheduledDay = source.ScheduledDay;
            target.ScheduledDays = [.. source.ScheduledDays];
            target.LastPlayed = source.LastPlayed;
            target.Volume = source.Volume;
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

        public void Execute(object? parameter) => _execute();
    }
}
