using TTS.ServerManager.Platform;

namespace TTS.ServerManager.ViewModels.Tests;

internal sealed class FakeErrorLog : IErrorLog
{
    public List<string> Entries { get; } = [];

    public void Write(string context, Exception exception) => Entries.Add(context);
}
