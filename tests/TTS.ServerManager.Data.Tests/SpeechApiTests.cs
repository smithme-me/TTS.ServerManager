using System.Net;
using Microsoft.Extensions.DependencyInjection;
using TTS.ServerManager.Data.Speech;

namespace TTS.ServerManager.Data.Tests;

public sealed class SpeechApiTests
{
    private static SpeechApi Over(FakeHandler handler)
    {
        var services = new ServiceCollection();
        services.AddHttpClient(SpeechApi.ClientName).ConfigurePrimaryHttpMessageHandler(() => handler);
        services.AddHttpClient(SpeechApi.SpeakClientName).ConfigurePrimaryHttpMessageHandler(() => handler);
        return new SpeechApi(services.BuildServiceProvider().GetRequiredService<IHttpClientFactory>());
    }

    private static async Task<(string? Model, Uri? Asked)> AskAsync(string address, Func<HttpResponseMessage> answer)
    {
        using var handler = new FakeHandler(answer);
        string? model = await Over(handler).GetModelAsync(address, TestContext.Current.CancellationToken);
        return (model, handler.Asked);
    }

    private static Func<HttpResponseMessage> Json(string text) => () => new HttpResponseMessage { Content = new StringContent(text) };

    [Theory]
    [InlineData("http://127.0.0.1:8880", "http://127.0.0.1:8880/v1/models")]
    [InlineData("https://box/tts/v1", "https://box/tts/v1/models")]
    public async Task The_model_comes_from_the_list_of_the_server(string address, string expected)
    {
        (string? model, Uri? asked) = await AskAsync(address, Json("""{"object":"list","data":[{"id":"Qwen/Base","root":"x"}]}"""));

        Assert.Equal("Qwen/Base", model);
        Assert.Equal(expected, asked?.AbsoluteUri);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html>")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"data\":[]}")]
    [InlineData("{\"data\":[null]}")]
    [InlineData("{\"data\":[{\"id\":5}]}")]
    public async Task An_answer_without_a_model_is_no_model(string text) => Assert.Null((await AskAsync("http://127.0.0.1:1", Json(text))).Model);

    [Fact]
    public async Task A_server_that_is_away_or_too_slow_has_no_model()
    {
        Assert.Null((await AskAsync("http://127.0.0.1:1", () => throw new HttpRequestException("refused"))).Model);
        Assert.Null((await AskAsync("http://127.0.0.1:1", () => throw new TaskCanceledException("time limit"))).Model);
        Assert.Null((await AskAsync("http://127.0.0.1:1", () => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable))).Model);
    }

    [Fact]
    public async Task Only_the_fields_that_the_model_has_go_to_the_server()
    {
        using var handler = new FakeHandler(() => new HttpResponseMessage { Content = new ByteArrayContent([1, 2]) });
        SpeechApi api = Over(handler);

        await api.SpeakAsync("http://a:1", new SpeechOrder("kokoro", "Hi \"you\"") { Voice = "ann" }, TestContext.Current.CancellationToken);
        Assert.Equal("""{"model":"kokoro","input":"Hi \u0022you\u0022","voice":"ann","response_format":"wav"}""", handler.Body);

        var clone = new SpeechOrder("q", "Hi") { TaskType = "Base", Language = "Auto", Sample = "data:x" };
        byte[] sound = await api.SpeakAsync("http://a:1/tts/v1", clone, TestContext.Current.CancellationToken);

        Assert.Equal([1, 2], sound);
        Assert.Equal("http://a:1/tts/v1/audio/speech", handler.Asked?.AbsoluteUri);
        Assert.Equal(
            """{"model":"q","input":"Hi","response_format":"wav","task_type":"Base","language":"Auto","""
            + "\"ref_audio\":\"data:x\",\"x_vector_only_mode\":true}",
            handler.Body);
    }

    [Theory]
    [InlineData("""{"error":{"message":"No such voice.","code":400}}""", "error 400: No such voice.")]
    [InlineData("""{"error":null}""", "error 400: {")]
    [InlineData("<html>", "error 400: <html>")]
    public async Task A_refused_order_says_why(string answer, string expected)
    {
        using var handler = new FakeHandler(() => new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = new StringContent(answer) });

        DataException error = await Assert.ThrowsAsync<DataException>(
            () => Over(handler).SpeakAsync("http://a:1", new SpeechOrder("q", "Hi"), TestContext.Current.CancellationToken));

        Assert.Contains(expected, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"voices":["vivian","ryan","ryan"],"uploaded_voices":[]}""", new[] { "vivian", "ryan" })]
    [InlineData("""{"voices":[{"id":"ann","name":"A"},{"name":"B"},5,null]}""", new[] { "ann" })]
    [InlineData("""{"voices":null}""", new string[0])]
    [InlineData("<html>", new string[0])]
    public async Task The_voices_come_from_each_known_form(string answer, string[] expected)
    {
        using var handler = new FakeHandler(Json(answer));

        Assert.Equal(expected, await Over(handler).GetVoicesAsync("http://a:1", TestContext.Current.CancellationToken));
        Assert.Equal("http://a:1/v1/audio/voices", handler.Asked?.AbsoluteUri);
    }

    private sealed class FakeHandler(Func<HttpResponseMessage> answer) : HttpMessageHandler
    {
        public Uri? Asked { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked = request.RequestUri;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return answer();
        }
    }
}
