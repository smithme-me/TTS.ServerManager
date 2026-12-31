namespace TTS.ServerManager.CLI;

/// <summary>What the user typed. The name is that of a server; for the tray, it is start or stop.</summary>
internal sealed record ToolOptions(string Command, string? Name, bool IsOnly, bool IsAll, bool IsJson)
{
    public const string List = "list";
    public const string Start = "start";
    public const string Tray = "tray";

    private const string Stop = "stop";

    /// <summary>Null for anything that the tool does not know: it never ignores an option.</summary>
    public static ToolOptions? Parse(IReadOnlyList<string> args)
    {
        string[] flags = [.. args.Where(a => a.StartsWith("--", StringComparison.Ordinal))];
        string[] words = [.. args.Except(flags)];
        if (words.Length is 0 or > 2 || flags.Distinct().Count() != flags.Length)
        {
            return null;
        }

        var options = new ToolOptions(
            words[0], words.ElementAtOrDefault(1), flags.Contains("--only"), flags.Contains("--all"), flags.Contains("--json"));

        bool isKnown = flags.All(f => f is "--only" or "--all" or "--json");
        return isKnown && options.IsComplete() ? options : null;
    }

    private bool IsComplete() => Command switch
    {
        Tray => Name is Start or Stop && !IsOnly && !IsAll,
        List => Name is null && !IsOnly && !IsAll,
        Start => Name is not null && !IsAll,
        Stop => Name is null == IsAll && !IsOnly,
        _ => false,
    };
}
