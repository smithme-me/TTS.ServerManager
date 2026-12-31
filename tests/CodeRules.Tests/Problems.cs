namespace CodeRules.Tests;

/// <summary>Fails with all the problems. Assert.Empty cuts a long text, and build/Check.ps1 shows only the lines with ": error ".</summary>
internal static class Problems
{
    public static void AssertNone(IEnumerable<string> problems)
    {
        string text = string.Join('\n', problems);
        if (text.Length > 0)
        {
            Assert.Fail(text);
        }
    }
}
