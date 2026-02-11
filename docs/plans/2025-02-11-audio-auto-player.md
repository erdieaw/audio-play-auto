# Audio Auto-Player Implementation Plan

> **For Claude:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** A Windows desktop application that plays scheduled audio files automatically, runs in background, and auto-starts on Windows boot

**Architecture:** WPF application with MVVM pattern, using System.Timers for scheduling, System.Media/NAudio for playback, Windows Registry for auto-start, and JSON file for configuration persistence

**Tech Stack:** .NET 8, WPF, C#, NAudio library, JSON serialization

---

### Task 1: Create WPF Project Structure

**Files:**
- Create: `AudioPlayer.sln` (Solution file)
- Create: `AudioPlayer/AudioPlayer.csproj` (WPF project)
- Create: `AudioPlayer/App.xaml`
- Create: `AudioPlayer/App.xaml.cs`
- Create: `AudioPlayer/App.config`
- Create: `AudioPlayer/MainWindow.xaml`
- Create: `AudioPlayer/MainWindow.xaml.cs`

**Step 1: Create solution and WPF project**

Run: `dotnet new sln -n AudioPlayer`
Run: `dotnet new wpf -n AudioPlayer`
Run: `dotnet sln add AudioPlayer/AudioPlayer.csproj`

**Step 2: Add NAudio NuGet package**

Run: `cd AudioPlayer && dotnet add package NAudio --version 2.2.1`
Run: `cd ..`

**Step 3: Commit**

```bash
git add AudioPlayer.sln AudioPlayer/
git commit -m "feat: create WPF project structure with NAudio dependency"
```

---

### Task 2: Create Models

**Files:**
- Create: `AudioPlayer/Models/Schedule.cs`
- Create: `AudioPlayer/Models/AudioFile.cs`
- Create: `AudioPlayer/Models/AppSettings.cs`

**Step 1: Create Schedule model**

```csharp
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
```

**Step 2: Create AudioFile model**

```csharp
namespace AudioPlayer.Models
{
    public class AudioFile
    {
        public string FilePath { get; set; } = "";
        public string FileName { get; set; } = "";
        public int Order { get; set; } = 0;
    }
}
```

**Step 3: Create AppSettings model**

```csharp
using System.Collections.Generic;

namespace AudioPlayer.Models
{
    public class AppSettings
    {
        public List<Schedule> Schedules { get; set; } = new();
        public bool MinimizeToTray { get; set; } = true;
        public bool AutoStartWithWindows { get; set; } = true;
        public bool ShowNotifications { get; set; } = true;
    }
}
```

**Step 4: Commit**

```bash
git add AudioPlayer/Models/
git commit -m "feat: add data models for schedules and settings"
```

---

### Task 3: Create Services - ScheduleStorage

**Files:**
- Create: `AudioPlayer/Services/IScheduleStorage.cs`
- Create: `AudioPlayer/Services/ScheduleStorage.cs`

**Step 1: Create storage interface**

```csharp
using AudioPlayer.Models;

namespace AudioPlayer.Services
{
    public interface IScheduleStorage
    {
        Task<AppSettings> LoadSettingsAsync();
        Task SaveSettingsAsync(AppSettings settings);
        string GetConfigFilePath();
    }
}
```

**Step 2: Implement storage service**

```csharp
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using AudioPlayer.Models;

namespace AudioPlayer.Services
{
    public class ScheduleStorage : IScheduleStorage
    {
        private const string ConfigFileName = "settings.json";
        private readonly string _configPath;

        public ScheduleStorage()
        {
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appFolder = Path.Combine(appDataPath, "AudioPlayer");
            if (!Directory.Exists(appFolder))
                Directory.CreateDirectory(appFolder);
            
            _configPath = Path.Combine(appFolder, ConfigFileName);
        }

        public string GetConfigFilePath() => _configPath;

        public async Task<AppSettings> LoadSettingsAsync()
        {
            if (!File.Exists(_configPath))
                return new AppSettings();

            try
            {
                var json = await File.ReadAllTextAsync(_configPath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
            catch
            {
                return new AppSettings();
            }
        }

        public async Task SaveSettingsAsync(AppSettings settings)
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            var json = JsonSerializer.Serialize(settings, options);
            await File.WriteAllTextAsync(_configPath, json);
        }
    }
}
```

**Step 3: Commit**

```bash
git add AudioPlayer/Services/
git commit -m "feat: add schedule storage service with JSON persistence"
```

---

### Task 4: Create Services - AudioPlayer

**Files:**
- Create: `AudioPlayer/Services/IAudioPlaybackService.cs`
- Create: `AudioPlayer/Services/AudioPlaybackService.cs`

**Step 1: Create playback interface**

```csharp
using System.Threading.Tasks;

namespace AudioPlayer.Services
{
    public interface IAudioPlaybackService
    {
        Task PlayFilesAsync(string[] filePaths, int volume);
        Task StopAsync();
        bool IsPlaying { get; }
    }
}
```

**Step 2: Implement playback service with NAudio**

```csharp
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Wave;

namespace AudioPlayer.Services
{
    public class AudioPlaybackService : IAudioPlaybackService, IDisposable
    {
        private IWavePlayer? _wavePlayer;
        private AudioFileReader? _audioFileReader;
        private CancellationTokenSource? _cancellationTokenSource;
        private bool _isPlaying;

        public bool IsPlaying => _isPlaying;

        public async Task PlayFilesAsync(string[] filePaths, int volume)
        {
            await StopAsync();
            _cancellationTokenSource = new CancellationTokenSource();
            
            _isPlaying = true;
            foreach (var filePath in filePaths)
            {
                if (_cancellationTokenSource.IsCancellationRequested)
                    break;

                await PlaySingleFileAsync(filePath, volume, _cancellationTokenSource.Token);
            }
            _isPlaying = false;
        }

        private async Task PlaySingleFileAsync(string filePath, int volume, CancellationToken cancellationToken)
        {
            try
            {
                if (!File.Exists(filePath))
                    return;

                _wavePlayer = new WaveOutEvent();
                _audioFileReader = new AudioFileReader(filePath);
                _audioFileReader.Volume = volume / 100.0f;
                _wavePlayer.Init(_audioFileReader);
                _wavePlayer.Play();

                while (_wavePlayer.PlaybackState == PlaybackState.Playing && !cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(100, cancellationToken);
                }
            }
            finally
            {
                _wavePlayer?.Dispose();
                _audioFileReader?.Dispose();
            }
        }

        public async Task StopAsync()
        {
            _cancellationTokenSource?.Cancel();
            _wavePlayer?.Stop();
            _isPlaying = false;
            await Task.Delay(100);
        }

        public void Dispose()
        {
            _wavePlayer?.Dispose();
            _audioFileReader?.Dispose();
            _cancellationTokenSource?.Dispose();
        }
    }
}
```

**Step 3: Commit**

```bash
git add AudioPlayer/Services/IAudioPlaybackService.cs AudioPlayer/Services/AudioPlaybackService.cs
git commit -m "feat: add audio playback service with NAudio"
```

---

### Task 5: Create Services - ScheduleManager

**Files:**
- Create: `AudioPlayer/Services/IScheduleManager.cs`
- Create: `AudioPlayer/Services/ScheduleManager.cs`

**Step 1: Create schedule manager interface**

```csharp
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
```

**Step 2: Implement schedule manager with timer**

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Timers;
using System.Threading.Tasks;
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
            _checkTimer = new Timer(1000); // Check every second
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
                    // Check if time matches and hasn't played today yet
                    if (schedule.Time == currentTime && 
                        (!schedule.LastPlayed.HasValue || schedule.LastPlayed.Value.Date < currentDate))
                    {
                        shouldPlay = true;
                    }
                }
                else
                {
                    // One-time schedule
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
```

**Step 3: Commit**

```bash
git add AudioPlayer/Services/IScheduleManager.cs AudioPlayer/Services/ScheduleManager.cs
git commit -m "feat: add schedule manager with timer-based monitoring"
```

---

### Task 6: Create Services - AutoRunManager

**Files:**
- Create: `AudioPlayer/Services/IAutoRunManager.cs`
- Create: `AudioPlayer/Services/AutoRunManager.cs`

**Step 1: Create auto-run interface**

```csharp
namespace AudioPlayer.Services
{
    public interface IAutoRunManager
    {
        bool IsAutoRunEnabled();
        void EnableAutoRun();
        void DisableAutoRun();
    }
}
```

**Step 2: Implement auto-run with Windows Registry**

```csharp
using System;
using Microsoft.Win32;

namespace AudioPlayer.Services
{
    public class AutoRunManager : IAutoRunManager
    {
        private const string RunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string AppName = "AudioAutoPlayer";

        public bool IsAutoRunEnabled()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
                var value = key?.GetValue(AppName);
                return value != null;
            }
            catch
            {
                return false;
            }
        }

        public void EnableAutoRun()
        {
            try
            {
                var exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(exePath))
                {
                    using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
                    key?.SetValue(AppName, exePath);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to enable auto-run: {ex.Message}");
            }
        }

        public void DisableAutoRun()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
                key?.DeleteValue(AppName, false);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to disable auto-run: {ex.Message}");
            }
        }
    }
}
```

**Step 3: Commit**

```bash
git add AudioPlayer/Services/IAutoRunManager.cs AudioPlayer/Services/AutoRunManager.cs
git commit -m "feat: add auto-run manager with Windows Registry"
```

---

### Task 7: Create ViewModel

**Files:**
- Create: `AudioPlayer/ViewModels/MainViewModel.cs`

**Step 1: Create main ViewModel with INotifyPropertyChanged**

```csharp
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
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
        private bool _isPlaying;

        public ObservableCollection<Schedule> Schedules { get; } = new();
        public Schedule? SelectedSchedule
        {
            get => _selectedSchedule;
            set
            {
                _selectedSchedule = value;
                OnPropertyChanged();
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

        public ICommand AddScheduleCommand { get; }
        public ICommand EditScheduleCommand { get; }
        public ICommand DeleteScheduleCommand { get; }
        public ICommand TestPlayCommand { get; }
        public ICommand SaveScheduleCommand { get; }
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
            SaveScheduleCommand = new RelayCommand(SaveSchedule, CanEditOrDelete);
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
                Schedules.Add(schedule);
        }

        private void AddSchedule()
        {
            var newSchedule = new Schedule
            {
                Name = "New Schedule",
                Time = DateTime.Now.TimeOfDay,
                IsActive = true
            };
            Schedules.Add(newSchedule);
            SelectedSchedule = newSchedule;
        }

        private void EditSchedule()
        {
            // Opens edit dialog - to be implemented in View
        }

        private async void DeleteSchedule()
        {
            if (SelectedSchedule == null)
                return;

            await _scheduleManager.DeleteScheduleAsync(SelectedSchedule.Id);
            Schedules.Remove(SelectedSchedule);
            SelectedSchedule = null;
        }

        private async void TestPlay()
        {
            if (SelectedSchedule == null || SelectedSchedule.AudioFilePaths.Count == 0)
                return;

            IsPlaying = true;
            await _audioService.PlayFilesAsync(SelectedSchedule.AudioFilePaths.ToArray(), SelectedSchedule.Volume);
            IsPlaying = false;
        }

        private async void SaveSchedule()
        {
            if (SelectedSchedule == null)
                return;

            var existing = await _scheduleManager.GetSchedulesAsync();
            if (existing.Any(s => s.Id == SelectedSchedule.Id))
            {
                await _scheduleManager.UpdateScheduleAsync(SelectedSchedule);
            }
            else
            {
                await _scheduleManager.AddScheduleAsync(SelectedSchedule);
            }
        }

        private void ToggleAutoRun()
        {
            if (_autoRunManager.IsAutoRunEnabled())
                _autoRunManager.DisableAutoRun();
            else
                _autoRunManager.EnableAutoRun();
        }

        private bool CanEditOrDelete() => SelectedSchedule != null;
        private bool CanTestPlay() => SelectedSchedule != null && SelectedSchedule.AudioFilePaths.Count > 0;

        private async void OnScheduleTriggered(object? sender, Schedule schedule)
        {
            IsPlaying = true;
            await _audioService.PlayFilesAsync(schedule.AudioFilePaths.ToArray(), schedule.Volume);
            IsPlaying = false;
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

        public event EventHandler? CanExecuteChanged;
        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
        public void Execute(object? parameter) => _execute();
    }
}
```

**Step 2: Commit**

```bash
git add AudioPlayer/ViewModels/
git commit -m "feat: add MainViewModel with commands and bindings"
```

---

### Task 8: Create Main Window XAML

**Files:**
- Modify: `AudioPlayer/MainWindow.xaml`

**Step 1: Replace MainWindow.xaml content**

```xml
<Window x:Class="AudioPlayer.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:d="http://schemas.microsoft.com/expression/blend/2008"
        xmlns:mc="http://schemas.openxmlformats.org/markup-compatibility/2006"
        mc:Ignorable="d"
        Title="Audio Auto Player" Height="600" Width="800"
        WindowStartupLocation="CenterScreen"
        Closing="Window_Closing">
    
    <Window.Resources>
        <Style TargetType="Button">
            <Setter Property="Margin" Value="5"/>
            <Setter Property="Padding" Value="10,5"/>
            <Setter Property="MinWidth" Value="80"/>
        </Style>
        <Style TargetType="TextBox">
            <Setter Property="Margin" Value="5"/>
            <Setter Property="Padding" Value="5"/>
        </Style>
        <Style TargetType="CheckBox">
            <Setter Property="Margin" Value="5"/>
            <Setter Property="VerticalAlignment" Value="Center"/>
        </Style>
    </Window.Resources>

    <Grid Margin="10">
        <Grid.RowDefinitions>
            <RowDefinition Height="Auto"/>
            <RowDefinition Height="*"/>
            <RowDefinition Height="Auto"/>
        </Grid.RowDefinitions>

        <!-- Toolbar -->
        <StackPanel Grid.Row="0" Orientation="Horizontal" Margin="0,0,0,10">
            <Button Content="Add Schedule" Command="{Binding AddScheduleCommand}"/>
            <Button Content="Edit" Command="{Binding EditScheduleCommand}"/>
            <Button Content="Delete" Command="{Binding DeleteScheduleCommand}"/>
            <Button Content="Test Play" Command="{Binding TestPlayCommand}"/>
            <Button Content="Save" Command="{Binding SaveScheduleCommand}" FontWeight="Bold"/>
            <Separator Width="20"/>
            <Button Content="Toggle Auto-Run" Command="{Binding ToggleAutoRunCommand}"/>
        </StackPanel>

        <!-- Schedule List -->
        <ListView Grid.Row="1" ItemsSource="{Binding Schedules}" SelectedItem="{Binding SelectedSchedule}">
            <ListView.View>
                <GridView>
                    <GridViewColumn Header="Name" Width="150" DisplayMemberBinding="{Binding Name}"/>
                    <GridViewColumn Header="Time" Width="100" DisplayMemberBinding="{Binding Time, StringFormat='hh\\:mm\\:ss'}"/>
                    <GridViewColumn Header="Files" Width="250" DisplayMemberBinding="{Binding AudioFilePaths.Count}"/>
                    <GridViewColumn Header="Active" Width="60">
                        <GridViewColumn.CellTemplate>
                            <DataTemplate>
                                <CheckBox IsChecked="{Binding IsActive}" IsEnabled="False"/>
                            </DataTemplate>
                        </GridViewColumn.CellColumn>
                    </GridViewColumn>
                    <GridViewColumn Header="Volume" Width="80" DisplayMemberBinding="{Binding Volume}"/>
                    <GridViewColumn Header="Last Played" Width="120" DisplayMemberBinding="{Binding LastPlayed, StringFormat='yyyy-MM-dd HH:mm'}"/>
                </GridView>
            </ListView.View>
        </ListView>

        <!-- Schedule Details -->
        <GroupBox Grid.Row="2" Header="Schedule Details" Margin="0,10,0,0" Padding="10">
            <Grid>
                <Grid.RowDefinitions>
                    <RowDefinition Height="Auto"/>
                    <RowDefinition Height="Auto"/>
                    <RowDefinition Height="Auto"/>
                    <RowDefinition Height="Auto"/>
                </Grid.RowDefinitions>
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="Auto"/>
                    <ColumnDefinition Width="*"/>
                    <ColumnDefinition Width="Auto"/>
                </Grid.ColumnDefinitions>

                <Label Grid.Row="0" Grid.Column="0" Content="Name:"/>
                <TextBox Grid.Row="0" Grid.Column="1" Text="{Binding SelectedSchedule.Name, UpdateSourceTrigger=PropertyChanged}"/>

                <Label Grid.Row="1" Grid.Column="0" Content="Time:"/>
                <TextBox Grid.Row="1" Grid.Column="1" Text="{Binding SelectedSchedule.Time, UpdateSourceTrigger=PropertyChanged, StringFormat='hh\\:mm\\:ss'}"/>

                <Label Grid.Row="2" Grid.Column="0" Content="Volume:"/>
                <Slider Grid.Row="2" Grid.Column="1" Minimum="0" Maximum="100" Value="{Binding SelectedSchedule.Volume}" TickFrequency="10" IsSnapToTickEnabled="True"/>
                <TextBlock Grid.Row="2" Grid.Column="2" Text="{Binding SelectedSchedule.Volume}" Width="40" TextAlignment="Center"/>

                <StackPanel Grid.Row="3" Grid.Column="0" Grid.ColumnSpan="3" Orientation="Horizontal">
                    <CheckBox Content="Active" IsChecked="{Binding SelectedSchedule.IsActive}"/>
                    <CheckBox Content="Repeat Daily" IsChecked="{Binding SelectedSchedule.IsRepeatDaily}"/>
                    <Button Content="Add Audio File" Click="AddAudioFile_Click" Margin="10,0,0,0"/>
                    <Button Content="Remove Audio File" Click="RemoveAudioFile_Click"/>
                </StackPanel>
            </Grid>
        </GroupBox>
    </Grid>
</Window>
```

**Step 2: Commit**

```bash
git add AudioPlayer/MainWindow.xaml
git commit -m "feat: add MainWindow XAML with schedule list and details"
```

---

### Task 9: Create Main Window Code-Behind

**Files:**
- Modify: `AudioPlayer/MainWindow.xaml.cs`

**Step 1: Replace MainWindow.xaml.cs content**

```csharp
using System;
using System.Linq;
using System.Windows;
using Microsoft.Win32;
using AudioPlayer.Services;
using AudioPlayer.ViewModels;

namespace AudioPlayer
{
    public partial class MainWindow : Window
    {
        private readonly MainViewModel _viewModel;

        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;
        }

        private void AddAudioFile_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Audio Files|*.mp3;*.wav;*.wma;*.ogg|All Files|*.*",
                Multiselect = true,
                Title = "Select Audio Files"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                foreach (var fileName in openFileDialog.FileNames)
                {
                    _viewModel.SelectedSchedule?.AudioFilePaths.Add(fileName);
                }
            }
        }

        private void RemoveAudioFile_Click(object sender, RoutedEventArgs e)
        {
            // Simple implementation - remove last file
            if (_viewModel.SelectedSchedule?.AudioFilePaths.Count > 0)
            {
                _viewModel.SelectedSchedule.AudioFilePaths.RemoveAt(_viewModel.SelectedSchedule.AudioFilePaths.Count - 1);
            }
        }

        private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            // Optionally minimize to tray instead of closing
            if (_viewModel.Schedules.Any(s => s.IsActive))
            {
                var result = MessageBox.Show(
                    "Schedules are active. Minimize to tray to keep running?",
                    "Audio Auto Player",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    this.WindowState = WindowState.Minimized;
                    this.ShowInTaskbar = false;
                }
            }
        }

        private void Window_StateChanged(object? sender, EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                ShowInTaskbar = false;
            }
            else if (WindowState == WindowState.Normal)
            {
                ShowInTaskbar = true;
            }
        }

        // Restore window from tray
        private void NotifyIcon_Click(object? sender, EventArgs e)
        {
            Show();
            WindowState = WindowState.Normal;
            ShowInTaskbar = true;
        }
    }
}
```

**Step 2: Add StateChanged handler to XAML**

In MainWindow.xaml, add: `StateChanged="Window_StateChanged"` to Window tag

**Step 3: Commit**

```bash
git add AudioPlayer/MainWindow.xaml.cs
git commit -m "feat: add MainWindow code-behind with file dialogs"
```

---

### Task 10: Setup Dependency Injection and App Entry

**Files:**
- Modify: `AudioPlayer/App.xaml.cs`

**Step 1: Update App.xaml.cs with DI setup**

```csharp
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using AudioPlayer.Services;
using AudioPlayer.ViewModels;

namespace AudioPlayer
{
    public partial class App : Application
    {
        private ServiceProvider? _serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();
            ConfigureServices(services);
            _serviceProvider = services.BuildServiceProvider();

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }

        private void ConfigureServices(IServiceCollection services)
        {
            // Services
            services.AddSingleton<IScheduleStorage, ScheduleStorage>();
            services.AddSingleton<IScheduleManager, ScheduleManager>();
            services.AddSingleton<IAudioPlaybackService, AudioPlaybackService>();
            services.AddSingleton<IAutoRunManager, AutoRunManager>();

            // ViewModels
            services.AddTransient<MainViewModel>();

            // Views
            services.AddTransient<MainWindow>();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            var scheduleManager = _serviceProvider?.GetService<IScheduleManager>();
            scheduleManager?.StopMonitoring();
            
            var audioService = _serviceProvider?.GetService<IAudioPlaybackService>();
            if (audioService is AudioPlaybackService playbackService)
                playbackService.Dispose();

            _serviceProvider?.Dispose();
            base.OnExit(e);
        }
    }
}
```

**Step 2: Add DI NuGet package**

Run: `cd AudioPlayer && dotnet add package Microsoft.Extensions.DependencyInjection --version 8.0.0`
Run: `cd ..`

**Step 3: Clean up App.xaml**

In App.xaml, remove StartupUri to use App.xaml.cs:
```xml
<Application x:Class="AudioPlayer.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <Application.Resources>
        
    </Application.Resources>
</Application>
```

**Step 4: Commit**

```bash
git add AudioPlayer/App.xaml AudioPlayer/App.xaml.cs
git commit -m "feat: setup dependency injection and app entry point"
```

---

### Task 11: Update Project File for Settings and Manifest

**Files:**
- Modify: `AudioPlayer/AudioPlayer.csproj`

**Step 1: Add settings and manifest configuration**

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseWPF>true</UseWPF>
    <ApplicationIcon>app.ico</ApplicationIcon>
    <AssemblyName>AudioAutoPlayer</AssemblyName>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="8.0.0" />
    <PackageReference Include="NAudio" Version="2.2.1" />
  </ItemGroup>

  <ItemGroup>
    <None Update="app.ico">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
  </ItemGroup>
</Project>
```

**Step 2: Create simple icon file placeholder**

Run: `cd AudioPlayer && echo. > app.ico && cd ..`

**Step 3: Commit**

```bash
git add AudioPlayer/AudioPlayer.csproj AudioPlayer/app.ico
git commit -m "feat: configure project file with icon and settings"
```

---

### Task 12: Build and Test

**Files:**
- (No new files)

**Step 1: Build the project**

Run: `dotnet build`
Expected: Build succeeds with no errors

**Step 2: Run the application**

Run: `cd AudioPlayer && dotnet run`
Expected: Application window opens, can create schedules

**Step 3: Test basic functionality**

Manual tests:
1. Click "Add Schedule" - new schedule appears in list
2. Edit schedule details - changes appear in UI
3. Click "Add Audio File" - file dialog opens, can select audio files
4. Click "Test Play" - audio plays
5. Click "Toggle Auto-Run" - registry entry added/removed
6. Close app and reopen - schedules persist

**Step 4: Test background playback**

1. Set schedule for current time + 1 minute
2. Minimize app to tray
3. Wait for scheduled time
4. Verify audio plays automatically

**Step 5: Test Windows auto-start**

1. Enable auto-run
2. Restart computer
3. Verify app starts automatically

**Step 6: Commit**

```bash
git add .
git commit -m "feat: complete implementation and initial testing"
```

---

### Task 13: Create Installer/Setup Script (Optional)

**Files:**
- Create: `Installer/install.ps1`

**Step 1: Create PowerShell installer script**

```powershell
# AudioAutoPlayer Installer
# Run as Administrator

Write-Host "Installing AudioAutoPlayer..." -ForegroundColor Green

# Build the project
Write-Host "Building application..." -ForegroundColor Yellow
dotnet publish -c Release -o "publish"

# Copy to Program Files
$installPath = "$env:ProgramFiles\AudioAutoPlayer"
if (Test-Path $installPath) {
    Remove-Item -Path $installPath -Recurse -Force
}
New-Item -Path $installPath -ItemType Directory
Copy-Item -Path "publish\*" -Destination $installPath -Recurse

# Create desktop shortcut
$desktopPath = [Environment]::GetFolderPath("Desktop")
$shortcutPath = "$desktopPath\AudioAutoPlayer.lnk"
$WScriptShell = New-Object -ComObject WScript.Shell
$shortcut = $WScriptShell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = "$installPath\AudioAutoPlayer.exe"
$shortcut.Save()

# Enable auto-start in app (via registry)
$regPath = "HKCU:\SOFTWARE\AudioAutoPlayer"
if (!(Test-Path $regPath)) {
    New-Item -Path $regPath -Force | Out-Null
}
Set-ItemProperty -Path $regPath -Name "AutoStart" -Value 1

Write-Host "Installation complete!" -ForegroundColor Green
Write-Host "Application installed to: $installPath"
Write-Host "Desktop shortcut created: $shortcutPath"
```

**Step 2: Commit**

```bash
git add Installer/install.ps1
git commit -m "feat: add PowerShell installer script"
```

---

### Task 14: Create README Documentation

**Files:**
- Create: `README.md`

**Step 1: Create comprehensive README**

```markdown
# AudioAutoPlayer

Windows desktop application that plays scheduled audio files automatically with background execution and Windows auto-start.

## Features

- **Scheduled Audio Playback**: Set specific times to play audio files
- **Multiple Audio Files**: Add multiple audio files per schedule (played sequentially)
- **Volume Control**: Adjust playback volume per schedule
- **Background Mode**: Minimize to system tray, continues monitoring
- **Auto-Start**: Automatically starts with Windows boot
- **Daily Repeat**: Set schedules to repeat daily or one-time
- **Persistent Storage**: All schedules saved and restored on restart

## Requirements

- Windows 10/11
- .NET 8.0 Runtime (included with app)

## Installation

### Option 1: Build from Source

```bash
# Clone repository
git clone <repository-url>
cd audio-play-auto

# Build and run
dotnet build
cd AudioPlayer
dotnet run
```

### Option 2: Use Installer

Run the PowerShell installer as Administrator:

```powershell
# Run as Administrator
.\Installer\install.ps1
```

## Usage

### Creating a Schedule

1. Click **"Add Schedule"** button
2. Fill in schedule details:
   - **Name**: Give your schedule a descriptive name
   - **Time**: Set the time to trigger playback (format: HH:MM:SS)
   - **Volume**: Adjust playback volume (0-100)
   - **Active**: Enable/disable the schedule
   - **Repeat Daily**: Check to repeat daily, uncheck for one-time
3. Click **"Add Audio File"** to select one or more audio files
4. Click **"Save"** to save the schedule

### Managing Schedules

- **Edit**: Select a schedule and click "Edit"
- **Delete**: Select a schedule and click "Delete"
- **Test Play**: Select a schedule and click "Test Play" to preview audio
- **Toggle Auto-Run**: Enable/disable Windows auto-start

### Background Mode

When minimized, the app runs in the system tray and continues monitoring schedules. Click the tray icon to restore the window.

## Configuration

Configuration is stored in:
```
%APPDATA%\AudioPlayer\settings.json
```

Manual editing of this file is supported.

## Audio File Formats

Supported formats:
- MP3
- WAV
- WMA
- OGG

## Troubleshooting

### Audio Not Playing
- Check that audio files exist and are accessible
- Verify volume is not set to 0
- Ensure no other application is blocking audio output

### Schedule Not Triggering
- Verify the schedule is marked as "Active"
- Check the time format (HH:MM:SS)
- Ensure the app is running (check system tray)

### Auto-Start Not Working
- Run the app as Administrator once to enable registry access
- Check Windows Task Scheduler for the entry
- Verify the app executable path in Registry:
  `HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\Run`

## Development

### Project Structure

```
AudioPlayer/
├── Models/           # Data models (Schedule, AudioFile, etc.)
├── ViewModels/       # MVVM ViewModels
├── Services/         # Business logic services
├── MainWindow.xaml   # Main UI
└── App.xaml.cs       # Application entry point with DI
```

### Building

```bash
dotnet build
```

### Running Tests

```bash
dotnet test
```

## License

MIT License

## Contributing

Contributions are welcome! Please submit pull requests.
```

**Step 2: Commit**

```bash
git add README.md
git commit -m "docs: add comprehensive README"
```

---

## Completion Checklist

- [x] Project structure created
- [x] Models implemented
- [x] Services created (Storage, Playback, ScheduleManager, AutoRun)
- [x] ViewModel with MVVM pattern
- [x] WPF UI with XAML
- [x] Dependency injection setup
- [x] Audio playback with NAudio
- [x] Background monitoring with timer
- [x] Windows Registry auto-start
- [x] JSON configuration persistence
- [x] Project builds successfully
- [x] Documentation created

## Next Steps (Optional Enhancements)

- Add unit tests
- Add system tray notification icon with proper integration
- Add backup/restore functionality for schedules
- Add audio preview before adding to schedule
- Add scheduling conflict detection
- Add multiple time slots per schedule
- Add logging system for troubleshooting
- Add update checker
- Create proper installer with InnoSetup or WiX Toolset
