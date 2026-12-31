namespace CodeRules.Tests;

public sealed class JsonRulesTests
{
    private const string Code = """
        class C
        {
            string? M(string json) => JsonNode.Parse(json)?["name"]?.ToString();
            string? N(string json) => JsonDocument.Parse(json).RootElement.GetProperty("name").GetString();
            Name? O(string json) => JsonSerializer.Deserialize(json, NameJson.Default.Name);
        }
        """;

    [Theory]
    [InlineData("src/Sample.cs", 2)]
    [InlineData("tests/Sample.cs", 0)]
    public void Production_code_reads_JSON_into_a_record(string path, int findings) =>
        Assert.Equal(findings, SourceAnalysis.Find("RA0004", path, Code).Count);
}
