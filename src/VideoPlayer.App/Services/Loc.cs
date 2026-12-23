using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Windows;

namespace VideoPlayer.Ui.Services;

/// <summary>Live localization: XAML binds to Loc.Instance[Key].</summary>
public sealed class Loc : INotifyPropertyChanged
{
    public static Loc Instance { get; } = new();
    private readonly ResourceManager _resources = new("VideoPlayer.Ui.Resources.Strings", typeof(Loc).Assembly);
    private CultureInfo _culture = new("en");

    public event PropertyChangedEventHandler? PropertyChanged;
    public string this[string key] => _resources.GetString(key, _culture) ?? key;
    public FlowDirection Direction => _culture.TextInfo.IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public void SetLanguage(string language)
    {
        _culture = new CultureInfo(language);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Direction)));
    }
}
