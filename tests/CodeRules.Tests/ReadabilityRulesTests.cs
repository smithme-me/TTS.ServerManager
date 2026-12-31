namespace CodeRules.Tests;

public sealed class ReadabilityRulesTests
{
    [Fact]
    public void A_condition_has_at_most_3_parts()
    {
        const string Code = """
            class C
            {
                bool M(bool a, bool b, bool c, bool d) => a && b && c;
                bool N(bool a, bool b, bool c, bool d) => a && b && c && d;
                bool L(bool a, bool b, bool c, bool d) => a && System.Array.Exists(new[] { b }, x => x && c && d);
            }
            """;

        Assert.Equal(["MV1101@4"], SourceAnalysis.Find("MV1101", "src/Sample.cs", Code));
    }

    [Fact]
    public void A_condition_does_not_mix_and_with_or()
    {
        const string Code = """
            class C
            {
                bool M(bool a, bool b, bool c) => a || b && c;
                bool N(bool a, bool b, bool c) => a || b || c;
            }
            """;

        Assert.Equal(["MV1102@3"], SourceAnalysis.Find("MV1102", "src/Sample.cs", Code));
    }

    [Fact]
    public void A_condition_does_not_negate_a_group()
    {
        const string Code = """
            class C
            {
                bool M(bool a, bool b) => !(a && b);
                bool N(bool a) => !(a);
            }
            """;

        Assert.Equal(["MV1103@3"], SourceAnalysis.Find("MV1103", "src/Sample.cs", Code));
    }

    [Fact]
    public void No_else_after_a_block_that_jumps()
    {
        const string Code = """
            class C
            {
                int M(int a)
                {
                    if (a > 0)
                    {
                        return 1;
                    }
                    else
                    {
                        a++;
                    }

                    if (a > 1)
                    {
                        a++;
                    }
                    else
                    {
                        a--;
                    }

                    return a;
                }
            }
            """;

        Assert.Equal(["MV1104@9"], SourceAnalysis.Find("MV1104", "src/Sample.cs", Code));
    }

    [Fact]
    public void True_false_and_null_arguments_are_named()
    {
        const string Code = """
            class C
            {
                void M()
                {
                    Save("a", true);
                    Save("a", overwrite: false);
                    Run(true);
                }
            }
            """;

        Assert.Equal(["MV1105@5"], SourceAnalysis.Find("MV1105", "src/Sample.cs", Code));
    }

    [Fact]
    public void A_condition_in_an_expression_body_fits_on_one_line()
    {
        const string Code = """
            class C
            {
                bool A(bool a, bool b) =>
                    a
                    && b;
                int B(bool a) => a ? 1 : 2;
                int D(int a) => a switch
                {
                    1 => 1,
                    _ => 2,
                };
            }
            """;

        Assert.Equal(["MV1106@4"], SourceAnalysis.Find("MV1106", "src/Sample.cs", Code));
    }

    [Fact]
    public void A_doc_summary_has_at_most_3_lines()
    {
        const string Code = """
            class C
            {
                /// <summary>One. Two. Three.</summary>
                void A() { }

                /// <summary>
                /// One.
                /// Two.
                /// Three.
                /// Four.
                /// </summary>
                void B() { }
            }
            """;

        Assert.Equal(["MV1107@6"], SourceAnalysis.Find("MV1107", "src/Sample.cs", Code));
    }

    [Fact]
    public void A_file_holds_one_top_level_type()
    {
        const string Code = """
            namespace N;

            class A
            {
                class Nested { }
            }

            record B(int X);
            """;

        Assert.Equal(["MV1108@8"], SourceAnalysis.Find("MV1108", "src/Sample.cs", Code));
    }

    [Fact]
    public void Test_classes_are_sealed()
    {
        const string Code = """
            public class OpenTests
            {
                [Fact]
                public void A() { }
            }
            """;

        Assert.Equal(["MV1109@1"], SourceAnalysis.Find("MV1109", "src/Sample.cs", Code));
        string sealedCode = Code.Replace("public class", "public sealed class", StringComparison.Ordinal);
        List<string> sealedClass = SourceAnalysis.Find("MV1109", "src/Sample.cs", sealedCode);
        Assert.Empty(sealedClass);
    }

    [Fact]
    public void A_parameter_has_no_default_value()
    {
        const string Code = """
            using System.Runtime.CompilerServices;
            using System.Runtime.InteropServices;

            record R(int Retries = 3);

            class C
            {
                void M(int a, string b = "x") { }
                void N(string? name, [Optional] int a) { }
                void D(string? name = null, System.Threading.CancellationToken token = default) { }
                void Log(string message, [CallerMemberName] string caller = "") { }
                void L() { System.Func<int, int> f = (int x = 1) => x; }
                void P(int a, params int[] values) { }
            }

            class S : System.IO.MemoryStream
            {
                public override System.Threading.Tasks.ValueTask<int> ReadAsync(
                    System.Memory<byte> buffer, System.Threading.CancellationToken cancellationToken = default) => default;
            }
            """;

        Assert.Equal(["MV1110@10", "MV1110@10", "MV1110@12", "MV1110@4", "MV1110@8"], SourceAnalysis.Find("MV1110", "src/Sample.cs", Code));
    }
}
