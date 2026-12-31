namespace CodeRules.Tests;

public sealed class AntiSlopRulesTests
{
    [Fact]
    public void No_object_or_dynamic_in_production_code()
    {
        const string Code = """
            class C
            {
                object Load() => null;
                dynamic Value;
                void OnClick(object sender, RoutedEventArgs e) { }
                public override bool Equals(object other) => false;
                System.Type T() => typeof(object);
                bool Find() => Resources.TryGetResource("key", out object? found);
            }
            """;

        Assert.Equal(["MV1201@3", "MV1201@4"], SourceAnalysis.Find("MV1201", "src/Sample.cs", Code));
        Assert.Empty(SourceAnalysis.Find("MV1201", "tests/Sample.cs", Code));
    }

    [Fact]
    public void An_event_sender_is_an_object_for_generic_event_args_and_for_a_subscribed_handler()
    {
        const string Code = """
            class C
            {
                C(IPlatformSettings settings, Button button)
                {
                    settings.ColorValuesChanged += OnColorValuesChanged;
                    button.Click += new EventHandler(this.OnClick);
                }

                void OnSegment(object? sender, DataContextEventArgs<Segment> e) { }
                void OnQualified(object sender, Avalonia.Interactivity.RoutedEventArgs? e) { }
                void OnColorValuesChanged(object? sender, PlatformColorValues e) { }
                void OnClick(object sender, Payload e) { }
                void NotSubscribed(object sender, PlatformColorValues e) { }
            }
            """;

        Assert.Equal(["MV1201@13"], SourceAnalysis.Find("MV1201", "src/Sample.cs", Code));
    }

    [Fact]
    public void A_value_converter_keeps_the_signature_of_its_interface()
    {
        const string Code = """
            class C : IValueConverter
            {
                public object? Convert(object? value, Type type, object? parameter, CultureInfo culture)
                {
                    object copy = value;
                    return copy;
                }

                public object? Read(string name) => null;
            }
            """;

        Assert.Equal(["MV1201@5", "MV1201@9"], SourceAnalysis.Find("MV1201", "src/Sample.cs", Code));
    }

    [Fact]
    public void No_anonymous_objects_in_production_code()
    {
        const string Code = """
            class C
            {
                void M()
                {
                    var a = new { Name = "x" };
                }
            }
            """;

        Assert.Equal(["MV1202@5"], SourceAnalysis.Find("MV1202", "src/Sample.cs", Code));
        Assert.Empty(SourceAnalysis.Find("MV1202", "tests/Sample.cs", Code));
    }

    [Fact]
    public void No_cast_of_a_cast()
    {
        const string Code = """
            class C
            {
                void M(int value)
                {
                    var a = (string)(object)value;
                    var b = (value as object) as string;
                    var c = (long)value;
                }
            }
            """;

        Assert.Equal(["MV1203@5", "MV1203@6"], SourceAnalysis.Find("MV1203", "src/Sample.cs", Code));
    }

    [Fact]
    public void No_null_forgiving_operator_in_production_code()
    {
        const string Code = """
            class C
            {
                string _name = null!;

                void M(string? a)
                {
                    var b = a!;

                    // SAFETY: the caller checked a.
                    var c = a!;
                    var d = a ?? throw new System.InvalidOperationException("a is null.");
                    var e = !(a is null) && a != "";
                }
            }
            """;

        Assert.Equal(["MV1204@10", "MV1204@3", "MV1204@7"], SourceAnalysis.Find("MV1204", "src/Sample.cs", Code));
        Assert.Empty(SourceAnalysis.Find("MV1204", "tests/Sample.cs", Code));
    }

    [Fact]
    public void No_collection_copies_itself_to_grow()
    {
        const string Code = """
            class C
            {
                void M(List<int> items, int[] array)
                {
                    array = [.. array, 1];
                    items = items.Append(1).ToList();
                    items = items.Where(i => i > 0).ToList();
                }
            }
            """;

        Assert.Equal(["MV1205@5", "MV1205@6"], SourceAnalysis.Find("MV1205", "src/Sample.cs", Code));
    }

    [Fact]
    public void No_type_lookup_by_name_and_no_aggregate()
    {
        const string Code = """
            class C
            {
                void M(int[] values)
                {
                    var t = Type.GetType("N.C");
                    var s = values.Aggregate(0, (a, b) => a + b);
                }
            }
            """;

        Assert.Equal(["MV1206@5"], SourceAnalysis.Find("MV1206", "src/Sample.cs", Code));
        Assert.Equal(["MV1207@6"], SourceAnalysis.Find("MV1207", "src/Sample.cs", Code));
    }

    [Fact]
    public void Statements_have_readable_spacing()
    {
        const string Code = """
            class C
            {
                void M(int a)
                {
                    if (a > 0)
                    {
                        a++;
                    }
                    a--;
                    var list = new[]
                    {
                        1,
                    };

                    a++;
                    a++;
                }
            }
            """;

        Assert.Equal(["MV1208@10", "MV1208@9"], SourceAnalysis.Find("MV1208", "src/Sample.cs", Code));
    }

    [Fact]
    public void Members_have_readable_spacing()
    {
        const string Code = """
            class C
            {
                private int _a;
                private int _b;
                void M()
                {
                }
                void N() { }
            }
            """;

        Assert.Equal(["MV1209@5", "MV1209@8"], SourceAnalysis.Find("MV1209", "src/Sample.cs", Code));
    }
}
