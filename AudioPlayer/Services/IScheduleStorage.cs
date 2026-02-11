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