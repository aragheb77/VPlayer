using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVLCSharp.Shared;
using Microsoft.Win32;
using Serilog;
using VideoPlayer.Core;
using VideoPlayer.Ui.Services;

namespace VideoPlayer.Ui.ViewModels;

public partial class PlayerViewModel : ObservableObject
{
    private static readonly string[] VideoTypes = [".mp4", ".mkv", ".avi", ".mov", ".wmv", ".webm", ".flv", ".mpg", ".mpeg", ".m4v", ".ts", ".mp3", ".wav", ".m4a"];
    private static readonly string[] TextTypes = [".srt", ".vtt", ".txt"];
    private readonly IPlaybackService _playback;
    private readonly ISettingsService _store;
    private double _position;
    private string? _path;

    public TranscriptViewModel Transcript { get; }
    public AppSettings Settings => _store.Current;
    public IPlaybackService Playback => _playback;
    public double[] Speeds { get; } = [0.5, 0.75, 1, 1.25, 1.5, 2];
    public int[] Sizes { get; } = [50, 75, 100];

    [ObservableProperty] private string title = "";
    [ObservableProperty] private double duration = 1;
    [ObservableProperty] private bool isPlaying;
    [ObservableProperty] private bool isMuted;
    [ObservableProperty] private double speed = 1;
    [ObservableProperty] private int videoSize = 100;

    public string PlayLabel => Loc.Instance[IsPlaying ? "Pause" : "Play"];
    public string Clock => Format(_position);
    public string Total => Format(Duration);

    public double Position
    {
        get => _position;
        set { SetPosition(value); _playback.Seek(TimeSpan.FromSeconds(value)); }
    }

    public PlayerViewModel(IPlaybackService playback, ISettingsService store, TranscriptViewModel transcript)
    {
        _playback = playback;
        _store = store;
        Transcript = transcript;
        var p = playback.Player;
        p.TimeChanged += (_, e) => Ui(() => SetPosition(e.Time / 1000.0));
        p.LengthChanged += (_, e) => Ui(() => { Duration = Math.Max(1, e.Length / 1000.0); OnPropertyChanged(nameof(Total)); });
        p.Playing += (_, _) => Ui(() => { IsPlaying = true; ApplyAudio(); p.SetRate((float)Speed); });
        p.Paused += (_, _) => Ui(() => IsPlaying = false);
        p.Stopped += (_, _) => Ui(() => IsPlaying = false);
        p.EndReached += (_, _) => Ui(() => { IsPlaying = false; if (_path != null) Settings.ResumePoints.Remove(_path); });
        p.EncounteredError += (_, _) => Ui(() => Fail("CannotPlay", _path));
        Settings.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(AppSettings.Volume)) ApplyAudio(); };
        Loc.Instance.PropertyChanged += (_, _) => OnPropertyChanged(nameof(PlayLabel));
    }

    public void Open(string path)
    {
        if (TextTypes.Contains(Path.GetExtension(path).ToLowerInvariant())) { LoadTranscript(path); return; }
        if (!File.Exists(path)) { Fail("NotFound", path); return; }
        SaveResume();
        _path = Path.GetFullPath(path);
        Title = Path.GetFileName(path);
        Settings.AddRecent(_path);
        SetPosition(0);
        try { Transcript.AutoLoad(_path); }
        catch (Exception e) { Log.Warning(e, "Transcript auto-load failed"); }
        var start = Settings.Resume && Settings.ResumePoints.TryGetValue(_path, out var ms) ? ms : 0;
        _playback.Open(_path, TimeSpan.FromMilliseconds(start));
    }

    [RelayCommand]
    private void OpenVideo()
    {
        var dialog = new OpenFileDialog { Filter = Filter(VideoTypes) };
        if (dialog.ShowDialog() == true) Open(dialog.FileName);
    }

    [RelayCommand]
    private void OpenTranscript()
    {
        var dialog = new OpenFileDialog { Filter = Filter(TextTypes) };
        if (dialog.ShowDialog() == true) LoadTranscript(dialog.FileName);
    }

    private void LoadTranscript(string path)
    {
        try { Transcript.Load(path); Settings.ShowTranscript = true; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Warning(e, "Transcript"); Fail("NotFound", path); }
    }

    [RelayCommand] private void PlayPause() { if (_path == null) OpenVideo(); else _playback.TogglePause(); }
    [RelayCommand] private void Stop() { SaveResume(); _playback.Stop(); SetPosition(0); }
    [RelayCommand] public void Skip(double seconds) => Position = Math.Clamp(_position + seconds, 0, Duration);
    [RelayCommand] private void Next() => Step(1);
    [RelayCommand] private void Previous() => Step(-1);
    [RelayCommand] private void Mute() { IsMuted = !IsMuted; ApplyAudio(); }
    public void ChangeVolume(int delta) => Settings.Volume += delta;

    public void ChangeSpeed(int direction)
    {
        var index = Array.IndexOf(Speeds, Speed);
        Speed = direction == 0 ? 1 : Speeds[Math.Clamp(index + direction, 0, Speeds.Length - 1)];
    }

    partial void OnSpeedChanged(double value) => _playback.Player.SetRate((float)value);
    partial void OnIsPlayingChanged(bool value) => OnPropertyChanged(nameof(PlayLabel));

    public void SaveResume()
    {
        if (_path != null && _position > 5 && _position < Duration - 5)
            Settings.ResumePoints[_path] = (long)(_position * 1000);
        _store.Save();
    }

    private void Step(int direction)
    {
        if (_path == null) return;
        var files = Directory.GetFiles(Path.GetDirectoryName(_path)!)
            .Where(f => VideoTypes.Contains(Path.GetExtension(f).ToLowerInvariant()))
            .OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase).ToList();
        var index = files.IndexOf(_path) + direction;
        if (index >= 0 && index < files.Count) Open(files[index]);
    }

    private void SetPosition(double seconds)
    {
        _position = seconds;
        OnPropertyChanged(nameof(Position));
        OnPropertyChanged(nameof(Clock));
        Transcript.Update(TimeSpan.FromSeconds(seconds));
    }

    private void ApplyAudio()
    {
        _playback.Player.Volume = Settings.Volume;
        _playback.Player.Mute = IsMuted;
    }

    private static void Ui(Action action) => Application.Current?.Dispatcher.BeginInvoke(action);
    private static void Fail(string key, string? detail) => MessageBox.Show($"{Loc.Instance[key]}\n{detail}", Loc.Instance["AppName"]);
    private static string Filter(string[] types) => $"{string.Join(", ", types)}|{string.Join(';', types.Select(t => "*" + t))}|*.*|*.*";
    private static string Format(double s) => TimeSpan.FromSeconds(s).ToString(s >= 3600 ? @"h\:mm\:ss" : @"mm\:ss");
}
