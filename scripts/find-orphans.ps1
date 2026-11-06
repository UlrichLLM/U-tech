$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$projects = Get-ChildItem -Path (Join-Path $root 'src'), (Join-Path $root 'tests') -Filter '*.csproj' -Recurse -File
$sourceFiles = Get-ChildItem -Path (Join-Path $root 'src') -Filter '*.cs' -Recurse -File
$projectDirectories = @($projects | ForEach-Object { $_.Directory.FullName })
$unownedSources = @($sourceFiles | Where-Object {
    $sourcePath = $_.FullName
    -not ($projectDirectories | Where-Object { $sourcePath.StartsWith($_, [StringComparison]::OrdinalIgnoreCase) })
})
$orphanPackages = [System.Collections.Generic.List[string]]::new()
[xml]$packages = Get-Content -LiteralPath (Join-Path $root 'Directory.Packages.props')
$buildProps = Join-Path $root 'Directory.Build.props'

foreach ($package in $packages.Project.ItemGroup.PackageVersion) {
    $packageName = [string]$package.Include
    $referenced = $false
    foreach ($projectFile in @($buildProps) + @($projects | ForEach-Object { $_.FullName })) {
        [xml]$projectXml = Get-Content -LiteralPath $projectFile
        if ($projectXml.SelectSingleNode("//PackageReference[@Include='$packageName']")) {
            $referenced = $true
            break
        }
    }

    if (-not $referenced) {
        $orphanPackages.Add($packageName)
    }
}

if ($unownedSources.Count -gt 0 -or $orphanPackages.Count -gt 0) {
    $unownedSources | ForEach-Object { Write-Host "Source file without project: $($_.FullName)" }
    $orphanPackages | ForEach-Object { Write-Host "Package without reference: $_" }
    throw 'Orphan files or package references were detected.'
}

Write-Host 'No orphaned source files or packages detected.'
