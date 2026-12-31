namespace CodeRules.Tests.Rules;

/// <summary>In the form of a compiler error, which build/Check.ps1 shows.</summary>
internal sealed record Finding(string Path, int Line, string Id, string Message)
{
    public override string ToString() => $"{Path}({Line}): error {Id}: {Message}";
}
