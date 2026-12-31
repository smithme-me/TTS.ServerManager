using TTS.ServerManager.Core.Settings;

namespace TTS.ServerManager.ViewModels.Tests;

/// <summary>The app settings: each change is saved at once.</summary>
public sealed class SettingsTests : IDisposable
{
    private readonly FakeServices _services = new();
    private readonly FakeDialogs _dialogs = new();

    public void Dispose() => _services.Dispose();

    private SettingsViewModel Create() => new(_services, _dialogs);

    [Fact]
    public void The_defaults_follow_the_OS()
    {
        SettingsViewModel settings = Create();

        Assert.Null(settings.PrefersDarkTheme);
        Assert.True(settings.UseSystemAccent);
        Assert.Null(settings.AccentColor);
        Assert.Equal(25, settings.Transparency);
    }

    [Fact]
    public void The_theme_is_saved_and_tells_the_app()
    {
        SettingsViewModel settings = Create();
        var changed = new List<string?>();
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.ThemeIndex = (int)AppTheme.Dark;

        Assert.True(settings.PrefersDarkTheme);
        Assert.Contains(nameof(SettingsViewModel.PrefersDarkTheme), changed);
        Assert.Equal(AppTheme.Dark, _services.Settings.Load().Theme);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(40, 40)]
    [InlineData(500, 80)]
    public void The_transparency_stays_between_solid_and_the_limit(int value, int expected)
    {
        SettingsViewModel settings = Create();

        settings.Transparency = value;

        Assert.Equal(expected, settings.Transparency);
    }

    [Fact]
    public void A_transparency_out_of_range_in_the_file_is_limited()
    {
        _services.Settings.Save(new AppSettings { Transparency = 1000 });

        SettingsViewModel settings = Create();

        Assert.Equal(80, settings.Transparency);
    }

    [Fact]
    public void Turning_the_system_accent_off_takes_the_typed_color()
    {
        SettingsViewModel settings = Create();

        settings.UseSystemAccent = false;

        Assert.Equal(SettingsViewModel.DefaultAccent, settings.AccentColor);
        Assert.Equal(SettingsViewModel.DefaultAccent, _services.Settings.Load().AccentColor);
    }

    [Fact]
    public void A_swatch_sets_the_accent_color()
    {
        SettingsViewModel settings = Create();
        settings.UseSystemAccent = false;

        settings.PickAccentCommand.Execute("#8764b8");

        Assert.Equal("#8764B8", settings.AccentColor);
        Assert.Equal("#8764B8", settings.AccentText);
    }

    [Theory]
    [InlineData("12AB34", "#12AB34")]
    [InlineData(" #c239b3 ", "#C239B3")]
    public void A_typed_color_is_taken_once_it_is_whole(string text, string expected)
    {
        SettingsViewModel settings = Create();
        settings.UseSystemAccent = false;

        settings.AccentText = text;

        Assert.Equal(expected, settings.AccentColor);
        Assert.Null(settings.AccentError);
    }

    [Theory]
    [InlineData("#12")]
    [InlineData("#GGGGGG")]
    [InlineData("#1234567")]
    [InlineData("red")]
    [InlineData("")]
    public void A_text_that_is_not_a_color_keeps_the_old_color_and_says_why(string text)
    {
        SettingsViewModel settings = Create();
        settings.UseSystemAccent = false;

        settings.AccentText = text;

        Assert.Equal(SettingsViewModel.DefaultAccent, settings.AccentColor);
        Assert.NotNull(settings.AccentError);
    }

    [Fact]
    public void A_damaged_accent_color_in_the_file_uses_the_OS_color()
    {
        _services.Settings.Save(new AppSettings { AccentColor = "not a color" });

        SettingsViewModel settings = Create();

        Assert.True(settings.UseSystemAccent);
        Assert.Null(settings.AccentColor);
    }

    [Fact]
    public void Turning_the_system_accent_on_again_removes_the_override()
    {
        SettingsViewModel settings = Create();
        settings.UseSystemAccent = false;

        settings.UseSystemAccent = true;

        Assert.Null(settings.AccentColor);
        Assert.Null(_services.Settings.Load().AccentColor);
    }

    [Fact]
    public void The_app_stays_in_the_tray_until_the_user_turns_it_off()
    {
        SettingsViewModel settings = Create();
        Assert.True(settings.RunsInTray);

        settings.RunsInTray = false;

        Assert.False(settings.RunsInTray);
        Assert.False(_services.Settings.Load().RunsInTray);
    }

    [Fact]
    public void The_log_folder_opens()
    {
        Create().OpenLogsCommand.Execute(null);

        Assert.Equal([_services.Paths.LogsDirectory], _dialogs.Folders);
    }
}
