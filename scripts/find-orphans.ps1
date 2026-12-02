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

$textFiles = Get-ChildItem -Path (Join-Path $root 'src'), (Join-Path $root 'tests') -Recurse -File -Include '*.cs', '*.xaml', '*.resx' |
    Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }
$allText = ($textFiles | ForEach-Object { [System.IO.File]::ReadAllText($_.FullName) }) -join "`n"
$orphanResources = [System.Collections.Generic.List[string]]::new()

function Test-ResourceReference {
    param([string]$ResourceName)

    $escaped = [regex]::Escape($ResourceName)
    $pattern = "(?<![A-Za-z0-9_.])$escaped(?![A-Za-z0-9_.])"
    return ([regex]::Matches($allText, $pattern).Count -gt 1)
}

$xamlFiles = Get-ChildItem -Path (Join-Path $root 'src\UTech.Desktop') -Filter '*.xaml' -Recurse -File |
    Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }
foreach ($xamlFile in $xamlFiles) {
    $xamlText = [System.IO.File]::ReadAllText($xamlFile.FullName)
    foreach ($match in [regex]::Matches($xamlText, 'x:Key="([^"]+)"')) {
        $key = $match.Groups[1].Value
        if ($key -match '^(Light|Dark)\.') {
            continue
        }

        if (-not (Test-ResourceReference -ResourceName $key)) {
            $orphanResources.Add("XAML resource without reference: $key ($($xamlFile.Name))")
        }
    }
}

$resxFiles = Get-ChildItem -Path (Join-Path $root 'src') -Filter '*.resx' -Recurse -File |
    Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }
foreach ($resxFile in $resxFiles) {
    [xml]$resx = Get-Content -LiteralPath $resxFile.FullName
    foreach ($data in $resx.root.data) {
        $name = [string]$data.name
        if (-not (Test-ResourceReference -ResourceName $name)) {
            $orphanResources.Add("Resource key without reference: $name ($($resxFile.Name))")
        }
    }
}

if ($unownedSources.Count -gt 0 -or $orphanPackages.Count -gt 0 -or $orphanResources.Count -gt 0) {
    $unownedSources | ForEach-Object { Write-Host "Source file without project: $($_.FullName)" }
    $orphanPackages | ForEach-Object { Write-Host "Package without reference: $_" }
    $orphanResources | ForEach-Object { Write-Host $_ }
    throw 'Orphan files, package references or resources were detected.'
}

Write-Host 'No orphaned source files, packages or resources detected.'
