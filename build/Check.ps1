<#
  The one command that runs the checks. People, agents, CI and the turn-end hooks of the agents call it, so "the checks"
  have one definition. Failures go to stderr; success prints one line.

  -Full             also InspectCode, which takes some minutes: CI, and before a change is complete
  -SkipIfUnchanged  for the hooks: return at once when no file changed since the last run, and print nothing on success
                    (Codex refuses text on stdout). After a failure, the exit code is then 1, which lets the agent stop:
                    it already has the report
  -FailExitCode     the exit code on failure; the hooks need 2
  -AllowProtected   the maintainer's own change to a protected path. An agent never passes it.
#>
param(
    [switch] $Full,
    [switch] $SkipIfUnchanged,
    [switch] $AllowProtected,
    [int] $FailExitCode = 1
)

# The parts of this repository: its .NET solutions, and its folders with a package.json. An empty list has no checks.
$solutions = @('TTS.ServerManager.slnx')
$webFolders = @()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

function Get-Hash([string] $text) {
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($text)))
}

# Without Git there is no list of files, so a run could pass with nothing checked.
git rev-parse --is-inside-work-tree 2>$null | Out-Null

if ($LASTEXITCODE) {
    [Console]::Error.WriteLine('The checks need a Git repository: run git init, and make the first commit.')
    exit 1
}

# A run with -AllowProtected has its own state, or the hook would accept the protected files that it let through.
$kind = $AllowProtected ? 'allowed' : 'all'
$state = Join-Path ([IO.Path]::GetTempPath()) "code-rules-$((Get-Hash $root.ToLowerInvariant()).Substring(0, 16))-$kind.state"
$failedState = "$state.failed"
$failures = [Collections.Generic.List[string]]::new()

# One line for each problem: no project suffix, no help link, no repeats (MSBuild reports an error once per target).
function Add-Failure([string] $title, $lines, [int] $limit = 40) {
    $failures.Add($title)
    $problems = @($lines |
        ForEach-Object { ([string] $_) -replace ' \[[^\]]+\.csproj\]$', '' -replace ' \(https?://[^)]+\)', '' } |
        ForEach-Object { $_.Replace($root + [IO.Path]::DirectorySeparatorChar, '').Trim() } |
        Where-Object { $_ } |
        Select-Object -Unique)

    $problems | Select-Object -First $limit | ForEach-Object { $failures.Add("  $_") }

    if ($problems.Count -gt $limit) {
        $failures.Add("  ... and $($problems.Count - $limit) more")
    }
}

# The content and not the time: a commit, a branch change or a formatter can write the same file again.
$files = (git ls-files -z --cached --others --exclude-standard) -split "`0" | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) }
$fingerprint = Get-Hash (($files | Sort-Object | ForEach-Object { "$_|$((Get-FileHash -LiteralPath $_).Hash)" }) -join "`n")

if ($SkipIfUnchanged -and (Test-Path $state) -and (Get-Content $state -Raw) -eq $fingerprint) {
    exit 0
}

if ($SkipIfUnchanged -and (Test-Path $failedState) -and (Get-Content $failedState -Raw) -eq $fingerprint) {
    [Console]::Error.WriteLine('The checks failed for these same files, and no file changed since: pwsh build/Check.ps1 shows the report.')
    exit 1
}

# A tracked file that .gitignore excludes, such as an agent tool's settings, could carry a token into the repository.
$ignored = @(git ls-files --cached --ignored --exclude-standard)

if ($ignored) {
    Add-Failure 'Git tracks files that .gitignore excludes; remove them with git rm --cached:' $ignored
}

if (-not $AllowProtected) {
    $protected = Get-Content (Join-Path $PSScriptRoot 'protected-paths.txt') | ForEach-Object { $_.Trim() } | Where-Object { $_ -and -not $_.StartsWith('#') }
    # Without renames, a protected file that moved shows as deleted.
    $changed = git status --porcelain=v1 --untracked-files=all --no-renames | ForEach-Object { $_.Substring(3).Trim('"') }
    $hits = $changed | Where-Object {
        $file = $_
        $protected | Where-Object { $file -eq $_ -or ($_.EndsWith('/') -and $file.StartsWith($_, [StringComparison]::OrdinalIgnoreCase)) }
    }

    if ($hits) {
        Add-Failure 'Protected files changed (build/protected-paths.txt). Undo the change, or ask the maintainer:' $hits
    }
}

$scriptProblems = foreach ($script in $files | Where-Object { $_.EndsWith('.ps1') }) {
    $errors = $null
    [void][Management.Automation.Language.Parser]::ParseFile((Join-Path $root $script), [ref]$null, [ref]$errors)
    $errors | ForEach-Object { "${script}:$($_.Extent.StartLineNumber): $($_.Message)" }
}

if ($scriptProblems) {
    Add-Failure 'PowerShell scripts do not parse:' $scriptProblems
}

if ($solutions) {
    $rules = dotnet run --project tests/CodeRules.Tests 2>&1

    if ($LASTEXITCODE) {
        Add-Failure 'tests/CodeRules.Tests failed:' ($rules | Select-String -Pattern ': error |Assert\.|Expected|Actual' | Select-Object -ExpandProperty Line)
    }
}

$usesTestingPlatform = (Test-Path global.json) -and (Get-Content global.json -Raw).Contains('Microsoft.Testing.Platform')

foreach ($solution in $solutions) {
    $build = dotnet build $solution -nologo -v:q 2>&1

    # The tests and the format check need code that compiles.
    if ($LASTEXITCODE) {
        Add-Failure "dotnet build $solution failed:" ($build | Select-String -Pattern ': (error|warning) ' | Select-Object -ExpandProperty Line)
        continue
    }

    $target = $usesTestingPlatform ? @('--solution', $solution) : @($solution)
    $test = dotnet test @target --no-build 2>&1

    if ($LASTEXITCODE) {
        Add-Failure "dotnet test $solution failed:" ($test | Select-String -Pattern '^\s*failed |Assert\.|Expected|Actual|found:|^\s+(src|tests|docs)[\\/]|: error |zero tests' | Select-Object -ExpandProperty Line)
    }

    $format = dotnet format $solution --verify-no-changes 2>&1

    if ($LASTEXITCODE) {
        Add-Failure "Formatting differs; run: dotnet format $solution" $format 15
    }
}

$env:NO_COLOR = '1'
$webChecks = foreach ($folder in $webFolders) {
    'typecheck', 'lint', 'test-run' | ForEach-Object { @{ Folder = $folder; Script = $_ } }
}

$webFailures = $webChecks | ForEach-Object -Parallel {
    Set-Location (Join-Path $using:root $_.Folder)
    $output = npm run --silent $_.Script 2>&1

    if ($LASTEXITCODE) {
        @{ Title = "npm run $($_.Script) failed in $($_.Folder):"; Lines = @($output) }
    }
}

foreach ($failure in $webFailures) {
    Add-Failure $failure.Title $failure.Lines 80
}

if ($Full -and $failures.Count -eq 0) {
    $inspect = & (Join-Path $PSScriptRoot 'Inspect-Code.ps1') -NoBuild *>&1

    if ($LASTEXITCODE) {
        Add-Failure 'InspectCode findings:' ($inspect | Select-String -Pattern ': \.?\w+(\.\w+)*: ' | Select-Object -ExpandProperty Line)
    }
}

if ($failures.Count -gt 0) {
    $failures.Add('Fix the code. If a check is wrong for this code, stop and ask the maintainer (AGENTS.md).')
    [Console]::Error.WriteLine($failures -join "`n")

    # Only a hook gives its report to the agent, so only a hook may skip the next one.
    if ($SkipIfUnchanged) {
        Set-Content -Path $failedState -Value $fingerprint -NoNewline
    }

    exit $FailExitCode
}

Set-Content -Path $state -Value $fingerprint -NoNewline

if (-not $SkipIfUnchanged) {
    Write-Host 'All checks passed.'
}

exit 0
