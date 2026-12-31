using System.Text.Json;
using System.Text.Json.Serialization;

namespace TTS.ServerManager.Data.Servers;

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true,
    RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true,
    ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true)]
[JsonSerializable(typeof(ServerFile))]
internal sealed partial class ServerJsonContext : JsonSerializerContext;
