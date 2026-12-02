$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$publishDirectory = Join-Path $root 'artifacts\publish'
$installerDirectory = Join-Path $root 'artifacts\installer'
$project = Join-Path $root 'src\UTech.Desktop\UTech.Desktop.csproj'
$installerScript = Join-Path $root 'installer\UTech.iss'

if (Test-Path -LiteralPath $publishDirectory) {
    Remove-Item -LiteralPath $publishDirectory -Recurse -Force
}

if (Test-Path -LiteralPath $installerDirectory) {
    Remove-Item -LiteralPath $installerDirectory -Recurse -Force
}

New-Item -ItemType Directory -Path $publishDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $installerDirectory -Force | Out-Null

dotnet publish $project `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o $publishDirectory
if ($LASTEXITCODE -ne 0) {
    throw 'La publication self-contained a échoué.'
}

$isccCandidates = @(
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
)
$iscc = $isccCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $iscc) {
    Write-Warning 'Inno Setup 6 est introuvable. La publication est prête dans artifacts\publish, mais U-tech-Setup.exe n''a pas été généré.'
    exit 0
}

& $iscc $installerScript
if ($LASTEXITCODE -ne 0) {
    throw 'La compilation de l''installateur Inno Setup a échoué.'
}

Write-Host "Publication : $publishDirectory"
Write-Host "Installateur : $installerDirectory"
