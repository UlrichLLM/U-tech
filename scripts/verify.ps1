$ErrorActionPreference = 'Stop'
$dotnetPath = Join-Path $env:ProgramFiles 'dotnet'
$env:PATH = "$dotnetPath;$env:PATH"
Set-Location (Split-Path $PSScriptRoot -Parent)
$scriptHost = Get-Command pwsh -ErrorAction SilentlyContinue
if (-not $scriptHost) {
    $scriptHost = Get-Command powershell.exe -ErrorAction Stop
}
$coverageDirectory = Join-Path 'TestResults' ("verify-" + [guid]::NewGuid().ToString('N'))

function Invoke-Step([string]$Name, [scriptblock]$Command) {
    Write-Host ">> $Name" -ForegroundColor Cyan
    & $Command
    if ($LASTEXITCODE -ne 0) {
        Write-Host "ERROR - step failed: $Name" -ForegroundColor Red
        exit 1
    }
}

Invoke-Step 'Format' {
    dotnet format UTech.slnx --verify-no-changes --no-restore
}
Invoke-Step 'Build (warnings = erreurs)' {
    dotnet build UTech.slnx -c Release --no-incremental -warnaserror
}
Invoke-Step 'Tests + couverture' {
    dotnet test --solution UTech.slnx -c Release --no-build --coverage --coverage-output-format cobertura --results-directory $coverageDirectory
}
Invoke-Step 'Seuils de couverture' {
    & $scriptHost.Source -NoProfile -ExecutionPolicy Bypass -File scripts\check-coverage.ps1 -ResultsDirectory $coverageDirectory
}
Invoke-Step 'Fichiers orphelins' {
    & $scriptHost.Source -NoProfile -ExecutionPolicy Bypass -File scripts\find-orphans.ps1
}

Write-Host 'GREEN - all checks comply with AGENTS.md' -ForegroundColor Green
