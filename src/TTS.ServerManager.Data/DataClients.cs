using Microsoft.Extensions.DependencyInjection;
using TTS.ServerManager.Data.Servers;
using TTS.ServerManager.Data.Sounds;
using TTS.ServerManager.Data.Speech;

namespace TTS.ServerManager.Data;

/// <summary>The data sources of one session. The only public way to create them; tests construct it with fakes.</summary>
public sealed class DataClients(IServerStore servers, ISpeechApi speech, ISoundFiles sounds)
{
    /// <summary>The answer needs no work of the model, so a server that takes longer is not ready.</summary>
    private static readonly TimeSpan s_longestAnswer = TimeSpan.FromSeconds(3);

    private static readonly TimeSpan s_longestSpeech = TimeSpan.FromMinutes(10);

    public IServerStore Servers { get; } = servers;

    public ISpeechApi Speech { get; } = speech;

    public ISoundFiles Sounds { get; } = sounds;

    public static DataClients Create(string serversFile, string soundsDirectory)
    {
        var services = new ServiceCollection();
        services.AddHttpClient(SpeechApi.ClientName, client => client.Timeout = s_longestAnswer);
        services.AddHttpClient(SpeechApi.SpeakClientName, client => client.Timeout = s_longestSpeech);
        IHttpClientFactory http = services.BuildServiceProvider().GetRequiredService<IHttpClientFactory>();
        return new DataClients(new FileServerStore(serversFile), new SpeechApi(http), new FileSounds(soundsDirectory));
    }
}
