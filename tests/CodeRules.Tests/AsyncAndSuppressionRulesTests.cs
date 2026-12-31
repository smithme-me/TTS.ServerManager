namespace CodeRules.Tests;

public sealed class AsyncAndSuppressionRulesTests
{
    [Fact]
    public void Never_blocks_on_a_task_and_no_async_lambda_on_an_event()
    {
        const string Code = """
            class C
            {
                void M(Task task, Button button)
                {
                    task.GetAwaiter().GetResult();
                    button.Click += async (s, e) => await task;
                    button.Click += (s, e) => Start();
                }
            }
            """;

        Assert.Equal(["MV1301@5"], SourceAnalysis.Find("MV1301", "src/Sample.cs", Code));
        Assert.Equal(["MV1302@6"], SourceAnalysis.Find("MV1302", "src/Sample.cs", Code));
    }

    [Fact]
    public void No_async_void_also_with_a_guard()
    {
        const string Code = """
            class C
            {
                async void Guarded(object sender, EventArgs e)
                {
                    if (sender is null)
                    {
                        return;
                    }

                    try
                    {
                        await Task.Delay(1);
                    }
                    catch (Exception exception)
                    {
                        Log(exception);
                    }
                }

                async void Unguarded(object sender, EventArgs e)
                {
                    await Task.Delay(1);
                }

                async void AfterTry(object sender, EventArgs e)
                {
                    try { Start(); } catch { }
                    await Task.Delay(1);
                }

                async void NotAHandler()
                {
                    try { await Task.Delay(1); } catch { }
                }

                void Outer()
                {
                    async void Local() => await Task.Delay(1);
                }
            }
            """;

        Assert.Equal(["MV1303@20", "MV1303@25", "MV1303@3", "MV1303@31", "MV1303@38"], SourceAnalysis.Find("MV1303", "src/Sample.cs", Code));
    }

    [Fact]
    public void No_pragma_disable_and_no_inspection_comments()
    {
        const string Code = """
            class C
            {
            #pragma warning disable CS0168
                void M() { }
            #pragma warning restore CS0168
                // ReSharper disable once UnusedMember.Local
                void N() { } // NOSONAR
            }
            """;

        Assert.Equal(["MV1401@3"], SourceAnalysis.Find("MV1401", "src/Sample.cs", Code));
        Assert.Equal(["MV1403@6", "MV1403@7"], SourceAnalysis.Find("MV1403", "src/Sample.cs", Code));
    }

    [Fact]
    public void No_suppress_message_also_with_a_justification()
    {
        const string Code = """
            using System.Diagnostics.CodeAnalysis;

            class C
            {
                [SuppressMessage("Usage", "CA1801", Justification = "The framework calls it.")]
                void M(int a) { }

                [SuppressMessage("Usage", "CA1801")]
                void N(int a) { }

                [SuppressMessage("Usage", "CA1801", Justification = " ")]
                void O(int a) { }
            }
            """;

        Assert.Equal(["MV1402@11", "MV1402@5", "MV1402@8"], SourceAnalysis.Find("MV1402", "src/Sample.cs", Code));
    }

    [Fact]
    public void No_global_using()
    {
        const string Code = """
            global using System.Linq;
            using System;
            """;

        Assert.Equal(["MV1404@1"], SourceAnalysis.Find("MV1404", "src/Sample.cs", Code));
    }
}
