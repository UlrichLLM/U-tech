---
title: 09 — Guides d'installation
tags: [u-tech, installation, winget, dotnet10, outils]
status: draft-v1
---

# 09 — Guides d'installation (poste de développement + poste boutique)

Retour : [[00-INDEX]] · Socle : [[13-Socle-technique-config]]

> [!info] Principe
> **Poste de développement** : a besoin d'Internet (NuGet, winget). **Poste boutique** : n'a **besoin de rien** d'autre que l'installateur `U-tech-Setup.exe` (runtime .NET embarqué).
> Les identifiants `winget` ci-dessous ont été vérifiés le 02/11/2026 ; si un identifiant échoue, lancer `winget search <nom>` pour retrouver le bon.

## 0. Prérequis du poste de développement

| Élément | Minimum |
|---|---|
| Windows | **Windows 11** à jour (64 bits) |
| RAM / disque | 16 Go recommandés (8 Go minimum) · 30 Go libres |
| Droits | Compte administrateur pour l'installation |
| Internet | Pour les téléchargements (≈ 6–8 Go avec Visual Studio) |

Ouvrir **Terminal** (ou PowerShell) **en administrateur** et vérifier `winget` :

```powershell
winget --version        # doit afficher une version (App Installer, inclus dans Windows 11)
```

## 1. Outils de base (une seule commande par outil)

```powershell
winget install --id Git.Git -e
winget install --id Microsoft.DotNet.SDK.10 -e
winget install --id Microsoft.PowerShell -e                 # PowerShell 7 (pwsh) pour scripts/verify.ps1
winget install --id Microsoft.WindowsTerminal -e            # facultatif
winget install --id BurntSushi.ripgrep.MSVC -e              # rg : recherche rapide (règle anti-doublon)
winget install --id Obsidian.Obsidian -e                    # lire ce vault
winget install --id DBBrowserForSQLite.DBBrowserforSQLite -e   # inspecter la base SQLite
winget install --id JRSoftware.InnoSetup -e                 # créer l'installateur
```

**Fermer puis rouvrir le terminal**, puis vérifier :

```powershell
git --version
dotnet --list-sdks          # doit lister une version 10.0.x
dotnet --info               # vérifier : « Host / SDK 10.0.x »
pwsh --version
rg --version
```

> [!note] .NET 8 / 9
> Inutile de les installer : ils sortent du support le 10/11/2026. Le projet cible **net10.0** uniquement.

## 2. IDE (écran XAML + débogage WPF)

Le **concepteur XAML WPF** n'existe que dans **Visual Studio** (pas dans VS Code).

```powershell
winget install --id Microsoft.VisualStudio.Community -e --override "--passive --wait --add Microsoft.VisualStudio.Workload.ManagedDesktop --includeRecommended"
```

- La charge de travail **« Développement .NET Desktop »** (`ManagedDesktop`) inclut WPF.
- Visual Studio 2026 embarque .NET 10 ; l'installation séparée du SDK du §1 reste utile pour la ligne de commande et les agents IA.
- Alternative légère pour l'agent IA/édition : `winget install --id Microsoft.VisualStudioCode -e` + extension **C# Dev Kit** (sans concepteur XAML).

## 3. Outils .NET globaux et modèles de projet

```powershell
dotnet tool install --global dotnet-ef                        # migrations EF Core (garder la même version majeure : 10)
dotnet tool install --global dotnet-reportgenerator-globaltool   # rapport HTML de couverture
dotnet new install xunit.v3.templates                         # modèle « xunit3 »
# Facultatif (mutation testing — vérifier la compatibilité avec xUnit v3 avant d'en faire une exigence) :
dotnet tool install --global dotnet-stryker
```

Vérifier :

```powershell
dotnet ef --version
dotnet new list xunit3
```

Mettre à jour plus tard : `dotnet tool update --global dotnet-ef`.

## 4. Créer le squelette de la solution (jalon M0)

À exécuter dans le dossier du dépôt (après `git init`) :

```powershell
dotnet new sln -n UTech                       # SDK 10 : crée UTech.slnx
dotnet new classlib -n UTech.Domain         -o src/UTech.Domain         -f net10.0
dotnet new classlib -n UTech.Application    -o src/UTech.Application    -f net10.0
dotnet new classlib -n UTech.Infrastructure -o src/UTech.Infrastructure -f net10.0
dotnet new wpf      -n UTech.Desktop        -o src/UTech.Desktop        -f net10.0
dotnet new xunit3   -n UTech.Domain.Tests         -o tests/UTech.Domain.Tests         -f net10.0
dotnet new xunit3   -n UTech.Application.Tests    -o tests/UTech.Application.Tests    -f net10.0
dotnet new xunit3   -n UTech.Infrastructure.Tests -o tests/UTech.Infrastructure.Tests -f net10.0
dotnet new xunit3   -n UTech.Desktop.Tests        -o tests/UTech.Desktop.Tests        -f net10.0
dotnet new xunit3   -n UTech.Architecture.Tests   -o tests/UTech.Architecture.Tests   -f net10.0

dotnet sln add (Get-ChildItem -Recurse -Filter *.csproj).FullName

# Références (voir règles de dépendance dans 02-Architecture)
dotnet add src/UTech.Application    reference src/UTech.Domain
dotnet add src/UTech.Infrastructure reference src/UTech.Application
dotnet add src/UTech.Desktop        reference src/UTech.Application src/UTech.Infrastructure
dotnet add tests/UTech.Domain.Tests         reference src/UTech.Domain
dotnet add tests/UTech.Application.Tests    reference src/UTech.Application
dotnet add tests/UTech.Infrastructure.Tests reference src/UTech.Infrastructure
dotnet add tests/UTech.Desktop.Tests        reference src/UTech.Desktop
dotnet add tests/UTech.Architecture.Tests   reference src/UTech.Domain src/UTech.Application src/UTech.Infrastructure src/UTech.Desktop
```

Ensuite : mettre `net10.0-windows` dans `UTech.Infrastructure`, `net10.0-windows10.0.19041` dans `UTech.Desktop` (les tests qui les référencent aussi, conformément à ADR-011), ajouter les fichiers de [[13-Socle-technique-config]] et **vérifier** :

```powershell
dotnet build -c Release
dotnet test
```

Ajout des paquets (laisser `dotnet` résoudre la version, puis la figer dans `Directory.Packages.props`) :

```powershell
dotnet add src/UTech.Infrastructure package Microsoft.EntityFrameworkCore.Sqlite
dotnet add src/UTech.Infrastructure package Microsoft.EntityFrameworkCore.Design
dotnet add src/UTech.Desktop        package Microsoft.Extensions.Hosting
dotnet add src/UTech.Desktop        package CommunityToolkit.Mvvm
dotnet add src/UTech.Desktop        package Serilog.Extensions.Hosting
dotnet add src/UTech.Desktop        package Serilog.Sinks.File
dotnet add tests/UTech.Application.Tests package Shouldly
dotnet add tests/UTech.Application.Tests package NSubstitute
dotnet add tests/UTech.Application.Tests package Microsoft.Extensions.TimeProvider.Testing
dotnet add tests/UTech.Architecture.Tests package NetArchTest.Rules
```

> [!warning] Avant tout `dotnet add package`
> Règle [[AGENTS]] §9 : vérifier **licence**, **maintenance**, compatibilité `net10.0` sur nuget.org et créer l'ADR. Ne jamais écrire un numéro de version « de mémoire ».

## 5. Git

```powershell
git config --global user.name  "Votre Nom"
git config --global user.email "vous@exemple.com"
git config --global init.defaultBranch main
git config --global core.autocrlf true
git init
```

Créer un `.gitignore` .NET (`dotnet new gitignore`) et y ajouter : `*.db`, `*.db-wal`, `*.db-shm`, `/backups/`, `/logs/`, `coverage/`, `TestResults/`.

## 6. Obsidian : ouvrir ce vault

1. Lancer Obsidian → **Ouvrir un dossier comme coffre** → choisir le dossier `docs/` du dépôt (ou `U-tech-vault`).
2. Les diagrammes **Mermaid** et les callouts `> [!note]` fonctionnent nativement.
3. Les liens `[[…]]` relient les notes ; le graphe donne la vue d'ensemble.
4. Plugin communautaire facultatif : **Dataview** (pour lister les tâches des jalons).

## 7. Inspecter la base pendant le développement

- **DB Browser for SQLite** : ouvrir `%ProgramData%\U-tech\data\utech.db` (ou la base de dev) en **lecture seule** quand l'application tourne (WAL actif).
- Contrôle d'intégrité : `PRAGMA integrity_check;` doit répondre `ok`.
- Ne **jamais** modifier la base à la main pendant qu'une transaction est en cours.

### Réinitialiser les données de test (développement seulement)

Cette opération supprime les comptes, produits, ventes et réglages de la base, ainsi que ses sauvegardes et images associées. **Ne pas l'exécuter sur le poste d'une boutique ni sur des données à conserver.** Fermer U-tech, vérifier que le poste et le chemin sont ceux du test, puis exécuter dans PowerShell et saisir exactement `RESET-UTECH-TEST-DATA` à l'invite :

```powershell
$data = Join-Path $env:ProgramData 'U-tech\data'
if (-not (Test-Path -LiteralPath $data -PathType Container)) {
    throw "Dossier de données introuvable : $data"
}
$confirmation = Read-Host "Données jetables de développement uniquement. Tapez RESET-UTECH-TEST-DATA"
if ($confirmation -cne 'RESET-UTECH-TEST-DATA') {
    throw 'Réinitialisation annulée.'
}
foreach ($file in @('utech.db', 'utech.db-wal', 'utech.db-shm')) {
    $path = Join-Path $data $file
    if (Test-Path -LiteralPath $path -PathType Leaf) {
        Remove-Item -LiteralPath $path -Force
    }
}
foreach ($directory in @('backups', 'images\products')) {
    $path = Join-Path $data $directory
    if (Test-Path -LiteralPath $path -PathType Container) {
        Get-ChildItem -LiteralPath $path -File | Remove-Item -Force
    }
}
```

Au prochain lancement, les migrations recréent la base et l'assistant de première configuration apparaît. Seuls les fichiers directs de `backups` et `images\products` sont supprimés; les autres sous-dossiers ne sont pas parcourus.
Cette procédure sert uniquement à préparer la recette manuelle d'authentification décrite dans [[05-Ecrans-et-UX]] §2.1; elle n'a pas été exécutée pendant cette tâche.

Pour une réinitialisation depuis l'application, utiliser **Paramètres → Réinitialiser l'application** et confirmer avec le mot de passe du Propriétaire. Le backup `.bak` est conservé dans `Backups`; tous les comptes (y compris le Propriétaire), les ventes, les produits et les réglages sont supprimés, puis l'assistant de première configuration réapparaît après redémarrage. Cette action est destructive et ne doit être utilisée que si l'activité doit réellement repartir de zéro. Ne pas supprimer le dossier `Backups` avant d'avoir vérifié et copié la sauvegarde à conserver.

La page Utilisateurs et ses commandes sont couvertes par `UsersPage_IsMappedAndSeparatesUserManagementFromMainWindow` et `MainWindowViewModelTests`; ces tests automatisés ne remplacent pas la recette visuelle Windows, qui reste à effectuer lors de la revue finale M5-UX.

## 8. Construire l'installateur (poste de développement)

```powershell
# 1. Publier l'application avec le runtime embarqué (pas de trimming avec WPF)
dotnet publish src/UTech.Desktop -c Release -r win-x64 --self-contained true -o artifacts/publish

# 2. Compiler l'installateur Inno Setup (script installer/UTech.iss)
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\UTech.iss
# → artifacts/installer/U-tech-Setup.exe
```

Le script `UTech.iss` doit : installer dans `Program Files\U-tech`, créer `%ProgramData%\U-tech\{data,images,backups,logs}` avec droits **Modification** pour le groupe *Utilisateurs*, créer le raccourci Bureau, ne **jamais** supprimer `data\` à la désinstallation, afficher la version.

**Premier lancement sur un PC boutique** :
1. Copier `U-tech-Setup.exe` par clé USB (aucune connexion requise).
2. Si Windows SmartScreen affiche « Windows a protégé votre ordinateur » (installateur non signé) → **Informations complémentaires → Exécuter quand même**. (Une signature de code supprime l'avertissement mais est payante : optionnelle.)
3. Lancer U-tech → assistant de première exécution (création du Propriétaire).
4. **Test hors ligne** : désactiver le Wi-Fi, relancer, vendre un article.

## 9. Imprimante thermique 80 mm (quand elle sera achetée)

1. Brancher en **USB** et allumer. Installer le **pilote Windows 11** du fabricant (site officiel du constructeur) — sinon Windows crée parfois une imprimante « Générique / Texte seul » : à éviter.
2. **Paramètres → Bluetooth et appareils → Imprimantes et scanners** : vérifier la présence de l'imprimante, noter son **nom exact**.
3. Dans U-tech → Paramètres → Imprimante : sélectionner ce nom, largeur **42** colonnes (essayer 48 si la police A le permet), page de codes **PC858** (ou 850 / 1252).
4. Cliquer **Page de test** : vérifier `é è à ç ù ô œ`, l'alignement à droite des montants, le code-barres EAN-13 et la **coupe** du papier.
5. Si les accents sont faux → changer la page de codes. Si le texte déborde → réduire à 42 colonnes.
6. Papier : thermique **80 mm**, face sensible vers l'extérieur ; conserver à l'abri de la chaleur.
7. Recommandé : brancher **PC + imprimante sur un onduleur** (coupures de courant).

**Checklist matériel (à cocher à l'achat)** :
- [ ] Page de test OK · [ ] Accents OK · [ ] Coupe OK · [ ] Ticket standard OK · [ ] Ticket 20 lignes OK
- [ ] Bordereau de remise OK · [ ] (option) tiroir-caisse s'ouvre · [ ] Imprimante éteinte → message clair, vente conservée

## 10. Donner le contexte à l'agent IA

1. Placer ce vault dans `docs/` du dépôt ; copier `AGENTS.md` à la racine.
2. Lancer l'agent **depuis la racine du dépôt** (il lit `AGENTS.md`).
3. Première consigne : *« Exécute le jalon M0 de `docs/10-Roadmap-et-Backlog.md`. Respecte `AGENTS.md`. Termine par le rapport du §13. »*
4. Après chaque jalon : lancer `pwsh scripts/verify.ps1` **vous-même** et relire le diff avant fusion.

## 11. Dépannage rapide

| Symptôme | Cause probable | Solution |
|---|---|---|
| `dotnet` introuvable | Terminal ouvert avant l'installation | Fermer/rouvrir le terminal ; vérifier le `PATH` |
| `dotnet test` « no tests found » avec xUnit v3 | `global.json` sans `"test": {"runner": "Microsoft.Testing.Platform"}` | Ajouter l'entrée ([[13-Socle-technique-config]]) |
| Erreur « SQLite cannot order by expressions of type 'decimal' » | Un montant est en `decimal` | Utiliser `long`/`Money` ([[03-Modele-de-donnees]] §3) |
| Titre/navigation visibles, contenu d'une page WPF vide | `UserControl` XAML sans constructeur qui appelle `InitializeComponent()` | Ajouter le code-behind d'initialisation et un test de rendu WPF réel; fermer puis relancer l'application compilée |
| Concepteur XAML indisponible | Visual Studio sans charge de travail `ManagedDesktop` | Visual Studio Installer → Modifier → .NET Desktop |
| Accents faux sur le ticket | Mauvaise page de codes | Paramètres imprimante → PC858/850/1252 |
| `database is locked` | Outil externe ouvert en écriture | Fermer DB Browser ; `busy_timeout` actif |
| SmartScreen bloque l'installateur | Fichier non signé | « Exécuter quand même » ou signature de code |
