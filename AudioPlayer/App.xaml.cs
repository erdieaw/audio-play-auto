using System.Windows;
using AudioPlayer.Services;
using AudioPlayer.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace AudioPlayer;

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

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IScheduleStorage, ScheduleStorage>();
        services.AddSingleton<IScheduleManager, ScheduleManager>();
        services.AddSingleton<IAudioPlaybackService, AudioPlaybackService>();
        services.AddSingleton<IAutoRunManager, AutoRunManager>();

        services.AddTransient<MainViewModel>();
        services.AddTransient<MainWindow>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_serviceProvider != null)
        {
            var scheduleManager = _serviceProvider.GetService<IScheduleManager>();
            scheduleManager?.StopMonitoring();

            var audioService = _serviceProvider.GetService<IAudioPlaybackService>();
            if (audioService is AudioPlaybackService playbackService)
            {
                playbackService.Dispose();
            }

            _serviceProvider.Dispose();
        }

        base.OnExit(e);
    }
}

