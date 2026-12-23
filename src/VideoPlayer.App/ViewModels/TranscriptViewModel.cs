using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using VideoPlayer.Core;

namespace VideoPlayer.Ui.ViewModels;

public partial class TranscriptViewModel : ObservableObject
{
    private readonly ITranscriptService _service;
    private Transcript _transcript = Transcript.Empty;
    private TimeSpan _time, _offset;

    [ObservableProperty] private string text = "";
    [ObservableProperty] private string fileName = "";

    public AppSettings Settings { get; }
    public string[] Fonts { get; } = ["Segoe UI", "Arial", "Tahoma", "Calibri", "Times New Roman"];
    public string[] Colors { get; } = ["#FFFFFF", "#000000", "#FFFF00", "#4CC2FF", "#7CFC00", "#FF8C00", "#1F2A44", "#5A5A5A"];

    public Brush BoxBrush
    {
        get
        {
            var color = Parse(Settings.BoxColor);
            color.A = (byte)(Settings.Opacity * 2.55);
            return new SolidColorBrush(color);
        }
    }

    public Brush FontBrush => new SolidColorBrush(Parse(Settings.FontColor));
    public FlowDirection TextDirection =>
        Text.Any(c => c is >= '\u0590' and <= '\u08FF') ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    public bool IsAbove => IsShownAt(TranscriptPosition.Above);
    public bool IsOver => IsShownAt(TranscriptPosition.Over);
    public bool IsBelow => IsShownAt(TranscriptPosition.Below);

    public TranscriptViewModel(ITranscriptService service, ISettingsService settings)
    {
        _service = service;
        Settings = settings.Current;
        Settings.PropertyChanged += (_, _) =>
        {
            foreach (var name in new[] { nameof(BoxBrush), nameof(FontBrush), nameof(IsAbove), nameof(IsOver), nameof(IsBelow) })
                OnPropertyChanged(name);
        };
    }

    public void Load(string path)
    {
        _transcript = _service.Load(path);
        _offset = TimeSpan.Zero;
        FileName = Path.GetFileName(path);
        Refresh();
    }

    public void AutoLoad(string videoPath)
    {
        Clear();
        if (Settings.AutoLoad && _service.FindFor(videoPath, Settings.Language) is { } path) Load(path);
    }

    public void Clear()
    {
        _transcript = Transcript.Empty;
        FileName = "";
        Refresh();
    }

    public void Update(TimeSpan time) { _time = time; Refresh(); }
    public void Shift(double seconds) { _offset += TimeSpan.FromSeconds(seconds); Refresh(); }

    private void Refresh() =>
        Text = _transcript.IsTimed ? _transcript.CueAt(_time - _offset)?.Text ?? "" : _transcript.PlainText;

    partial void OnTextChanged(string value)
    {
        OnPropertyChanged(nameof(TextDirection));
    }

    // Keep the selected transcript region visible even when no cue is active or no file is loaded.
    // Settings.ShowTranscript is the independent master on/off switch for transcript display.
    private bool IsShownAt(TranscriptPosition p) => Settings.ShowTranscript && Settings.Position == p;

    private static Color Parse(string value)
    {
        try { return (Color)ColorConverter.ConvertFromString(value); }
        catch (FormatException) { return System.Windows.Media.Colors.Gray; }
    }
}
