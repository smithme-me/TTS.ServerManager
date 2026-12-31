using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace TTS.ServerManager.Data.Speech;

/// <summary>The OpenAI API, which vLLM-Omni has.</summary>
internal sealed class SpeechApi(IHttpClientFactory http) : ISpeechApi
{
    /// <summary>For questions, which need no work of the model.</summary>
    public const string ClientName = "speech";

    /// <summary>For speech: a long text takes minutes.</summary>
    public const string SpeakClientName = "speak";

    private const int LongestMessage = 500;

    public async Task<string?> GetModelAsync(string address, CancellationToken cancellationToken)
    {
        ModelsResponse? answer = await AskAsync(address, "/models", SpeechJsonContext.Default.ModelsResponse, cancellationToken);
        return answer?.Data is { Count: > 0 } models ? models[0]?.Id : null;
    }

    public async Task<IReadOnlyList<string>> GetVoicesAsync(string address, CancellationToken cancellationToken)
    {
        VoicesResponse? answer = await AskAsync(address, "/audio/voices", SpeechJsonContext.Default.VoicesResponse, cancellationToken);
        return [.. (answer?.Voices ?? []).Select(NameOf).OfType<string>().Distinct()];
    }

    public async Task<byte[]> SpeakAsync(string address, SpeechOrder order, CancellationToken cancellationToken)
    {
        var body = new SpeechRequest(
            order.Model,
            order.Text,
            order.Voice,
            order.Instructions,
            "wav",
            order.TaskType,
            order.Language,
            order.Sample,
            order.SampleText,
            order.Sample is not null && order.SampleText is null ? true : null);

        using HttpClient client = http.CreateClient(SpeakClientName);

        using HttpResponseMessage response = await client.PostAsJsonAsync(
            Endpoint(address, "/audio/speech"), body, SpeechJsonContext.Default.SpeechRequest, cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            return await response.Content.ReadAsByteArrayAsync(cancellationToken);
        }

        string status = ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture);
        string said = MessageOf(await response.Content.ReadAsStringAsync(cancellationToken));
        throw new DataException($"The speech server answered with error {status}: {said}", innerException: null);
    }

    /// <summary>Null when the server is away, too slow, or answers something else.</summary>
    private async Task<T?> AskAsync<T>(string address, string path, JsonTypeInfo<T> type, CancellationToken cancellationToken) where T : class
    {
        try
        {
            using HttpClient client = http.CreateClient(ClientName);

            return await client.GetFromJsonAsync(Endpoint(address, path), type, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The time limit of the client.
            return null;
        }
    }

    private static string? NameOf(JsonElement voice) => voice.ValueKind switch
    {
        JsonValueKind.String => voice.GetString(),
        JsonValueKind.Object when voice.TryGetProperty("id", out JsonElement id) && id.ValueKind == JsonValueKind.String => id.GetString(),
        _ => null,
    };

    private static string MessageOf(string answer)
    {
        string? message = null;
        try
        {
            message = JsonSerializer.Deserialize(answer, SpeechJsonContext.Default.ErrorResponse)?.Error?.Message;
        }
        catch (JsonException)
        {
            // Another program at the address, such as a proxy, can answer with a web page.
        }

        string text = message ?? answer;
        return text.Length > LongestMessage ? text[..LongestMessage] : text;
    }

    /// <summary>An address without a path gets <c>/v1</c>, where the servers with this API have it.</summary>
    private static Uri Endpoint(string address, string path)
    {
        string root = new Uri(address).AbsolutePath == "/" ? address.TrimEnd('/') + "/v1" : address;
        return new Uri(root + path);
    }
}
