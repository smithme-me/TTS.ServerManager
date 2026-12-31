namespace CodeRules.Tests.Rules;

/// <summary>The rules that need only the syntax. The IDs are the same in each repository that has them.</summary>
internal static class RuleList
{
    /// <summary>A condition has at most 3 parts.</summary>
    public static readonly Rule ConditionParts = new("MV1101", "This condition has {0} parts joined by && or ||");

    /// <summary>A condition does not mix &amp;&amp; and ||.</summary>
    public static readonly Rule MixedAndOr = new("MV1102", "This condition mixes && and ||");

    /// <summary>A condition does not negate a group.</summary>
    public static readonly Rule NegatedGroup = new("MV1103", "This condition negates a group: !(...)");

    /// <summary>No else after a block that jumps.</summary>
    public static readonly Rule ElseAfterJump = new("MV1104", "The if block ends with {0}, so the else is not necessary");

    /// <summary>true, false and null arguments are named.</summary>
    public static readonly Rule UnnamedLiteral = new("MV1105", "Name the argument '{0}'; the call has more than one argument");

    /// <summary>A condition in an expression body fits on one line.</summary>
    public static readonly Rule MultiLineConditionBody = new("MV1106", "Put this multi-line condition in a block body");

    /// <summary>An XML doc summary has at most 3 lines.</summary>
    public static readonly Rule LongSummary = new("MV1107", "This summary has {0} lines of text");

    /// <summary>A file holds one top-level type.</summary>
    public static readonly Rule TopLevelTypes = new("MV1108", "Move '{0}' to a file of its own");

    /// <summary>Test classes are sealed.</summary>
    public static readonly Rule UnsealedTestClass = new("MV1109", "Make test class '{0}' sealed");

    /// <summary>No default parameter values.</summary>
    public static readonly Rule ParameterDefault = new("MV1110", "Make the caller pass '{0}': remove the default value");

    /// <summary>No object or dynamic types.</summary>
    public static readonly Rule UntypedValue = new("MV1201", "Use a named type, not '{0}'");

    /// <summary>No anonymous objects.</summary>
    public static readonly Rule AnonymousObject = new("MV1202", "Use a named type, not an anonymous object");

    /// <summary>No cast of a cast.</summary>
    public static readonly Rule CastOfCast = new("MV1203", "A cast of a cast claims a type that nothing checked");

    /// <summary>No ! operator in production code.</summary>
    public static readonly Rule NullForgiving = new("MV1204", "Fix the nullable type, or use ?? throw with a message that names the value");

    /// <summary>No collection copies itself to grow.</summary>
    public static readonly Rule SelfCopy = new("MV1205", "'{0}' copies itself to grow; add to it instead");

    /// <summary>No type lookup by name.</summary>
    public static readonly Rule TypeLookup = new("MV1206", "Reference the type directly, not through Type.GetType");

    /// <summary>No Aggregate.</summary>
    public static readonly Rule Aggregate = new("MV1207", "Use a loop, Sum, Max or ToDictionary instead of Aggregate");

    /// <summary>Statements have readable spacing.</summary>
    public static readonly Rule StatementSpacing = new("MV1208", "Put a blank line before this statement");

    /// <summary>Members have readable spacing.</summary>
    public static readonly Rule MemberSpacing = new("MV1209", "Put a blank line before this member");

    /// <summary>Never block on a task.</summary>
    public static readonly Rule BlockingGetResult = new("MV1301", "Await the task instead of GetAwaiter().GetResult()");

    /// <summary>No async lambda on an event.</summary>
    public static readonly Rule AsyncEventLambda = new("MV1302", "This async lambda is async void; use a plain method that starts the work");

    /// <summary>No async void.</summary>
    public static readonly Rule AsyncVoid = new("MV1303", "'{0}' is async void; an exception from it ends the process");

    /// <summary>No #pragma warning disable.</summary>
    public static readonly Rule PragmaDisable = new("MV1401", "Fix the code, or lower the rule in .editorconfig with a reason");

    /// <summary>No [SuppressMessage].</summary>
    public static readonly Rule SuppressMessage = new("MV1402", "Fix the code, or lower the rule in .editorconfig with a reason");

    /// <summary>No ReSharper disable comments.</summary>
    public static readonly Rule InspectionSuppression = new("MV1403", "Turn the inspection off in .editorconfig with a reason, not in the code");

    /// <summary>No global using.</summary>
    public static readonly Rule GlobalUsing = new("MV1404", "Put the using directive in each file that needs it");

    /// <summary>JSON is read into a record.</summary>
    public static readonly Rule UntypedJson = new("RA0004", "Deserialize to a record with a source-generated JsonSerializerContext, not {0}");

    /// <summary>A generic type has its type parameters in the name: ApiCheck{T}.cs.</summary>
    public static readonly Rule FileName = new("RA0005", "Name the file for its type: {0}.cs");

    /// <summary>The call shows where the method comes from.</summary>
    public static readonly Rule ExtensionMethod = new("RA0006", "Write a plain static or instance method, not an extension method");

    /// <summary>The names in the message are then known when the code compiles.</summary>
    public static readonly Rule DirectLog = new("RA0007", "Log through a [LoggerMessage] method, not {0}");

    /// <summary>A request value must never go to the log.</summary>
    public static readonly Rule LogName = new("RA0008", "The log name '{0}' is not in build/rules/approved-log-names.txt: ask the maintainer");

    /// <summary>Such as A_push_is_refused.</summary>
    public static readonly Rule TestName = new("RA0009", "Describe the behaviour with underscores in the test name '{0}'");
}
