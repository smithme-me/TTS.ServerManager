using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TTS.ServerManager.Core.Settings;
using TTS.ServerManager.ViewModels.Interfaces;

namespace TTS.ServerManager.ViewModels;

/// <summary>The app settings: theme, accent color, window transparency and the tray. A change is saved at once.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    public const double MaxTransparency = 80;

    /// <summary>The Windows default blue: the first color offered when the user turns the OS accent color off.</summary>
    public const string DefaultAccent = "#0078D4";

    private readonly IAppServices _services;
    private readonly IDialogs _dialogs;
    private AppSettings _settings;

    [ObservableProperty]
    private string _accentText;

    [ObservableProperty]
    private string? _accentError;

    internal SettingsViewModel(IAppServices services, IDialogs dialogs)
    {
        _services = services;
        _dialogs = dialogs;
        _settings = services.Settings.Load();
        _accentText = _settings.AccentColor ?? DefaultAccent;
    }

    /// <summary>In the order of <see cref="AppTheme"/>, so <see cref="ThemeIndex"/> is the enum value.</summary>
    public IReadOnlyList<string> Themes { get; } = ["System", "Light", "Dark"];

    public IReadOnlyList<string> AccentSwatches { get; } =
        ["#0078D4", "#0063B1", "#8764B8", "#C239B3", "#E74856", "#CA5010", "#498205", "#038387", "#567C73", "#69797E"];

    public int ThemeIndex
    {
        get => (int)_settings.Theme;
        set
        {
            AppTheme theme = Enum.IsDefined((AppTheme)value) ? (AppTheme)value : AppTheme.System;
            if (theme != _settings.Theme)
            {
                Save(_settings with { Theme = theme });
                OnPropertyChanged();
                OnPropertyChanged(nameof(PrefersDarkTheme));
            }
        }
    }

    /// <summary>Null follows the OS light or dark setting.</summary>
    public bool? PrefersDarkTheme => _settings.Theme switch
    {
        AppTheme.Light => false,
        AppTheme.Dark => true,
        _ => null,
    };

    /// <summary>Percent, from 0 (solid) to <see cref="MaxTransparency"/>.</summary>
    public int Transparency
    {
        get => Math.Clamp(_settings.Transparency, 0, (int)MaxTransparency);
        set
        {
            int transparency = Math.Clamp(value, 0, (int)MaxTransparency);
            if (transparency != _settings.Transparency)
            {
                Save(_settings with { Transparency = transparency });
                OnPropertyChanged();
            }
        }
    }

    /// <summary>The <c>#RRGGBB</c> color in place of the OS accent color; null uses the OS color.</summary>
    public string? AccentColor => Accents.Normalize(_settings.AccentColor);

    public bool UseSystemAccent
    {
        get => AccentColor is null;
        set
        {
            if (value != UseSystemAccent)
            {
                SetAccent(value ? null : Accents.Normalize(AccentText) ?? DefaultAccent);
            }
        }
    }

    /// <summary>True keeps the app in the tray when its window closes.</summary>
    public bool RunsInTray
    {
        get => _settings.RunsInTray;
        set
        {
            if (value != _settings.RunsInTray)
            {
                Save(_settings with { RunsInTray = value });
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Takes the typed color once it is a whole color; until then the old one stays.</summary>
    partial void OnAccentTextChanged(string value)
    {
        string? color = Accents.Normalize(value);
        AccentError = color is null ? "Type a color such as #0078D4." : null;
        if (color is not null && !UseSystemAccent)
        {
            SetAccent(color);
        }
    }

    [RelayCommand]
    private void PickAccent(string? color)
    {
        if (Accents.Normalize(color) is { } normalized)
        {
            AccentText = normalized;
            SetAccent(normalized);
        }
    }

    [RelayCommand]
    private void OpenLogs() => _dialogs.OpenFolder(_services.Paths.LogsDirectory);

    private void SetAccent(string? color)
    {
        if (color == AccentColor)
        {
            return;
        }

        Save(_settings with { AccentColor = color });
        OnPropertyChanged(nameof(AccentColor));
        OnPropertyChanged(nameof(UseSystemAccent));
    }

    private void Save(AppSettings settings)
    {
        _settings = settings;
        try
        {
            _services.Settings.Save(settings);
        }
        catch (Exception ex) when (Errors.IsFileError(ex))
        {
            _services.Platform.ErrorLog.Write("Save settings", ex);
        }
    }
}
