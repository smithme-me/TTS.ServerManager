namespace CodeRules.Tests;

public sealed class NameAndLogRulesTests
{
    [Theory]
    [InlineData("src/Check.cs", "class Check { }", 0)]
    [InlineData("src/Check{T}.cs", "record Check<T>(T Value);", 0)]
    [InlineData("src/Check.cs", "record Check<T>(T Value);", 1)]
    [InlineData("src/Other.cs", "enum Check { None }", 1)]
    [InlineData("src/Main.axaml.cs", "class Main { }", 0)]
    [InlineData("src/Main.Search.cs", "partial class Main { }", 0)]
    [InlineData("src/Main.Search.cs", "class Main { }", 1)]
    [InlineData("src/Mainly.cs", "partial class Main { }", 1)]
    [InlineData("src/Program.cs", "return 0;", 0)]
    [InlineData("scripts/Start.cs", "return 0; class Tokens { }", 0)]
    public void A_file_has_the_name_of_its_type(string path, string code, int findings) =>
        Assert.Equal(findings, SourceAnalysis.Find("RA0005", path, code).Count);

    [Fact]
    public void No_extension_methods()
    {
        const string Code = """
            static class C
            {
                static int M(this string text) => 1;
                static int N(string text) => 1;
                extension(string text)
                {
                    int O() => 1;
                }
            }
            """;

        Assert.Equal(["RA0006@3", "RA0006@5"], SourceAnalysis.Find("RA0006", "src/C.cs", Code));
    }

    [Fact]
    public void Production_code_logs_only_through_logger_messages_with_approved_names()
    {
        const string Code = """
            partial class C
            {
                void M()
                {
                    logger.LogInformation("Run {RunId}", id);
                    _log.Log(LogLevel.Error, "Failed");
                    double x = Math.Log(2);
                    LogDone(logger, id);
                }

                [LoggerMessage(Level = LogLevel.Information, Message = "Run {NotApprovedId} "
                    + "has the ticket {NotApprovedText}.")]
                private static partial void LogDone(ILogger logger, string runId, string ticketText);
            }
            """;

        Assert.Equal(["RA0007@5", "RA0007@6"], SourceAnalysis.Find("RA0007", "src/C.cs", Code));
        Assert.Equal(["RA0008@11", "RA0008@11"], SourceAnalysis.Find("RA0008", "src/C.cs", Code));
        Assert.Empty(SourceAnalysis.Find("RA0007", "tests/C.cs", Code));
    }

    [Fact]
    public void A_test_name_describes_the_behaviour_with_underscores()
    {
        const string Code = """
            public sealed class PushTests
            {
                [Fact]
                public void PushIsRefused() { }

                [Theory]
                public void A_push_is_refused(int a) { }

                private void Helper() { }
            }
            """;

        Assert.Equal(["RA0009@4"], SourceAnalysis.Find("RA0009", "tests/PushTests.cs", Code));
    }
}
