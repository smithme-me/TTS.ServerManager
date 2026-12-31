using TTS.ServerManager.Core.Settings;

namespace TTS.ServerManager.Core.Tests;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "TTS.ServerManager.Tests", Guid.NewGuid().ToString("N"));

    private string SettingsFile => Path.Combine(_directory, "settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private void Write(string json)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(SettingsFile, json);
    }

    [Fact]
    public void Saved_settings_load_again()
    {
        var settings = new AppSettings { Theme = AppTheme.Dark, Transparency = 40, AccentColor = "#123456" };

        new SettingsStore(SettingsFile).Save(settings);

        Assert.Equal(settings, new SettingsStore(SettingsFile).Load());
    }

    [Fact]
    public void A_missing_file_gives_the_defaults() => Assert.Equal(new AppSettings(), new SettingsStore(SettingsFile).Load());

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ not json")]
    [InlineData("{ \"theme\": \"NoSuchTheme\" }")]
    public void A_damaged_file_gives_the_defaults(string json)
    {
        Write(json);

        Assert.Equal(new AppSettings(), new SettingsStore(SettingsFile).Load());
    }

    [Fact]
    public void Choices_are_saved_as_names()
    {
        new SettingsStore(SettingsFile).Save(new AppSettings { Theme = AppTheme.Light });

        Assert.Contains("\"theme\": \"Light\"", File.ReadAllText(SettingsFile), StringComparison.Ordinal);
    }

    [Fact]
    public void A_setting_that_the_file_does_not_have_gets_its_default()
    {
        Write("{ \"theme\": \"Dark\" }");

        Assert.Equal(new AppSettings { Theme = AppTheme.Dark }, new SettingsStore(SettingsFile).Load());
    }

    [Fact]
    public void A_file_from_another_version_keeps_what_it_can()
    {
        Write("{ \"transparency\": 10, \"removedSetting\": true }");

        Assert.Equal(new AppSettings { Transparency = 10 }, new SettingsStore(SettingsFile).Load());
    }
}
