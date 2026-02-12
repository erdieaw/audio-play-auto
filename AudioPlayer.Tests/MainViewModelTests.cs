using AudioPlayer.Models;
using AudioPlayer.Services;
using AudioPlayer.ViewModels;

namespace AudioPlayer.Tests;

public class MainViewModelTests
{
    [Fact]
    public async Task AddAndSaveSchedule_StoresData()
    {
        var scheduleManager = new FakeScheduleManager();
        var audioService = new FakeAudioPlaybackService();
        var autoRun = new FakeAutoRunManager();
        var vm = new MainViewModel(scheduleManager, audioService, autoRun);

        vm.AddScheduleCommand.Execute(null);
        Assert.NotNull(vm.SelectedSchedule);
        Assert.True(vm.IsEditMode);

        vm.SelectedSchedule!.Name = "Morning Bell";
        vm.AddAudioFilesToSelectedSchedule(["bell.wav"]);
        vm.SaveScheduleCommand.Execute(null);

        await Task.Delay(100);
        var saved = await scheduleManager.GetSchedulesAsync();
        Assert.Single(saved);
        Assert.Equal("Morning Bell", saved[0].Name);
        Assert.False(vm.IsEditMode);
        Assert.Contains("disimpan", vm.NotificationMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EditCommand_EntersEditMode()
    {
        var vm = new MainViewModel(new FakeScheduleManager(), new FakeAudioPlaybackService(), new FakeAutoRunManager());

        vm.AddScheduleCommand.Execute(null);
        vm.SaveScheduleCommand.Execute(null);

        Assert.False(vm.IsEditMode);
        vm.EditScheduleCommand.Execute(null);
        Assert.True(vm.IsEditMode);
        Assert.Equal("Edit Jadwal", vm.FormTitle);
    }

    [Fact]
    public void AddAudioFiles_UpdatesAudioCountImmediately()
    {
        var vm = new MainViewModel(new FakeScheduleManager(), new FakeAudioPlaybackService(), new FakeAutoRunManager());
        vm.AddScheduleCommand.Execute(null);

        Assert.Equal(0, vm.SelectedSchedule!.AudioFileCount);
        vm.AddAudioFilesToSelectedSchedule(["a.wav", "b.wav"]);
        Assert.Equal(2, vm.SelectedSchedule!.AudioFileCount);
    }

    [Fact]
    public void MoveAudioFileUp_ChangesOrder()
    {
        var vm = new MainViewModel(new FakeScheduleManager(), new FakeAudioPlaybackService(), new FakeAutoRunManager());
        vm.AddScheduleCommand.Execute(null);
        vm.AddAudioFilesToSelectedSchedule(["first.wav", "second.wav", "third.wav"]);

        vm.SelectedAudioFilePath = "third.wav";
        vm.MoveAudioUpCommand.Execute(null);

        Assert.Equal(["first.wav", "third.wav", "second.wav"], vm.SelectedSchedule!.AudioFilePaths);
    }

    [Fact]
    public void MoveAudioFileDown_ChangesOrder()
    {
        var vm = new MainViewModel(new FakeScheduleManager(), new FakeAudioPlaybackService(), new FakeAutoRunManager());
        vm.AddScheduleCommand.Execute(null);
        vm.AddAudioFilesToSelectedSchedule(["first.wav", "second.wav", "third.wav"]);

        vm.SelectedAudioFilePath = "first.wav";
        vm.MoveAudioDownCommand.Execute(null);

        Assert.Equal(["second.wav", "first.wav", "third.wav"], vm.SelectedSchedule!.AudioFilePaths);
    }

    [Fact]
    public void RemoveSelectedAudioFile_RemovesOnlySelectedFile()
    {
        var vm = new MainViewModel(new FakeScheduleManager(), new FakeAudioPlaybackService(), new FakeAutoRunManager());
        vm.AddScheduleCommand.Execute(null);
        vm.AddAudioFilesToSelectedSchedule(["first.wav", "second.wav", "third.wav"]);

        vm.SelectedAudioFilePath = "second.wav";
        vm.RemoveSelectedAudioFileCommand.Execute(null);

        Assert.Equal(["first.wav", "third.wav"], vm.SelectedSchedule!.AudioFilePaths);
    }

    [Fact]
    public void ReplaceSelectedAudioFile_UpdatesItemInPlace()
    {
        var vm = new MainViewModel(new FakeScheduleManager(), new FakeAudioPlaybackService(), new FakeAutoRunManager());
        vm.AddScheduleCommand.Execute(null);
        vm.AddAudioFilesToSelectedSchedule(["first.wav", "second.wav", "third.wav"]);

        vm.SelectedAudioFilePath = "second.wav";
        vm.ReplaceSelectedAudioFile("updated.wav");

        Assert.Equal(["first.wav", "updated.wav", "third.wav"], vm.SelectedSchedule!.AudioFilePaths);
        Assert.Equal("updated.wav", vm.SelectedAudioFilePath);
    }

    [Fact]
    public async Task TestPlayCommand_CallsAudioService()
    {
        var scheduleManager = new FakeScheduleManager();
        var audioService = new FakeAudioPlaybackService();
        var autoRun = new FakeAutoRunManager();
        var vm = new MainViewModel(scheduleManager, audioService, autoRun);

        vm.AddScheduleCommand.Execute(null);
        vm.SelectedSchedule!.AudioFilePaths.Add("bell.wav");

        vm.TestPlayCommand.Execute(null);
        await Task.Delay(100);

        Assert.Equal(1, audioService.PlayCount);
    }

    [Fact]
    public void ToggleAutoRunCommand_TogglesState()
    {
        var autoRun = new FakeAutoRunManager();
        var vm = new MainViewModel(new FakeScheduleManager(), new FakeAudioPlaybackService(), autoRun);

        Assert.False(autoRun.IsAutoRunEnabled());
        vm.ToggleAutoRunCommand.Execute(null);
        Assert.True(autoRun.IsAutoRunEnabled());
        vm.ToggleAutoRunCommand.Execute(null);
        Assert.False(autoRun.IsAutoRunEnabled());
    }

    private sealed class FakeScheduleManager : IScheduleManager
    {
        private readonly List<Schedule> _schedules = [];

        public event EventHandler<Schedule>? ScheduleTriggered;

        public Task<List<Schedule>> GetSchedulesAsync() => Task.FromResult(_schedules.ToList());

        public Task AddScheduleAsync(Schedule schedule)
        {
            _schedules.Add(schedule);
            return Task.CompletedTask;
        }

        public Task UpdateScheduleAsync(Schedule schedule)
        {
            var index = _schedules.FindIndex(s => s.Id == schedule.Id);
            if (index >= 0)
            {
                _schedules[index] = schedule;
            }
            return Task.CompletedTask;
        }

        public Task DeleteScheduleAsync(string scheduleId)
        {
            _schedules.RemoveAll(s => s.Id == scheduleId);
            return Task.CompletedTask;
        }

        public void StartMonitoring() { }

        public void StopMonitoring() { }

        public void RaiseTriggered(Schedule schedule) => ScheduleTriggered?.Invoke(this, schedule);
    }

    private sealed class FakeAudioPlaybackService : IAudioPlaybackService
    {
        public int PlayCount { get; private set; }

        public bool IsPlaying => false;

        public Task PlayFilesAsync(string[] filePaths, int volume)
        {
            PlayCount++;
            return Task.CompletedTask;
        }

        public Task StopAsync() => Task.CompletedTask;
    }

    private sealed class FakeAutoRunManager : IAutoRunManager
    {
        private bool _enabled;

        public bool IsAutoRunEnabled() => _enabled;

        public void EnableAutoRun() => _enabled = true;

        public void DisableAutoRun() => _enabled = false;
    }
}
