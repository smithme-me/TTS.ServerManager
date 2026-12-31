namespace TTS.ServerManager.Core.Settings;

public sealed record AppSettings
{
    // Not init: the JSON source generator gives an init property that the file does not have 0 or null, not its initial value.
    public AppTheme Theme { get; set; } = AppTheme.System;

    /// <summary>The see-through part of the window, in percent.</summary>
    public int Transparency { get; set; } = 25;

    /// <summary>A <c>#RRGGBB</c> color in place of the OS accent color; null uses the OS color.</summary>
    public string? AccentColor { get; set; }

    /// <summary>False ends the app when its window closes.</summary>
    public bool RunsInTray { get; set; } = true;
}
