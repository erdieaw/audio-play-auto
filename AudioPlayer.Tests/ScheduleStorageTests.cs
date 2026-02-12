using AudioPlayer.Models;
using AudioPlayer.Services;

namespace AudioPlayer.Tests;

public class ScheduleStorageTests : IDisposable
{
    private readonly string? _originalAppData;
    private readonly string _testAppData;

    public ScheduleStorageTests()
    {
        _originalAppData = Environment.GetEnvironmentVariable("APPDATA");
        _testAppData = Path.Combine(Path.GetTempPath(), $"AudioPlayerTests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_testAppData);
        Environment.SetEnvironmentVariable("APPDATA", _testAppData);
    }

    [Fact]
    public async Task SaveAndLoad_RoundTripsSettings()
    {
        var storage = new ScheduleStorage();
        var settings = new AppSettings
        {
            Schedules =
            [
                new Schedule
                {
                    Name = "Bell",
                    Time = TimeSpan.FromHours(8),
                    AudioFilePaths = ["a.wav"],
                    IsActive = true
                }
            ]
        };

        await storage.SaveSettingsAsync(settings);
        var loaded = await storage.LoadSettingsAsync();

        Assert.Single(loaded.Schedules);
        Assert.Equal("Bell", loaded.Schedules[0].Name);
        Assert.Equal(TimeSpan.FromHours(8), loaded.Schedules[0].Time);
    }

    [Fact]
    public async Task LoadSettings_ReturnsDefault_WhenJsonCorrupted()
    {
        var storage = new ScheduleStorage();
        await File.WriteAllTextAsync(storage.GetConfigFilePath(), "{ invalid json }");

        var loaded = await storage.LoadSettingsAsync();

        Assert.NotNull(loaded);
        Assert.Empty(loaded.Schedules);
    }

    [Fact]
    public async Task SaveSettings_Throws_WhenSettingsNull()
    {
        var storage = new ScheduleStorage();

        await Assert.ThrowsAsync<ArgumentNullException>(() => storage.SaveSettingsAsync(null!));
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("APPDATA", _originalAppData);
        if (Directory.Exists(_testAppData))
        {
            Directory.Delete(_testAppData, true);
        }
    }
}
