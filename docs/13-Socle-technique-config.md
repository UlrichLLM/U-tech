---
title: 13 — Socle technique et configuration
tags: [u-tech, config, analyseurs, verify, msbuild]
status: draft-v1
---

# 13 — Socle technique : fichiers de configuration à créer au jalon M0

Retour : [[00-INDEX]] · Règles : [[AGENTS]] · Tests : [[08-Strategie-de-Tests]]

> [!warning] Versions de packages
> Les fichiers ci-dessous **ne contiennent volontairement aucun numéro de version de package**. L'agent exécute `dotnet add package …` ([[09-Guides-Installation]] §4), puis **fige la version réellement résolue** dans `Directory.Packages.props`. Aucune version « de mémoire ».
> Les commandes marquées *(à valider)* dépendent de la version exacte du SDK : vérifier avec `dotnet <commande> --help`.

## 1. `global.json` — SDK 10 + exécuteur de tests

```json
{
  "sdk": {
    "version": "10.0.100",
    "rollForward": "latestFeature"
  },
  "test": {
    "runner": "Microsoft.Testing.Platform"
  }
}
```

*(Le bloc `test` est requis par le SDK 10 pour les projets xUnit v3 sur Microsoft Testing Platform. Ajuster `version` au SDK réellement installé, `dotnet --list-sdks`.)*

## 2. `Directory.Build.props` — règles communes à tous les projets

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>   <!-- surchargé en net10.0-windows pour Infrastructure et net10.0-windows10.0.19041 pour Desktop (ADR-011) -->
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <AnalysisLevel>latest</AnalysisLevel>
    <AnalysisMode>Recommended</AnalysisMode>
    <Deterministic>true</Deterministic>
    <!-- IDE0005 (using inutile) n'est signalé en build que si la doc XML est générée (à valider) -->
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <NoWarn>$(NoWarn);CS1591</NoWarn>
  </PropertyGroup>

  <ItemGroup>
    <!-- API bannies : réseau, horloge système… (voir BannedSymbols.txt) -->
    <PackageReference Include="Microsoft.CodeAnalysis.BannedApiAnalyzers" PrivateAssets="all" />
    <AdditionalFiles Include="$(MSBuildThisFileDirectory)BannedSymbols.txt" />
  </ItemGroup>
</Project>
```

`UTech.Infrastructure.csproj` : `<TargetFramework>net10.0-windows</TargetFramework>` ; `UTech.Desktop.csproj` et ses tests : `<TargetFramework>net10.0-windows10.0.19041</TargetFramework>` (ADR-011) ; Desktop ajoute `<UseWPF>true</UseWPF>` et `<OutputType>WinExe</OutputType>`.

## 3. `Directory.Packages.props` — gestion centrale des versions

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    <CentralPackageTransitivePinningEnabled>true</CentralPackageTransitivePinningEnabled>
  </PropertyGroup>
  <ItemGroup>
    <!-- Une ligne par package, version figée après `dotnet add package`. Exemple de structure : -->
    <!-- <PackageVersion Include="Microsoft.EntityFrameworkCore.Sqlite" Version="__RESOLUE_PAR_DOTNET_ADD__" /> -->
  </ItemGroup>
</Project>
```

Packages attendus (à ajouter **avec ADR si absent de [[11-Decisions-Risques-Questions]]**) :

| Usage | Package | Projet |
|---|---|---|
| Données | `Microsoft.EntityFrameworkCore.Sqlite`, `Microsoft.EntityFrameworkCore.Design` (PrivateAssets) | Infrastructure |
| Hôte / DI / config | `Microsoft.Extensions.Hosting` | Desktop |
| MVVM | `CommunityToolkit.Mvvm` | Desktop |
| Logs | `Serilog.Extensions.Hosting`, `Serilog.Sinks.File` | Desktop |
| Encodages (page de codes ESC/POS) | `System.Text.Encoding.CodePages` (inclus dans le runtime .NET moderne — vérifier avant d'ajouter) | Infrastructure |
| PDF | `QuestPDF` (ADR-007) | Infrastructure |
| Analyse | `Microsoft.CodeAnalysis.BannedApiAnalyzers` | tous (via props) |
| Couverture tests MTP | `Microsoft.Testing.Extensions.CodeCoverage` | projets de tests (via props) |
| Tests | `xunit.v3.mtp-v2` (via modèle `xunit3`), `Shouldly`, `NSubstitute`, `Microsoft.Extensions.TimeProvider.Testing`, `NetArchTest.Rules` | tests |

## 4. `BannedSymbols.txt` — garanties « hors ligne » et « temps maîtrisé »

```text
T:System.Net.Http.HttpClient;Application 100% hors ligne : aucun appel réseau
T:System.Net.WebClient;Application 100% hors ligne : aucun appel réseau
T:System.Net.Sockets.TcpClient;Réseau interdit (ajouter un ADR pour l'impression réseau V2)
P:System.DateTime.Now;Utiliser IBusinessClock / TimeProvider
P:System.DateTime.UtcNow;Utiliser IBusinessClock / TimeProvider
P:System.DateTime.Today;Utiliser IBusinessClock.Today
P:System.DateTimeOffset.Now;Utiliser IBusinessClock / TimeProvider
P:System.DateTimeOffset.UtcNow;Utiliser IBusinessClock / TimeProvider
M:System.Threading.Thread.Sleep(System.Int32);Interdit : attendre via des tâches/horloge injectée
```

> [!example] Test obligatoire en M0
> Vérifier qu'écrire `var x = DateTime.Now;` **casse le build** (diagnostic `RS0030`). Si la syntaxe d'un symbole est refusée, corriger la ligne du fichier et consigner l'écart.
> Exception explicite : l'implémentation de `IBusinessClock` utilise `TimeProvider.System` (pas `DateTime.Now`), donc n'a besoin d'aucune dérogation.

## 5. `.editorconfig` — extraits **obligatoires**

```ini
root = true

[*]
charset = utf-8
end_of_line = crlf
insert_final_newline = true
indent_style = space
indent_size = 4

[*.{xaml,csproj,props,json,yml,yaml}]
indent_size = 2

[*.cs]
csharp_style_namespace_declarations = file_scoped:error
csharp_using_directive_placement = outside_namespace:error
dotnet_sort_system_directives_first = true

# Zéro code mort / zéro bruit
dotnet_diagnostic.IDE0005.severity = error   # using inutile
dotnet_diagnostic.IDE0051.severity = error   # membre privé inutilisé
dotnet_diagnostic.IDE0052.severity = error   # membre privé lu jamais
dotnet_diagnostic.IDE0060.severity = error   # paramètre inutilisé
dotnet_diagnostic.IDE0059.severity = error   # affectation inutile
dotnet_diagnostic.CA1823.severity  = error   # champ privé inutilisé
dotnet_diagnostic.IDE0161.severity = error   # namespace file-scoped

# API bannies (BannedSymbols.txt)
dotnet_diagnostic.RS0030.severity = error

# Nullabilité
dotnet_diagnostic.CS8600.severity = error
dotnet_diagnostic.CS8602.severity = error
dotnet_diagnostic.CS8603.severity = error
dotnet_diagnostic.CS8604.severity = error

# Style
csharp_style_var_for_built_in_types = false:suggestion
dotnet_style_require_accessibility_modifiers = always:error
csharp_prefer_braces = true:error
```

Les dérogations (rares) se font **ligne par ligne** avec `#pragma warning disable X // raison + ticket`, jamais par désactivation globale.

## 6. `scripts/verify.ps1` — un seul voyant VERT / ROUGE

```powershell
#requires -Version 7
$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

function Step([string]$Name, [scriptblock]$Block) {
    Write-Host "▶ $Name" -ForegroundColor Cyan
    & $Block
    if ($LASTEXITCODE -ne 0) { Write-Host "✖ ROUGE — étape échouée : $Name" -ForegroundColor Red; exit 1 }
}

# (à valider : syntaxes exactes selon le SDK — dotnet format / dotnet test --help)
Step 'Format'            { dotnet format UTech.slnx --verify-no-changes }
Step 'Build (warnings = erreurs)' { dotnet build UTech.slnx -c Release --no-incremental -warnaserror }
Step 'Tests + couverture' { dotnet test --solution UTech.slnx -c Release --no-build `
                              --coverage --coverage-output-format cobertura --results-directory TestResults }
Step 'Seuils de couverture' { pwsh -NoProfile -File scripts/check-coverage.ps1 }   # voir spécification ci-dessous
Step 'Fichiers orphelins'   { pwsh -NoProfile -File scripts/find-orphans.ps1 }     # voir spécification ci-dessous

Write-Host "✔ VERT — tout est conforme à AGENTS.md" -ForegroundColor Green
```

### Spécifications des deux scripts à écrire en M0-03

| Script | Doit faire | Échoue si |
|---|---|---|
| `check-coverage.ps1` | Lit les rapports Cobertura de `TestResults/`, calcule la couverture **par assembly** (`UTech.Domain`, `.Application`, `.Infrastructure`, `.Desktop`) | Domain < 95 % lignes · Application < 90 % · Infrastructure < 80 % · Desktop (VM) < 70 % ; **liste** aussi les classes de production à 0 % |
| `find-orphans.ps1` | Détecte : fichiers `.cs` hors compilation, dictionnaires/styles XAML jamais référencés, clés `Strings.resx` jamais utilisées, packages de `Directory.Packages.props` sans `PackageReference` | Au moins un orphelin trouvé |

Ces scripts sont **eux-mêmes testés** (jeu d'exemples) ou, a minima, documentés avec un cas de test manuel.

## 7. `.gitignore` — ajouts

```text
*.db
*.db-wal
*.db-shm
backups/
logs/
TestResults/
coverage/
artifacts/
.vs/
```

## 8. Squelette d'installateur `installer/UTech.iss` (esquisse)

```ini
[Setup]
AppName=U-tech
AppVersion=1.0.0
DefaultDirName={autopf}\U-tech
DefaultGroupName=U-tech
OutputDir=..\artifacts\installer
OutputBaseFilename=U-tech-Setup
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin

[Files]
Source: "..\artifacts\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Dirs]
Name: "{commonappdata}\U-tech\data";    Permissions: users-modify
Name: "{commonappdata}\U-tech\images";  Permissions: users-modify
Name: "{commonappdata}\U-tech\backups"; Permissions: users-modify
Name: "{commonappdata}\U-tech\logs";    Permissions: users-modify

[Icons]
Name: "{autodesktop}\U-tech"; Filename: "{app}\UTech.Desktop.exe"

; IMPORTANT : aucune section [UninstallDelete] ne doit toucher à {commonappdata}\U-tech\data
```

*(Esquisse à valider avec la documentation Inno Setup au jalon M6-05 ; la propriété `ArchitecturesInstallIn64BitMode=x64compatible` dépend de la version d'Inno Setup installée.)*

## 9. Ordre de mise en place (M0-01 → M0-04)

1. `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `BannedSymbols.txt`, `.editorconfig`, `.gitignore`.
2. Projets + références ([[09-Guides-Installation]] §4) ; `dotnet build` doit passer **sans** warning.
3. Test de fumée : écrire temporairement `DateTime.Now` → le build doit **échouer** ; supprimer la ligne.
4. `scripts/verify.ps1` + scripts annexes ; premier `verify.ps1` VERT sur une solution vide.
5. Commit `chore: socle technique` sur `main`, puis une branche par jalon.
