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
