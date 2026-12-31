using System.Text.Json;

namespace TTS.ServerManager.Data.Speech;

/// <summary>A voice is a name, or in newer versions of Kokoro an object with an id.</summary>
internal sealed record VoicesResponse(IReadOnlyList<JsonElement>? Voices);
