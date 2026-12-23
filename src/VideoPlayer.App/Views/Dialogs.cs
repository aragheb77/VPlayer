using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using VideoPlayer.Core;
using VideoPlayer.Ui.Services;

namespace VideoPlayer.Ui.Views;

/// <summary>Small screens built in code: first run, general settings, shortcut help.</summary>
public static class Dialogs
{
    private static (Window, StackPanel) Create(string title, Window? owner)
    {
        var panel = new StackPanel { Margin = new Thickness(20), MinWidth = 320 };
        var window = new Window
        {
            Title = title, Content = panel, Owner = owner, SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize, FlowDirection = Loc.Instance.Direction,
            WindowStartupLocation = owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner
        };
        return (window, panel);
    }

    public static string ChooseLanguage()
    {
        var (window, panel) = Create("Language / اللغة", null);
        var result = "en";
        foreach (var (code, name) in new[] { ("en", "English"), ("ar", "العربية") })
        {
            var button = new Button { Content = name, Margin = new Thickness(4), Padding = new Thickness(8) };
            button.Click += (_, _) => { result = code; window.Close(); };
            panel.Children.Add(button);
        }
        window.ShowDialog();
        return result;
    }

    public static void Settings(Window owner, AppSettings settings)
    {
        var (window, panel) = Create(Loc.Instance["Settings"], owner);
        panel.DataContext = settings;
        foreach (var (key, property) in new[] { ("AutoLoad", "AutoLoad"), ("Resume", "Resume") })
        {
            var box = new CheckBox { Content = Loc.Instance[key] };
            box.SetBinding(CheckBox.IsCheckedProperty, new Binding(property));
            panel.Children.Add(box);
        }
        panel.Children.Add(new TextBlock { Text = Loc.Instance["SeekStep"], Margin = new Thickness(0, 12, 0, 4) });
        var step = new ComboBox { ItemsSource = new[] { 5, 10, 15, 30 } };
        step.SetBinding(ComboBox.SelectedItemProperty, new Binding("SeekStep"));
        panel.Children.Add(step);
        window.ShowDialog();
    }

    private static readonly (string Keys, string Name)[] Keys =
    [
        ("Ctrl+O", "OpenVideo"), ("Ctrl+T", "OpenTranscript"), ("Space / Ctrl+P", "PlayPause"), ("S", "Stop"),
        ("← →", "Seek"), ("Ctrl+← →", "Seek30"), ("PageUp / PageDown", "PrevNext"), ("[  ]  =", "Speed"),
        ("↑ ↓", "Volume"), ("M", "Mute"), ("F / F11 / Esc", "FullScreen"), ("Alt+1 / Alt+2 / Alt+0", "Size"),
        ("T", "ShowTranscript"), ("P", "Position"), ("Ctrl + / −", "FontSize"), ("Ctrl+R", "ResetPosition"),
        ("G / H", "Timing"), ("Ctrl+L", "Language"), ("Ctrl+,", "Settings"), ("F1", "Shortcuts")
    ];

    public static void Shortcuts(Window owner)
    {
        var (window, panel) = Create(Loc.Instance["Shortcuts"], owner);
        foreach (var (keys, name) in Keys)
        {
            var row = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
            var key = new TextBlock { Text = keys, Width = 180, FlowDirection = FlowDirection.LeftToRight };
            row.Children.Add(key);
            row.Children.Add(new TextBlock { Text = Loc.Instance[name] });
            panel.Children.Add(row);
        }
        window.ShowDialog();
    }
}
