using static TTS.ServerManager.Architecture.Tests.Repository;

namespace TTS.ServerManager.Architecture.Tests;

/// <summary>
/// Every enforcement point runs the same checks: build/Check.ps1, from people, agents and their turn-end hooks. Other
/// agent tool settings stay on each machine, never in the repository, because they can hold tokens.
/// </summary>
public sealed class AgentSetupTests
{
    private static readonly string[] s_agentFolders =
        [".claude/*", ".cursor/", ".codex/*", ".gemini/", ".windsurf/", ".continue/", ".roo/", ".opencode/", ".agent/", ".agents/"];

    private static readonly string[] s_hookFiles = [".claude/settings.json", ".codex/hooks.json"];

    private static string[] ProtectedPaths() =>
        [.. Read("build/protected-paths.txt").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#'))];

    [Fact]
    public void Protected_paths_exist() =>
        Assert.DoesNotContain(ProtectedPaths(), p => !File.Exists(Path.Combine(Root, p)) && !Directory.Exists(Path.Combine(Root, p)));

    [Fact]
    public void Agents_md_lists_the_protected_paths()
    {
        string agents = Read("AGENTS.md");

        Assert.DoesNotContain(ProtectedPaths(), p => !agents.Contains($"`{p}`", StringComparison.Ordinal));
    }

    // Local agent settings can hold approved commands with tokens in them; Check.ps1 fails when Git tracks one.
    [Fact]
    public void Agent_tool_folders_are_ignored_by_git()
    {
        string[] ignored = [.. File.ReadAllLines(Path.Combine(Root, ".gitignore")).Select(l => l.Trim())];

        Assert.DoesNotContain(s_agentFolders, folder => !ignored.Contains(folder));
        Assert.Equal(s_hookFiles.Select(file => $"!{file}"), ignored.Where(l => l.StartsWith("!.c", StringComparison.Ordinal)));
    }

    [Fact]
    public void The_turn_end_hooks_run_the_check_script() =>
        Assert.All(s_hookFiles, file => Assert.Contains("build/Check.ps1", Read(file), StringComparison.Ordinal));

    [Fact]
    public void Check_script_fails_on_tracked_ignored_files() =>
        Assert.Contains("git ls-files --cached --ignored --exclude-standard", Read("build/Check.ps1"), StringComparison.Ordinal);
}
