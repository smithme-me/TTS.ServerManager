namespace TTS.ServerManager.Platform;

/// <summary>Everything that differs per operating system. Created once at startup by <c>PlatformProvider.Create()</c>.</summary>
public interface IPlatform
{
    /// <summary>Where passwords and tokens are kept between runs.</summary>
    ISecretStore Secrets { get; }

    /// <summary>Where the log of unexpected errors and crashes goes.</summary>
    IErrorLog ErrorLog { get; }

    IServerHosts Hosts { get; }

    IAppProcess App { get; }

    ISoundPlayer Player { get; }

    /// <summary>True when the OS draws see-through windows. Read at each call: the user can change it at any time.</summary>
    bool TransparencyEffects { get; }
}
