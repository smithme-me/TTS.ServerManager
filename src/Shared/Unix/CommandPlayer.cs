using System.ComponentModel;
using System.Diagnostics;

namespace TTS.ServerManager.Platform;

/// <summary>Plays with a program of the OS that takes the file as its argument. Without that program there is no sound.</summary>
internal sealed class CommandPlayer(string program) : ISoundPlayer, IDisposable
{
    private Process? _playing;

    public void Play(string wavFile)
    {
        StopSound();
        try
        {
            _playing = Process.Start(new ProcessStartInfo(program, [wavFile]));
        }
        catch (Win32Exception)
        {
            _playing = null;
        }
    }

    public void StopSound()
    {
        if (_playing is { HasExited: false })
        {
            _playing.Kill();
        }

        _playing?.Dispose();
        _playing = null;
    }

    public void Dispose() => StopSound();
}
