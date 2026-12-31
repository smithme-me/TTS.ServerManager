using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TTS.ServerManager.Core.Speech;
using TTS.ServerManager.Data;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>The tab that uses one server: the fields that its model needs, and the speech that it made.</summary>
public sealed partial class SpeakViewModel : ObservableObject
{
    private static readonly IReadOnlyList<string> s_sampleTypes = ["wav", "mp3", "flac", "ogg"];

    private readonly SpeechTools _tools;
    private string _model = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(IsStopped), nameof(IsRemote), nameof(NeedsDescription), nameof(NeedsSample), nameof(NeedsVoice))]
    [NotifyPropertyChangedFor(nameof(HasStyle), nameof(HasLanguage))]
    [NotifyCanExecuteChangedFor(nameof(SpeakCommand))]
    private ServerViewModel _server;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SpeakCommand))]
    private string _text = "Hello. This server makes speech from text.";

    /// <summary>The name of the standard text that is in the text box; null for another text.</summary>
    [ObservableProperty]
    private string? _passage;

    /// <summary>True when the form writes the description, and not the user.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SpeakCommand))]
    private bool _isGuided;

    /// <summary>Of a new voice, or how a ready voice speaks.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SpeakCommand))]
    private string _description = "";

    [ObservableProperty]
    private string _language = SpeechRules.AnyLanguage;

    /// <summary>Empty before the server says which voices it has.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVoices))]
    private IReadOnlyList<string> _voices = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SpeakCommand))]
    private string? _voice;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SampleName))]
    [NotifyCanExecuteChangedFor(nameof(SpeakCommand))]
    private string? _samplePath;

    [ObservableProperty]
    private string _sampleText = "";

    [ObservableProperty]
    private string? _error;

    internal SpeakViewModel(ServerViewModel server, SpeechTools tools)
    {
        _tools = tools;
        _server = server;
        Guide.PropertyChanged += (_, _) => SpeakCommand.NotifyCanExecuteChanged();
        Show(server);
    }

    public IReadOnlyList<string> Passages { get; } = [.. SamplePassage.All.Select(p => p.Name)];

    public VoiceGuideViewModel Guide { get; } = new();

    public string Title => "Use " + Server.Name;

    public bool IsStopped => !Server.IsRunning;

    /// <summary>True when this app cannot start the server.</summary>
    public bool IsRemote => Server.Server.Install is null;

    public bool NeedsDescription => SpeechRules.NeedOf(_model) == SpeechNeed.Description;

    public bool NeedsSample => SpeechRules.NeedOf(_model) == SpeechNeed.Sample;

    public bool NeedsVoice => SpeechRules.NeedOf(_model) == SpeechNeed.Voice;

    public bool HasVoices => Voices.Count > 0;

    public bool HasStyle => SpeechRules.HasStyle(_model);

    public bool HasLanguage => SpeechRules.TaskTypeOf(_model) is not null;

    public string? SampleName => Path.GetFileName(SamplePath);

    public IReadOnlyList<string> Languages { get; } = SpeechRules.Languages;

    /// <summary>The newest first.</summary>
    public ObservableCollection<ClipViewModel> Clips { get; } = [];

    /// <summary>After each check of the servers. The fields keep what the user typed.</summary>
    internal void Show(ServerViewModel server)
    {
        // A remote server that is away has no model, and its fields must stay.
        if (server.ModelId is { } model && model != _model)
        {
            _model = model;
            Voices = [];
        }

        Server = server;
        if (server.IsRunning && NeedsVoice && !HasVoices)
        {
            FindVoicesCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task FindVoicesAsync()
    {
        Voices = await _tools.Speech.GetVoicesAsync(Server.Address, CancellationToken.None);
        if (HasVoices && !Voices.Contains(Voice))
        {
            Voice = Voices[0];
        }
    }

    partial void OnPassageChanged(string? value) => Text = TextOf(value) ?? Text;

    partial void OnTextChanged(string value) => Passage = TextOf(Passage) == value ? Passage : null;

    private static string? TextOf(string? passage) => SamplePassage.All.FirstOrDefault(p => p.Name == passage)?.Text;

    /// <summary>Goes on with the text of the form, for a change by hand.</summary>
    [RelayCommand]
    private void EditGuided()
    {
        Description = Guide.Text;
        IsGuided = false;
    }

    [RelayCommand]
    private async Task ChooseSampleAsync() =>
        SamplePath = await _tools.Dialogs.PickFileAsync("Choose a voice sample", s_sampleTypes) ?? SamplePath;

    private bool CanSpeak()
    {
        string? voice = VoiceText();
        return Server.IsRunning && !string.IsNullOrWhiteSpace(Text) && !string.IsNullOrWhiteSpace(voice);
    }

    [RelayCommand(CanExecute = nameof(CanSpeak), IncludeCancelCommand = true)]
    private Task SpeakAsync(CancellationToken cancellationToken) => TryAsync(async () =>
    {
        string text = Text.Trim();
        string voice = VoiceText() ?? "";
        SpeechOrder order = await OrderAsync(text, cancellationToken);
        byte[] sound = await _tools.Speech.SpeakAsync(Server.Address, order, cancellationToken);
        string path = await _tools.Sounds.KeepAsync(sound, cancellationToken);
        var clip = new ClipViewModel(this, path, text, voice);
        Clips.Insert(0, clip);
        Play(clip);
    });

    internal void Play(ClipViewModel clip)
    {
        StopSound();
        _tools.Player.Play(clip.Path);
        clip.IsPlaying = true;
    }

    internal void StopSound()
    {
        _tools.Player.StopSound();
        foreach (ClipViewModel clip in Clips)
        {
            clip.IsPlaying = false;
        }
    }

    /// <summary>Only the speech of this server, with its files.</summary>
    [RelayCommand]
    private Task ClearAsync() => TryAsync(async () =>
    {
        ClipViewModel[] clips = [.. Clips];
        const string Warning = "Delete the speech in this list? The files that you saved stay. The same voice does not come back.";
        if (await _tools.Dialogs.ConfirmAsync("Clear all", Warning, "Delete"))
        {
            foreach (ClipViewModel clip in clips)
            {
                Discard(clip);
            }
        }
    });

    internal Task RemoveAsync(ClipViewModel clip) => TryAsync(() =>
    {
        Discard(clip);
        return Task.CompletedTask;
    });

    private void Discard(ClipViewModel clip)
    {
        // Windows keeps the file open while it plays.
        if (clip.IsPlaying)
        {
            StopSound();
        }

        _tools.Sounds.Delete(clip.Path);
        Clips.Remove(clip);
    }

    internal Task SaveAsync(string path) => TryAsync(async () =>
    {
        if (await _tools.Dialogs.PickSaveFileAsync("Save the speech", "speech.wav") is { } target)
        {
            await _tools.Sounds.CopyAsync(path, target, CancellationToken.None);
        }
    });

    private string? VoiceText() => SpeechRules.NeedOf(_model) switch
    {
        SpeechNeed.Description => IsGuided ? Guide.Text : Description.Trim(),
        SpeechNeed.Sample => SampleName,
        _ => Voice?.Trim(),
    };

    private async Task<SpeechOrder> OrderAsync(string text, CancellationToken cancellationToken)
    {
        string? style = HasStyle && !string.IsNullOrWhiteSpace(Description) ? Description.Trim() : null;
        return new SpeechOrder(_model, text)
        {
            TaskType = SpeechRules.TaskTypeOf(_model),
            Language = HasLanguage ? Language : null,
            Voice = NeedsVoice ? VoiceText() : null,
            Instructions = NeedsDescription ? VoiceText() : style,
            Sample = NeedsSample && SamplePath is { } path ? await _tools.Sounds.ReadSampleAsync(path, cancellationToken) : null,
            SampleText = NeedsSample && !string.IsNullOrWhiteSpace(SampleText) ? SampleText.Trim() : null,
        };
    }

    private async Task TryAsync(Func<Task> work)
    {
        Error = null;
        try
        {
            await work();
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            Error = Errors.Describe(ex);
        }
    }
}
