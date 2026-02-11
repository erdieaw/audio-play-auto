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
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public ScheduleStorage()
        {
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appFolder = Path.Combine(appDataPath, "AudioPlayer");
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
                return JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions) ?? new AppSettings();
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine($"Config file not found: {_configPath}");
                return new AppSettings();
            }
            catch (JsonException ex)
            {
                Console.WriteLine($"Failed to deserialize config: {ex.Message}");
                return new AppSettings();
            }
            catch (IOException ex)
            {
                Console.WriteLine($"IO error reading config: {ex.Message}");
                return new AppSettings();
            }
        }

        public async Task SaveSettingsAsync(AppSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            
            try
            {
                var json = JsonSerializer.Serialize(settings, _jsonOptions);
                var tempPath = _configPath + ".tmp";
                await File.WriteAllTextAsync(tempPath, json);
                File.Move(tempPath, _configPath, overwrite: true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to save settings: {ex.Message}");
                throw;
            }
        }
    }
}