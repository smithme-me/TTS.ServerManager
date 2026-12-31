using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;
using TTS.ServerManager.ViewModels.Interfaces;

namespace TTS.ServerManager.ViewModels.Servers;

internal sealed record SpeechTools(ISpeechApi Speech, ISoundFiles Sounds, ISoundPlayer Player, IDialogs Dialogs);
