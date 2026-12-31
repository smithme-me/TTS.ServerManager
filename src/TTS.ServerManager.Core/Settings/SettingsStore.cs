using System.Text.Json;

namespace TTS.ServerManager.Core.Settings;

public sealed class SettingsStore(string file)
{
    /// <summary>The defaults when the file is missing or cannot be read: the settings only save the user some clicks.</summary>
    public AppSettings Load()
    {
        try
        {
            return File.Exists(file)
                ? JsonSerializer.Deserialize(File.ReadAllText(file), SettingsJsonContext.Default.AppSettings) ?? new AppSettings()
                : new AppSettings();
        }
        catch (JsonException)
        {
            return new AppSettings();
        }
        catch (IOException)
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file) ?? throw new InvalidOperationException($"The settings file {file} has no folder."));
        string temp = file + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, SettingsJsonContext.Default.AppSettings));
        File.Move(temp, file, overwrite: true);
    }
}
