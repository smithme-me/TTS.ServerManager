using TTS.ServerManager.Platform;
using TTS.ServerManager.Tests;

namespace TTS.ServerManager.ViewModels.Tests;

internal sealed class FakePlatform : IPlatform
{
    public FakePlatform() => Hosts = new FakeServerHosts(Speech);

    public ISecretStore Secrets { get; } = new MemorySecretStore();

    public IErrorLog ErrorLog { get; } = new FakeErrorLog();

    public FakeSpeechApi Speech { get; } = new();

    public FakeServerHosts Hosts { get; }

    IServerHosts IPlatform.Hosts => Hosts;

    public IAppProcess App { get; } = new FakeAppProcess();

    public ISoundPlayer Player { get; } = new FakePlayer();

    public bool TransparencyEffects => false;
}
