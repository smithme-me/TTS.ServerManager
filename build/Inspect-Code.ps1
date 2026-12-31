<#
  Runs the JetBrains InspectCode analysis (the Rider and ReSharper inspections) on the solution, and fails on any
  finding. A finding that is wrong for this code is turned off in .editorconfig with a reason (STYLEGUIDE.md).

    ./build/Inspect-Code.ps1
    pwsh ./build/Inspect-Code.ps1      (macOS and Linux)

  -NoBuild skips the InspectCode build and reuses the output of an earlier build with the same -Configuration.

  The report is TestResults/inspectcode.sarif. The tool is in dotnet-tools.json and needs no JetBrains licence.
#>
param(
    [string]$Configuration = 'Debug',
    [switch]$NoBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$solution = Get-ChildItem -Path $root -File | Where-Object { $_.Extension -in '.sln', '.slnx' } | Select-Object -First 1
$report = Join-Path (Join-Path $root 'TestResults') 'inspectcode.sarif'

Push-Location $root
try {
    dotnet tool restore | Out-Null
    if ($LASTEXITCODE) { exit $LASTEXITCODE }

    # InspectCode picks the Visual Studio MSBuild by default, which cannot load its logger; the SDK MSBuild can.
    $sdk = dotnet --version
    $sdkFolder = (dotnet --list-sdks | Where-Object { $_.StartsWith("$sdk ") }) -replace '^\S+ \[(.*)\]$', '$1'
    $msbuild = Join-Path (Join-Path $sdkFolder $sdk) 'MSBuild.dll'

    $build = if ($NoBuild) { '--no-build' } else { '--build' }

    # Only the settings in the repository count, so every machine gets the same findings.
    dotnet jb inspectcode $solution.FullName "--output=$report" --format=Sarif --severity=SUGGESTION `
        "--toolset-path=$msbuild" '--disable-settings-layers:GlobalAll;GlobalPerProduct;SolutionPersonal;ProjectPersonal' `
        $build "--properties:Configuration=$Configuration"
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}
finally {
    Pop-Location
}

$findings = @((Get-Content $report -Raw | ConvertFrom-Json).runs[0].results | Where-Object { $_ })
foreach ($finding in $findings) {
    $location = $finding.locations[0].physicalLocation
    Write-Host "$($location.artifactLocation.uri):$($location.region.startLine): $($finding.ruleId): $($finding.message.text)"
}

if ($findings.Count) {
    Write-Host "InspectCode: $($findings.Count) finding(s). The report is $report."
    exit 1
}

Write-Host 'InspectCode: no findings.'
