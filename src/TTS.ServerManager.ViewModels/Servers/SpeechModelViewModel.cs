using TTS.ServerManager.Core.Servers;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>A model in the box of the server dialog.</summary>
public sealed class SpeechModelViewModel
{
    internal SpeechModelViewModel(SpeechModel model) => Model = model;

    internal SpeechModel Model { get; }

    public string Name => Model.Name;

    public string Use => Model.Use;
}
