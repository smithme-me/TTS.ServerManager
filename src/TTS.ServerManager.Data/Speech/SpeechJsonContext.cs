using System.Text.Json.Serialization;

namespace TTS.ServerManager.Data.Speech;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(ErrorResponse))]
[JsonSerializable(typeof(ModelsResponse))]
[JsonSerializable(typeof(SpeechRequest))]
[JsonSerializable(typeof(VoicesResponse))]
internal sealed partial class SpeechJsonContext : JsonSerializerContext;
