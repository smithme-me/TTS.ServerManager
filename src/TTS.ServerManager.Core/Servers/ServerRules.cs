using System.Globalization;
using TTS.ServerManager.Data;

namespace TTS.ServerManager.Core.Servers;

/// <summary>What a server in the list can be called, and where it can be. A problem is a text for the user, or null.</summary>
public static class ServerRules
{
    private const int FirstPort = 8880;

    /// <summary>The ports below it need administrator rights on Linux.</summary>
    private const int LowestPort = 1024;

    private const int HighestPort = 65535;

    private const int LowestMemory = 10;

    /// <summary>For 1 server, and for the sum of those that run together. The desktop and the driver need the rest.</summary>
    public const int HighestMemory = 95;

    /// <summary>For one server alone on a card of 16 GB.</summary>
    public const int DefaultMemory = 80;

    public static string? NameProblem(string name, IReadOnlyList<ManagedServer> servers)
    {
        string trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            return "Type a name.";
        }

        return servers.Any(s => s.Name.Equals(trimmed, StringComparison.OrdinalIgnoreCase)) ? "The list already has this name." : null;
    }

    public static string? AddressProblem(string address, IReadOnlyList<ManagedServer> servers)
    {
        if (NormalizeAddress(address) is not { } normalized)
        {
            return "Type an address such as http://127.0.0.1:8880.";
        }

        return servers.Any(s => s.Address.Equals(normalized, StringComparison.OrdinalIgnoreCase)) ? "The list already has this address." : null;
    }

    public static string? PortProblem(string port, IReadOnlyList<ManagedServer> servers) =>
        ParsePort(port) is { } number ? AddressProblem(LocalAddress(number), servers) : $"Type a port from {LowestPort} to {HighestPort}.";

    /// <summary>An address without <c>http://</c> gets it. Null for a text that is not the address of a web server.</summary>
    public static string? NormalizeAddress(string address)
    {
        string trimmed = address.Trim();
        string full = trimmed.Contains("://", StringComparison.Ordinal) ? trimmed : "http://" + trimmed;
        if (!Uri.TryCreate(full, UriKind.Absolute, out Uri? uri))
        {
            return null;
        }

        bool isWeb = uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;

        // The list is a plain file, so an address cannot have a password in it.
        bool isPlain = uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0;
        return isWeb && isPlain ? uri.GetLeftPart(UriPartial.Path).TrimEnd('/') : null;
    }

    public static int? ParsePort(string port)
    {
        bool isNumber = int.TryParse(port.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int number);
        return isNumber && number is >= LowestPort and <= HighestPort ? number : null;
    }

    public static string? MemoryProblem(string percent) =>
        ParseMemory(percent) is null ? $"Type a number from {LowestMemory} to {HighestMemory}." : null;

    public static int? ParseMemory(string percent)
    {
        bool isNumber = int.TryParse(percent.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int number);
        return isNumber && number is >= LowestMemory and <= HighestMemory ? number : null;
    }

    /// <summary>The number in the file can be anything.</summary>
    public static int MemoryOf(ManagedServer server) => Math.Clamp(server.MemoryPercent ?? DefaultMemory, LowestMemory, HighestMemory);

    public static int PortOf(ManagedServer server) => new Uri(server.Address).Port;

    public static string LocalAddress(int port) => "http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture);

    /// <summary>The first port that no server in the list has. Another program can still use it.</summary>
    public static int FreePort(IReadOnlyList<ManagedServer> servers)
    {
        int port = FirstPort;
        while (AddressProblem(LocalAddress(port), servers) is not null)
        {
            port++;
        }

        return port;
    }
}
