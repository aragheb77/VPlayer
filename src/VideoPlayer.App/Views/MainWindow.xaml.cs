using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using VideoPlayer.Core;
using VideoPlayer.Ui.Services;
using VideoPlayer.Ui.ViewModels;

namespace VideoPlayer.Ui.Views;

public static class Positions
{
    public const TranscriptPosition Above = TranscriptPosition.Above;
    public const TranscriptPosition Over = TranscriptPosition.Over;
    public const TranscriptPosition Below = TranscriptPosition.Below;
}

public partial class MainWindow : Window
{
    private readonly PlayerViewModel _vm;
    private readonly DispatcherTimer _hide = new() { Interval = TimeSpan.FromSeconds(3) };
    private Point? _grab;
    private bool _fullScreen, _ready, _overlayHooked, _sidePanelWasVisible;
    private WindowState _previousState;
    private string? _pending;

    public MainWindow(PlayerViewModel vm)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        Overlay.DataContext = vm;

        Loaded += (_, _) =>
        {
            Video.MediaPlayer = vm.Playback.Player;
            _ready = true;
            if (_pending != null) vm.Open(_pending);
        };
        Overlay.Loaded += (_, _) => HookOverlayWindow();
        Overlay.SizeChanged += (_, _) => PlaceBox();
        OverBox.SizeChanged += (_, _) => PlaceBox();
        Stage.SizeChanged += (_, _) => SizeBoxes();
        OverBox.MouseLeftButtonDown += StartDrag;
        OverBox.MouseMove += Drag;
        OverBox.MouseLeftButtonUp += (_, _) => { _grab = null; OverBox.ReleaseMouseCapture(); };
        PreviewKeyDown += OnKey;
        Drop += OnDrop;
        MouseMove += (_, _) => Wake();
        _hide.Tick += (_, _) => { if (_fullScreen && !Controls.IsMouseOver) Controls.Visibility = Visibility.Collapsed; };
        vm.Settings.PropertyChanged += (_, _) => { SizeBoxes(); PlaceBox(); };
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(PlayerViewModel.VideoSize)) SizeVideo(); };
    }

    public void OpenWhenReady(string path)
    {
        if (_ready) _vm.Open(path); else _pending = path;
    }

    private void HookOverlayWindow()
    {
        if (_overlayHooked || Window.GetWindow(Overlay) is not { } window || window == this) return;
        _overlayHooked = true;
        window.PreviewKeyDown += OnKey;
        Overlay.Drop += OnDrop;
        Overlay.MouseMove += (_, _) => Wake();
        Overlay.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2 && e.Source == Overlay) ToggleFullScreen(); };
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
        foreach (var file in files.OrderBy(f => Path.GetExtension(f).ToLowerInvariant() is ".srt" or ".vtt" or ".txt"))
            _vm.Open(file);
        e.Handled = true;
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        var mods = Keyboard.Modifiers;
        var s = _vm.Settings;
        Action? action = (mods, key) switch
        {
            (ModifierKeys.Control, Key.O) => () => _vm.OpenVideoCommand.Execute(null),
            (ModifierKeys.Control, Key.T) => () => _vm.OpenTranscriptCommand.Execute(null),
            (ModifierKeys.None, Key.Space) or (ModifierKeys.Control, Key.P) => () => _vm.PlayPauseCommand.Execute(null),
            (ModifierKeys.None, Key.S) => () => _vm.StopCommand.Execute(null),
            (ModifierKeys.None, Key.Left) => () => _vm.Skip(-s.SeekStep),
            (ModifierKeys.None, Key.Right) => () => _vm.Skip(s.SeekStep),
            (ModifierKeys.Control, Key.Left) => () => _vm.Skip(-30),
            (ModifierKeys.Control, Key.Right) => () => _vm.Skip(30),
            (ModifierKeys.None, Key.PageUp) => () => _vm.PreviousCommand.Execute(null),
            (ModifierKeys.None, Key.PageDown) => () => _vm.NextCommand.Execute(null),
            (ModifierKeys.None, Key.OemOpenBrackets) => () => _vm.ChangeSpeed(-1),
            (ModifierKeys.None, Key.OemCloseBrackets) => () => _vm.ChangeSpeed(1),
            (ModifierKeys.None, Key.OemPlus) => () => _vm.ChangeSpeed(0),
            (ModifierKeys.None, Key.Up) => () => _vm.ChangeVolume(5),
            (ModifierKeys.None, Key.Down) => () => _vm.ChangeVolume(-5),
            (ModifierKeys.None, Key.M) => () => _vm.MuteCommand.Execute(null),
            (ModifierKeys.None, Key.F or Key.F11) => ToggleFullScreen,
            (ModifierKeys.None, Key.Escape) when _fullScreen => ToggleFullScreen,
            (ModifierKeys.Alt, Key.D1) => () => _vm.VideoSize = 50,
            (ModifierKeys.Alt, Key.D2 or Key.D0) => () => _vm.VideoSize = 100,
            (ModifierKeys.None, Key.T) => () => s.ShowTranscript = !s.ShowTranscript,
            (ModifierKeys.None, Key.P) => () => s.Position = (TranscriptPosition)(((int)s.Position + 1) % 3),
            (ModifierKeys.Control, Key.OemMinus or Key.Subtract) => () => s.FontSize -= 2,
            (ModifierKeys.Control or (ModifierKeys.Control | ModifierKeys.Shift), Key.OemPlus or Key.Add) => () => s.FontSize += 2,
            (ModifierKeys.Control, Key.R) => ResetPosition,
            (ModifierKeys.None, Key.G) => () => _vm.Transcript.Shift(-0.5),
            (ModifierKeys.None, Key.H) => () => _vm.Transcript.Shift(0.5),
            (ModifierKeys.Control, Key.L) => SwitchLanguage,
            (ModifierKeys.Control, Key.OemComma) => ShowSettings,
            (ModifierKeys.None, Key.F1) => ShowHelp,
            _ => null
        };
        if (action == null) return;
        e.Handled = true;
        action();
    }

    private void StartDrag(object sender, MouseButtonEventArgs e)
    {
        _grab = e.GetPosition(OverBox);
        OverBox.CaptureMouse();
        e.Handled = true;
    }

    private void Drag(object sender, MouseEventArgs e)
    {
        if (_grab is not { } grab || Overlay.ActualWidth <= 0 || Overlay.ActualHeight <= 0) return;
        var p = e.GetPosition(Overlay);
        var left = Math.Clamp(p.X - grab.X, 0, Math.Max(0, Overlay.ActualWidth - OverBox.ActualWidth));
        var top = Math.Clamp(p.Y - grab.Y, 0, Math.Max(0, Overlay.ActualHeight - OverBox.ActualHeight));
        _vm.Settings.BoxX = (left + OverBox.ActualWidth / 2) / Overlay.ActualWidth;
        _vm.Settings.BoxY = (top + OverBox.ActualHeight / 2) / Overlay.ActualHeight;
    }

    private void PlaceBox()
    {
        double w = Overlay.ActualWidth, h = Overlay.ActualHeight;
        OverBox.Width = w * _vm.Settings.BoxWidth / 100;
        OverBox.Height = _vm.Settings.BoxHeight;
        Canvas.SetLeft(OverBox, Math.Clamp(_vm.Settings.BoxX * w - OverBox.Width / 2, 0, Math.Max(0, w - OverBox.Width)));
        Canvas.SetTop(OverBox, Math.Clamp(_vm.Settings.BoxY * h - OverBox.ActualHeight / 2, 0, Math.Max(0, h - OverBox.ActualHeight)));
    }

    private void SizeBoxes()
    {
        double width = Stage.ActualWidth * _vm.Settings.BoxWidth / 100;
        AboveBox.Width = BelowBox.Width = width;
        AboveBox.Height = BelowBox.Height = _vm.Settings.BoxHeight;
    }

    private void VideoArea_SizeChanged(object sender, SizeChangedEventArgs e) => SizeVideo();

    private void SizeVideo()
    {
        Video.Width = VideoArea.ActualWidth * _vm.VideoSize / 100;
        Video.Height = VideoArea.ActualHeight * _vm.VideoSize / 100;
    }

    private void ResetPosition() { _vm.Settings.BoxX = 0.5; _vm.Settings.BoxY = 0.82; }

    private void ToggleFullScreen()
    {
        _fullScreen = !_fullScreen;
        if (_fullScreen)
        {
            _sidePanelWasVisible = SidePanel.Visibility == Visibility.Visible;
            TopBar.Visibility = Controls.Visibility = Visibility.Collapsed;
            SidePanel.Visibility = Visibility.Collapsed;
            _previousState = WindowState;
            WindowStyle = WindowStyle.None;
            WindowState = WindowState.Normal;
            WindowState = WindowState.Maximized;
        }
        else
        {
            TopBar.Visibility = Controls.Visibility = Visibility.Visible;
            SidePanel.Visibility = _sidePanelWasVisible ? Visibility.Visible : Visibility.Collapsed;
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowState = _previousState;
            _hide.Stop();
        }
    }

    private void Wake()
    {
        if (!_fullScreen) return;
        Controls.Visibility = Visibility.Visible;
        _hide.Stop();
        _hide.Start();
    }

    private void SwitchLanguage()
    {
        _vm.Settings.Language = _vm.Settings.Language == "ar" ? "en" : "ar";
        Loc.Instance.SetLanguage(_vm.Settings.Language);
    }

    private void ShowSettings() => Dialogs.Settings(this, _vm.Settings);
    private void ShowHelp() => Dialogs.Shortcuts(this);
    private void Back_Click(object sender, RoutedEventArgs e) => _vm.Skip(-10);
    private void Forward_Click(object sender, RoutedEventArgs e) => _vm.Skip(10);
    private void FullScreen_Click(object sender, RoutedEventArgs e) => ToggleFullScreen();
    private void Reset_Click(object sender, RoutedEventArgs e) => ResetPosition();
    private void Settings_Click(object sender, RoutedEventArgs e) => ShowSettings();
    private void Help_Click(object sender, RoutedEventArgs e) => ShowHelp();
    private void Language_Click(object sender, RoutedEventArgs e) => SwitchLanguage();
    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    private void TranscriptSettings_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item)
            SidePanel.Visibility = item.IsChecked ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Recent_Click(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = (UIElement)sender };
        foreach (var path in _vm.Settings.RecentFiles.ToList())
        {
            var item = new MenuItem { Header = new TextBlock { Text = path } };
            item.Click += (_, _) => _vm.Open(path);
            menu.Items.Add(item);
        }
        menu.IsOpen = menu.Items.Count > 0;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        _vm.SaveResume();
        base.OnClosing(e);
    }
}
