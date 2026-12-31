using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using TTS.ServerManager.App.Views;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;
using TTS.ServerManager.Tests;

namespace TTS.ServerManager.App.Tests;

public sealed class SpeakViewTests
{
    private static async Task<TestWindow> OpenAsync(string model, bool isRunning)
    {
        TestWindow test = await TestWindow.OpenAsync();
        test.Services.Store.Servers.Add(new ManagedServer("Books", "http://127.0.0.1:8880", InstallMethod.Wsl) { Model = model });
        if (isRunning)
        {
            test.Services.Platform.Speech.Models["http://127.0.0.1:8880"] = model;
        }

        await test.Main.Servers.LoadCommand.ExecuteAsync(null);
        TestWindow.Settle();
        return test;
    }

    [AvaloniaFact]
    public async Task The_tab_comes_with_the_selection_and_stays_open_after_a_refresh()
    {
        using TestWindow test = await OpenAsync("Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign", isRunning: true);
        Assert.False(test.Has("SpeakTab"));

        test.Main.Servers.Selected = test.Main.Servers.Rows[0];
        TestWindow.Settle();
        TabItem tab = test.Find<TabItem>(t => t.Name == "SpeakTab");
        Assert.Equal("Use Books", tab.Header);
        test.Click(tab, new Point(10, 10));
        Assert.True(test.Has("DescriptionBox"));
        Assert.False(test.Has("SampleButton"));
        Assert.False(test.Has("SpeakStartButton"));

        await test.Main.Servers.LoadCommand.ExecuteAsync(null);
        TestWindow.Settle();
        Assert.True(test.Has("DescriptionBox"));
        Assert.Equal(1, test.Main.Servers.Page);
    }

    [AvaloniaFact]
    public async Task A_stopped_server_can_start_in_its_tab_and_then_speak()
    {
        using TestWindow test = await OpenAsync("Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign", isRunning: false);
        test.Main.Servers.Selected = test.Main.Servers.Rows[0];
        test.Main.Servers.Page = 1;
        TestWindow.Settle();
        Assert.False(test.Find<Button>(b => b.Name == "SpeakButton").IsEffectivelyEnabled);

        test.Click(test.Find<Button>(b => b.Name == "SpeakStartButton"), new Point(10, 10));
        test.Find<TextBox>(b => b.Name == "DescriptionBox").Text = "A calm voice";
        TestWindow.Settle();
        test.Click(test.Find<Button>(b => b.Name == "SpeakButton"), new Point(10, 10));

        Assert.False(test.Has("SpeakStartButton"));
        Assert.Single(test.Services.Platform.Speech.Orders);
        Assert.Equal(1, test.Find<ItemsControl>(c => c.Name == "Clips").ItemCount);
    }

    [AvaloniaTheory]
    [InlineData("", "ann")]
    [InlineData("ann,bob", "bob")]
    public async Task A_remote_server_that_comes_back_takes_a_voice(string voices, string voice)
    {
        using TestWindow test = await TestWindow.OpenAsync();
        FakeSpeechApi speech = test.Services.Platform.Speech;
        speech.Voices = voices.Split(',', StringSplitOptions.RemoveEmptyEntries);
        test.Services.Store.Servers.Add(new ManagedServer("Remote", "http://10.0.0.5:8880", Install: null));
        await test.Main.Servers.LoadCommand.ExecuteAsync(null);
        test.Main.Servers.Selected = test.Main.Servers.Rows[0];
        test.Main.Servers.Page = 1;
        TestWindow.Settle();
        Assert.False(test.Has("SpeakStartButton"));
        speech.Models["http://10.0.0.5:8880"] = "kokoro";

        test.Click(test.Find<Button>(b => b.Name == "CheckButton"), new Point(10, 10));
        TestWindow.Settle();
        Assert.False(test.Has("CheckButton"));
        if (voices.Length > 0)
        {
            test.Find<ComboBox>(b => b.Name == "VoiceBox").SelectedItem = voice;
        }
        else
        {
            test.Find<TextBox>(b => b.Name == "VoiceNameBox").Text = voice;
        }

        TestWindow.Settle();
        await test.Main.Servers.LoadCommand.ExecuteAsync(null);
        TestWindow.Settle();
        test.Click(test.Find<Button>(b => b.Name == "SpeakButton"), new Point(10, 10));

        Assert.Equal(voice, Assert.Single(speech.Orders).Voice);
    }

    [AvaloniaFact]
    public async Task A_drag_in_the_chart_changes_the_description()
    {
        using TestWindow test = await OpenAsync("Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign", isRunning: true);
        test.Main.Servers.Selected = test.Main.Servers.Rows[0];
        test.Main.Servers.Page = 1;
        TestWindow.Settle();
        test.Click(test.Find<RadioButton>(b => b.Name == "GuideButton"), new Point(10, 10));
        Assert.False(test.Has("DescriptionBox"));
        RadarChart chart = test.Find<RadarChart>(c => c.Name == "VoiceChart");
        chart.BringIntoView();
        TestWindow.Settle();

        Drag(test, chart, chart.PointOf(0, 2), chart.PointOf(0, 0));
        Drag(test, chart, chart.PointOf(5, 3), chart.PointOf(5, 4) + new Vector(0, 200));

        Assert.Equal("The voice is very low-pitched. It speaks very fast.", test.Find<SelectableTextBlock>(t => t.Name == "GuideText").Text);
        Assert.Equal([0, 2, 2, 2, 2, 4, 2, 2, 2], test.Main.Servers.Speak?.Guide.Facets.Select(f => f.Level));
        Assert.Equal(9, test.Find<ItemsControl>(c => c.Name == "FacetSliders").ItemCount);
    }

    [AvaloniaFact]
    public async Task Another_server_keeps_the_guide_of_the_first_one()
    {
        const string Model = "Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign";
        using TestWindow test = await OpenAsync(Model, isRunning: true);
        test.Services.Store.Servers.Add(new ManagedServer("Other", "http://127.0.0.1:8881", InstallMethod.Wsl) { Model = Model });
        await test.Main.Servers.LoadCommand.ExecuteAsync(null);
        test.Main.Servers.Selected = test.Main.Servers.Rows[0];
        test.Main.Servers.Page = 1;
        TestWindow.Settle();
        test.Click(test.Find<RadioButton>(b => b.Name == "GuideButton"), new Point(10, 10));
        test.Find<ComboBox>(b => b.Name == "GenderBox").SelectedItem = "Female";
        test.Find<ComboBox>(b => b.Name == "PassageBox").SelectedIndex = 0;
        TestWindow.Settle();

        test.Main.Servers.Selected = test.Main.Servers.Rows[1];
        TestWindow.Settle();
        Assert.True(test.Has("DescriptionBox"));
        test.Main.Servers.Selected = test.Main.Servers.Rows[0];
        TestWindow.Settle();

        Assert.Equal("A female voice.", test.Find<SelectableTextBlock>(t => t.Name == "GuideText").Text);
        Assert.Equal("The Rainbow Passage", test.Find<ComboBox>(b => b.Name == "PassageBox").SelectedItem);
    }

    private static void Drag(TestWindow test, RadarChart chart, Point from, Point to)
    {
        Assert.NotNull(chart.TranslatePoint(from, test.Window));
        Point start = chart.TranslatePoint(from, test.Window) ?? default;
        Point end = chart.TranslatePoint(to, test.Window) ?? default;
        test.Window.MouseDown(start, MouseButton.Left);
        test.Window.MouseMove(end);
        test.Window.MouseUp(end, MouseButton.Left);
        TestWindow.Settle();
    }
}
