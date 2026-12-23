using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using VideoPlayer.Core;
using VideoPlayer.Ui.Services;
using VideoPlayer.Ui.ViewModels;
using VideoPlayer.Ui.Views;

namespace VideoPlayer.Ui;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BilingualPlayer");
        Log.Logger = new LoggerConfiguration()
            .WriteTo.File(Path.Combine(data, "logs", "player.log"), rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7)
            .CreateLogger();
        DispatcherUnhandledException += (_, args) =>
        {
            Log.Error(args.Exception, "Unhandled error");
            MessageBox.Show(args.Exception.Message, Loc.Instance["AppName"]);
            args.Handled = true;
        };

        _services = new ServiceCollection()
            .AddSingleton<ISettingsService>(new SettingsService(Path.Combine(data, "settings.json")))
            .AddSingleton<ITranscriptService, TranscriptService>()
            .AddSingleton<IPlaybackService, PlaybackService>()
            .AddSingleton<TranscriptViewModel>()
            .AddSingleton<PlayerViewModel>()
            .AddSingleton<MainWindow>()
            .BuildServiceProvider();

        var settings = _services.GetRequiredService<ISettingsService>().Current;
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        if (settings.Language is not ("en" or "ar")) settings.Language = Dialogs.ChooseLanguage();
        Loc.Instance.SetLanguage(settings.Language);

        var window = _services.GetRequiredService<MainWindow>();
        MainWindow = window;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        window.Show();
        if (e.Args.Length > 0 && File.Exists(e.Args[0]))
            window.OpenWhenReady(e.Args[0]);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        Log.CloseAndFlush();
        base.OnExit(e);
    }
}
