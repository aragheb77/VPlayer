using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace VideoPlayer.Core;

public enum TranscriptPosition { Above, Over, Below }

public sealed class AppSettings : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    private string _language = "";
    private bool _autoLoad = true, _resume = true, _show = true;
    private TranscriptPosition _position = TranscriptPosition.Over;
    private double _x = 0.5, _y = 0.82, _width = 65, _height = 200, _fontSize = 22, _opacity = 65;
    private string _fontFamily = "Segoe UI", _fontColor = "#FFFFFF", _boxColor = "#000000";
    private int _seekStep = 5, _volume = 70;

    public string Language { get => _language; set => Set(ref _language, value); }
    public bool AutoLoad { get => _autoLoad; set => Set(ref _autoLoad, value); }
    public bool Resume { get => _resume; set => Set(ref _resume, value); }
    public bool ShowTranscript { get => _show; set => Set(ref _show, value); }
    public TranscriptPosition Position { get => _position; set => Set(ref _position, value); }
    public double BoxX { get => _x; set => Set(ref _x, Math.Clamp(value, 0, 1)); }
    public double BoxY { get => _y; set => Set(ref _y, Math.Clamp(value, 0, 1)); }
    public double BoxWidth { get => _width; set => Set(ref _width, Math.Clamp(value, 30, 95)); }
    public double BoxHeight { get => _height; set => Set(ref _height, Math.Clamp(value, 60, 500)); }
    public double FontSize { get => _fontSize; set => Set(ref _fontSize, Math.Clamp(value, 12, 48)); }
    public double Opacity { get => _opacity; set => Set(ref _opacity, Math.Clamp(value, 0, 100)); }
    public string FontFamily { get => _fontFamily; set => Set(ref _fontFamily, value); }
    public string FontColor { get => _fontColor; set => Set(ref _fontColor, value); }
    public string BoxColor { get => _boxColor; set => Set(ref _boxColor, value); }
    public int SeekStep { get => _seekStep; set => Set(ref _seekStep, Math.Clamp(value, 1, 60)); }
    public int Volume { get => _volume; set => Set(ref _volume, Math.Clamp(value, 0, 100)); }

    public List<string> RecentFiles { get; set; } = [];
    public Dictionary<string, long> ResumePoints { get; set; } = [];

    public void AddRecent(string path)
    {
        RecentFiles.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
        RecentFiles.Insert(0, path);
        if (RecentFiles.Count > 10) RecentFiles.RemoveRange(10, RecentFiles.Count - 10);
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public interface ISettingsService
{
    AppSettings Current { get; }
    void Save();
}

public sealed class SettingsService : ISettingsService
{
    private readonly string _path;
    public AppSettings Current { get; }

    public SettingsService(string path)
    {
        _path = path;
        try
        {
            Current = File.Exists(path)
                ? JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path)) ?? new()
                : new();
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            Current = new();
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
