<#
  Writes the licenses of the packages in the published programs. Fails for a package with a license that is not known.
  Run it after dotnet publish -r <Runtime>, which writes the list of packages.
#>
param(
    [Parameter(Mandatory)] [string] $Runtime,
    [Parameter(Mandatory)] [string] $OutputFile
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$packages = [Collections.Generic.SortedDictionary[string, string]]::new()

foreach ($project in 'App', 'CLI') {
    $assets = Get-Content (Join-Path $root "src/TTS.ServerManager.$project/obj/project.assets.json") -Raw | ConvertFrom-Json -AsHashtable
    $target = $assets.targets["net10.0/$Runtime"]

    if (-not $target) {
        throw "$project is not published for $Runtime."
    }

    foreach ($id in $target.Keys) {
        # The .NET runtime in a native program comes from the compiler package, which has no assets.
        $files = @($target[$id].runtime.Keys) + @($target[$id].native.Keys) | Where-Object { $_ -and -not $_.EndsWith('/_._') }
        $isRuntime = $id -like "runtime.$Runtime.Microsoft.DotNet.ILCompiler/*"

        if ($target[$id].type -eq 'package' -and ($files -or $isRuntime)) {
            $packages[$id] = $assets.packageFolders.Keys |
                ForEach-Object { Join-Path $_ $assets.libraries[$id].path } |
                Where-Object { Test-Path $_ } |
                Select-Object -First 1
        }
    }
}

$mit = (Get-Content (Join-Path $root 'LICENSE') -Raw) -replace '(?s)^.*?(?=Permission is hereby granted)', ''
$line = '=' * 80
$written = [Collections.Generic.Dictionary[string, string]]::new()
$text = @("TTS Server Manager contains the packages below. The MIT License, for each one that names it:`n`n$($mit.Trim())")

foreach ($id in $packages.Keys) {
    $nuspec = [xml](Get-Content (Join-Path $packages[$id] '*.nuspec') -Raw)
    $metadata = $nuspec.package.metadata
    $files = @(Get-ChildItem $packages[$id] -File | Where-Object { $_.Name -match '^(LICEN[SC]E|NOTICE|THIRD-?PARTY-?NOTICES)' })

    if ($metadata.license.InnerText -ne 'MIT' -and -not ($files.Name -match '^LICEN[SC]E')) {
        throw "$id has the license '$($metadata.license.InnerText)' and no license file."
    }

    $text += "$line`n$id`nLicense: $($metadata.license.InnerText)`n$($metadata.copyright)`n$($metadata.projectUrl)"
    $text += $files | ForEach-Object {
        $content = (Get-Content $_ -Raw).Trim()

        if ($written.ContainsKey($content)) {
            "--- $($_.Name): the same text as for $($written[$content])"
        }
        else {
            $written[$content] = $id
            "--- $($_.Name)`n`n$content"
        }
    }
}

Set-Content -Path $OutputFile -Value ($text -join "`n`n")
Write-Host "Wrote the licenses of $($packages.Count) packages."
