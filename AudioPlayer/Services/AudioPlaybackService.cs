using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Wave;

namespace AudioPlayer.Services
{
    public class AudioPlaybackService : IAudioPlaybackService, IDisposable
    {
        private readonly object _lock = new();
        private IWavePlayer? _wavePlayer;
        private AudioFileReader? _audioFileReader;
        private CancellationTokenSource? _cancellationTokenSource;
        private bool _isPlaying;

        public bool IsPlaying => _isPlaying;

        public async Task PlayFilesAsync(string[] filePaths, int volume)
        {
            ArgumentNullException.ThrowIfNull(filePaths);
            if (filePaths.Length == 0)
                return;

            bool wasPlaying;
            lock (_lock)
            {
                _cancellationTokenSource?.Cancel();
                wasPlaying = _isPlaying;
                _cancellationTokenSource?.Dispose();
                _cancellationTokenSource = new CancellationTokenSource();
                _isPlaying = true;
            }

            if (wasPlaying)
            {
                await Task.Delay(100);
            }
            foreach (var filePath in filePaths)
            {
                if (_cancellationTokenSource.IsCancellationRequested)
                    break;

                await PlaySingleFileAsync(filePath, volume, _cancellationTokenSource.Token);
            }

            lock (_lock)
            {
                _isPlaying = false;
            }
        }

        private async Task PlaySingleFileAsync(string filePath, int volume, CancellationToken cancellationToken)
        {
            try
            {
                if (!File.Exists(filePath))
                    return;

                _wavePlayer = new WaveOutEvent();
                _audioFileReader = new AudioFileReader(filePath);
                _audioFileReader.Volume = Math.Clamp(volume, 0, 100) / 100.0f;
                _wavePlayer.Init(_audioFileReader);
                _wavePlayer.Play();

                while (_wavePlayer.PlaybackState == PlaybackState.Playing && !cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(100, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                _wavePlayer?.Dispose();
                _audioFileReader?.Dispose();
            }
        }

        public async Task StopAsync()
        {
            lock (_lock)
            {
                _cancellationTokenSource?.Cancel();
                _wavePlayer?.Stop();
                _isPlaying = false;
            }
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
