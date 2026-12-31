namespace TTS.ServerManager.Data.Speech;

internal sealed record ErrorResponse(ErrorResponse.Problem? Error)
{
    internal sealed record Problem(string? Message);
}
