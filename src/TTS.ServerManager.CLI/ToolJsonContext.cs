using System.Text.Json.Serialization;

namespace TTS.ServerManager.CLI;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ListResult))]
[JsonSerializable(typeof(StartResult))]
[JsonSerializable(typeof(StopResult))]
[JsonSerializable(typeof(TrayResult))]
internal sealed partial class ToolJsonContext : JsonSerializerContext;
