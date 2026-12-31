using System.Globalization;

namespace TTS.ServerManager.Platform;

/// <param name="Port">On 127.0.0.1.</param>
/// <param name="Model">The name on Hugging Face. The first start downloads it.</param>
/// <param name="MemoryPercent">The part of the graphics memory that the server reserves.</param>
public sealed record ServerLaunch(int Port, string Model, int MemoryPercent)
{
    public string PortText => Port.ToString(CultureInfo.InvariantCulture);

    /// <summary>The part for the stage that makes the speech codes. It needs more than the one that makes the sound.</summary>
    public string TalkerShare => Share(5);

    public string DecoderShare => Share(3);

    private string Share(int eighths) => (MemoryPercent * eighths / 800.0).ToString("0.000", CultureInfo.InvariantCulture);
}
