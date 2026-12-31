namespace TTS.ServerManager.Data.Speech;

internal sealed record ModelsResponse(IReadOnlyList<ModelsResponse.Entry?>? Data)
{
    internal sealed record Entry(string? Id);
}
