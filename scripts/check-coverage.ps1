param([string]$ResultsDirectory = 'TestResults')

$ErrorActionPreference = 'Stop'
$coverageFiles = Get-ChildItem -LiteralPath $ResultsDirectory -Filter '*.cobertura.xml' -Recurse -File
if (-not $coverageFiles) {
    throw 'No Cobertura reports found.'
}

$thresholds = @{
    'UTech.Domain' = @{ Lines = 0.95; Branches = 0.85 }
    'UTech.Application' = @{ Lines = 0.90; Branches = 0.80 }
    'UTech.Infrastructure' = @{ Lines = 0.80; Branches = $null }
    'UTech.Desktop' = @{ Lines = 0.70; Branches = $null }
}
$lines = @{}
$branches = @{}
$classes = @{}

foreach ($file in $coverageFiles) {
    [xml]$report = Get-Content -LiteralPath $file.FullName
    foreach ($assembly in $report.SelectNodes('//package')) {
        $assemblyName = [string]$assembly.name
        if (-not $thresholds.ContainsKey($assemblyName)) {
            continue
        }

        foreach ($class in $assembly.SelectNodes('./classes/class')) {
            $className = [string]$class.name
            if ($className -match '\.<|UTechDbContextModelSnapshot') {
                continue
            }
            if ($assemblyName -eq 'UTech.Desktop' -and $className -notmatch 'ViewModel|\.Converters\.|Resources\.Strings') {
                continue
            }

            $classKey = "$assemblyName|$($class.filename)|$className"
            if (-not $classes.ContainsKey($classKey)) {
                $classes[$classKey] = @{ Name = "$assemblyName.$className"; Hits = 0 }
            }

            foreach ($line in $class.SelectNodes('./lines/line')) {
                $lineKey = "$assemblyName|$($class.filename)|$($line.number)"
                $hits = [int]$line.hits
                if (-not $lines.ContainsKey($lineKey) -or $hits -gt $lines[$lineKey]) {
                    $lines[$lineKey] = $hits
                }

                if ($hits -gt $classes[$classKey].Hits) {
                    $classes[$classKey].Hits = $hits
                }

                foreach ($condition in $line.SelectNodes('./conditions/condition')) {
                    $branchKey = "$assemblyName|$($class.filename)|$($line.number)|$($condition.number)"
                    $isCovered = [string]$condition.coverage -match '^[1-9]'
                    if (-not $branches.ContainsKey($branchKey) -or $isCovered) {
                        $branches[$branchKey] = $isCovered
                    }
                }
            }
        }
    }
}

$failed = $false
foreach ($assemblyName in $thresholds.Keys) {
    $assemblyLines = @($lines.GetEnumerator() | Where-Object { $_.Key.StartsWith("$assemblyName|") })
    if ($assemblyName -eq 'UTech.Desktop' -and $assemblyLines.Count -eq 0) {
        Write-Host "$assemblyName : no ViewModel or converter code exists at this milestone."
        continue
    }
    if ($assemblyLines.Count -eq 0) {
        Write-Host "$assemblyName : rapport de couverture manquant" -ForegroundColor Red
        $failed = $true
        continue
    }

    $coveredLines = @($assemblyLines | Where-Object { $_.Value -gt 0 }).Count
    $lineRate = $coveredLines / $assemblyLines.Count
    $linePercent = '{0:P1}' -f $lineRate
    $lineThreshold = '{0:P0}' -f $thresholds[$assemblyName].Lines
    Write-Host "$assemblyName : lines $linePercent (minimum $lineThreshold)"
    if ($lineRate -lt $thresholds[$assemblyName].Lines) {
        $failed = $true
    }

    if ($null -ne $thresholds[$assemblyName].Branches) {
        $assemblyBranches = @($branches.GetEnumerator() | Where-Object { $_.Key.StartsWith("$assemblyName|") })
        if ($assemblyBranches.Count -eq 0) {
            Write-Host "$assemblyName : no covered branches in reports" -ForegroundColor Red
            $failed = $true
            continue
        }

        $coveredBranches = @($assemblyBranches | Where-Object { $_.Value }).Count
        $branchRate = $coveredBranches / $assemblyBranches.Count
        $branchPercent = '{0:P1}' -f $branchRate
        $branchThreshold = '{0:P0}' -f $thresholds[$assemblyName].Branches
        Write-Host "$assemblyName : branches $branchPercent (minimum $branchThreshold)"
        if ($branchRate -lt $thresholds[$assemblyName].Branches) {
            $failed = $true
        }
    }
}

$zeroCoverageClasses = @($classes.Values | Where-Object { $_.Hits -eq 0 } | ForEach-Object { $_.Name } | Sort-Object -Unique)
if ($zeroCoverageClasses.Count -gt 0) {
    Write-Host 'Production classes at 0%:' -ForegroundColor Yellow
    $zeroCoverageClasses | ForEach-Object { Write-Host "  $_" }
}

if ($failed) {
    throw 'Minimum coverage thresholds are not met.'
}
