using TTS.ServerManager.Platform;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>A way to run a new server, with the reason when it is not possible now.</summary>
public sealed class InstallOptionViewModel
{
    internal InstallOptionViewModel(InstallOption option) => Option = option;

    internal InstallOption Option { get; }

    public string Name => InstallText.NameOf(Option.Method);

    public string Description => InstallText.Describe(Option);

    public bool IsReady => Option.State == InstallState.Ready;
}
