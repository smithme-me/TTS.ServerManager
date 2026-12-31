using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;
using TTS.ServerManager.Tests;
using TTS.ServerManager.ViewModels.Servers;

namespace TTS.ServerManager.ViewModels.Tests;

public sealed class SpeakTests
{
    private const string Address = "http://127.0.0.1:8880";

    private readonly FakeSpeechApi _speech = new();
    private readonly FakeSounds _sounds = new();
    private readonly FakePlayer _player = new();
    private readonly FakeDialogs _dialogs = new();

    private static ServerViewModel Server(string model, ServerState state) =>
        new(new ManagedServer("Books", Address, Install: null), install: null, new ServerStatus(state, model));

    private SpeakViewModel Open(string model) =>
        new(Server(model, ServerState.Running), new SpeechTools(_speech, _sounds, _player, _dialogs)) { Text = " Hello. " };

    [Fact]
    public async Task A_design_model_needs_a_description()
    {
        SpeakViewModel page = Open("Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign");
        Assert.True(page.NeedsDescription);
        Assert.False(page.SpeakCommand.CanExecute(null));
        page.Description = "A calm voice";

        await page.SpeakCommand.ExecuteAsync(null);

        var expected = new SpeechOrder("Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign", "Hello.")
        {
            TaskType = "VoiceDesign",
            Language = "Auto",
            Instructions = "A calm voice",
        };

        Assert.Equal(expected, Assert.Single(_speech.Orders));
        Assert.Equal("1.wav", _player.Playing);
        Assert.Equal("A calm voice", Assert.Single(page.Clips).Voice);
    }

    [Fact]
    public async Task The_guide_writes_the_description_and_keeps_that_of_the_user()
    {
        SpeakViewModel page = Open("Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign");
        page.Description = "My own words";
        page.IsGuided = true;
        Assert.False(page.SpeakCommand.CanExecute(null));

        Assert.All(page.Guide.Facets, f => Assert.Contains("not in the description", f.Tip, StringComparison.Ordinal));

        page.Guide.Gender = "Female";
        page.Guide.Facets.Single(f => f.Name == "Nasality").Level = 3;
        page.Guide.Facets.Single(f => f.Name == "Energy").Level = 0;
        Assert.Equal("slightly nasal", page.Guide.Facets.Single(f => f.Name == "Nasality").Tip);
        await page.SpeakCommand.ExecuteAsync(null);

        const string Guided = "A female voice. The voice is slightly nasal. It speaks very calmly.";
        Assert.Equal(Guided, Assert.Single(_speech.Orders).Instructions);
        Assert.Equal("My own words", page.Description);
        page.EditGuidedCommand.Execute(null);
        Assert.Equal(Guided, page.Description);
        Assert.False(page.IsGuided);
        page.Guide.ResetCommand.Execute(null);
        Assert.Equal("", page.Guide.Text);
    }

    [Fact]
    public void A_standard_text_fills_the_text_until_the_user_changes_it()
    {
        SpeakViewModel page = Open("kokoro");

        page.Passage = page.Passages[0];
        Assert.StartsWith("When the sunlight strikes", page.Text, StringComparison.Ordinal);
        Assert.Equal(page.Passages[0], page.Passage);
        page.Text += " More.";

        Assert.Null(page.Passage);
        Assert.EndsWith("rainbow. More.", page.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_clone_model_needs_a_sample()
    {
        SpeakViewModel page = Open("Qwen/Qwen3-TTS-12Hz-1.7B-Base");
        await page.ChooseSampleCommand.ExecuteAsync(null);
        Assert.False(page.SpeakCommand.CanExecute(null));
        _dialogs.File = "me.wav";
        await page.ChooseSampleCommand.ExecuteAsync(null);

        await page.SpeakCommand.ExecuteAsync(null);
        page.SampleText = "My words ";
        await page.SpeakCommand.ExecuteAsync(null);

        Assert.Equal(["data:me.wav", "data:me.wav"], _speech.Orders.Select(o => o.Sample));
        Assert.Equal([null, "My words"], _speech.Orders.Select(o => o.SampleText));
        Assert.Equal(2, page.Clips.Count);
    }

    [Fact]
    public async Task Another_model_gets_one_of_its_voices_and_no_field_of_Qwen()
    {
        _speech.Voices = ["ann", "bob"];
        SpeakViewModel page = Open("kokoro");
        page.Voice = "bob";
        page.Description = "from another model";

        await page.SpeakCommand.ExecuteAsync(null);

        Assert.Equal(new SpeechOrder("kokoro", "Hello.") { Voice = "bob" }, Assert.Single(_speech.Orders));
        Assert.False(page.HasLanguage);
    }

    [Fact]
    public void A_server_without_a_list_of_voices_takes_a_name()
    {
        SpeakViewModel page = Open("kokoro");
        Assert.False(page.HasVoices);
        Assert.False(page.SpeakCommand.CanExecute(null));

        page.Voice = "ann";

        Assert.True(page.SpeakCommand.CanExecute(null));
    }

    [Fact]
    public void The_voices_come_when_the_server_starts()
    {
        _speech.Voices = ["ann"];
        var page = new SpeakViewModel(Server("kokoro", ServerState.Stopped), new SpeechTools(_speech, _sounds, _player, _dialogs));
        Assert.True(page.IsStopped);
        Assert.False(page.HasVoices);

        page.Show(Server("kokoro", ServerState.Running));

        Assert.Equal("ann", page.Voice);
        Assert.True(page.SpeakCommand.CanExecute(null));
    }

    [Fact]
    public void Another_model_on_a_remote_server_brings_its_own_voices()
    {
        _speech.Voices = ["ann"];
        SpeakViewModel page = Open("kokoro");
        page.Show(new ServerViewModel(page.Server.Server, install: null, new ServerStatus(ServerState.Stopped, Model: null)));
        Assert.Equal(["ann"], page.Voices);
        _speech.Voices = ["bob"];

        page.Show(Server("orpheus", ServerState.Running));

        Assert.Equal(["bob"], page.Voices);
        Assert.Equal("bob", page.Voice);
    }

    [Fact]
    public async Task A_refused_order_shows_the_reason_and_a_cancel_shows_nothing()
    {
        SpeakViewModel page = Open("kokoro");
        page.Voice = "ann";
        _speech.OnSpeakAsync = _ => throw new DataException("No such voice.", innerException: null);
        await page.SpeakCommand.ExecuteAsync(null);
        Assert.Equal("No such voice.", page.Error);

        _speech.OnSpeakAsync = async token =>
        {
            await Task.Delay(Timeout.Infinite, token);
            return [];
        };

        Task speak = page.SpeakCommand.ExecuteAsync(null);
        page.SpeakCancelCommand.Execute(null);
        await speak;

        Assert.Null(page.Error);
        Assert.Empty(page.Clips);
    }

    [Fact]
    public async Task The_list_of_speech_clears_after_a_question()
    {
        SpeakViewModel page = Open("kokoro");
        page.Voice = "ann";
        await page.SpeakCommand.ExecuteAsync(null);
        await page.SpeakCommand.ExecuteAsync(null);
        _dialogs.Confirm = false;
        await page.ClearCommand.ExecuteAsync(null);
        Assert.Equal(2, page.Clips.Count);

        _dialogs.Confirm = true;
        await page.ClearCommand.ExecuteAsync(null);

        Assert.Empty(page.Clips);
        Assert.Equal(["2.wav", "1.wav"], _sounds.Deleted);
        Assert.Null(_player.Playing);
    }

    [Fact]
    public async Task Only_the_clip_that_plays_can_stop()
    {
        SpeakViewModel page = Open("kokoro");
        page.Voice = "ann";
        await page.SpeakCommand.ExecuteAsync(null);
        await page.SpeakCommand.ExecuteAsync(null);
        Assert.Equal([true, false], page.Clips.Select(c => c.StopCommand.CanExecute(null)));

        page.Clips[1].PlayCommand.Execute(null);
        Assert.Equal([false, true], page.Clips.Select(c => c.StopCommand.CanExecute(null)));

        page.Clips[1].StopCommand.Execute(null);
        Assert.Equal([false, false], page.Clips.Select(c => c.StopCommand.CanExecute(null)));
    }

    [Fact]
    public async Task One_clip_goes_with_its_file_and_the_sound_of_another_goes_on()
    {
        SpeakViewModel page = Open("kokoro");
        page.Voice = "ann";
        await page.SpeakCommand.ExecuteAsync(null);
        await page.SpeakCommand.ExecuteAsync(null);

        await page.Clips[1].RemoveCommand.ExecuteAsync(null);
        Assert.Equal(["1.wav"], _sounds.Deleted);
        Assert.Equal("2.wav", _player.Playing);

        await page.Clips[0].RemoveCommand.ExecuteAsync(null);
        Assert.Empty(page.Clips);
        Assert.Null(_player.Playing);
        Assert.Empty(_dialogs.Confirmations);
    }

    [Fact]
    public async Task Speech_can_play_again_and_go_to_a_file()
    {
        SpeakViewModel page = Open("kokoro");
        page.Voice = "ann";
        await page.SpeakCommand.ExecuteAsync(null);
        page.Clips[0].StopCommand.Execute(null);
        Assert.Null(_player.Playing);

        page.Clips[0].PlayCommand.Execute(null);
        await page.Clips[0].SaveCommand.ExecuteAsync(null);
        Assert.Empty(_sounds.Copies);
        _dialogs.File = "book.wav";
        await page.Clips[0].SaveCommand.ExecuteAsync(null);

        Assert.Equal("1.wav", _player.Playing);
        Assert.Equal([("1.wav", "book.wav")], _sounds.Copies);
    }
}
