---
title: 02 — Architecture
tags: [u-tech, architecture, wpf, dotnet10, sqlite, efcore]
status: draft-v1
---

# 02 — Architecture

Retour : [[00-INDEX]] · Données : [[03-Modele-de-donnees]] · Règles agent : [[AGENTS]]

## 1. Stack retenue

| Couche | Choix | Remarque |
|---|---|---|
| Runtime / SDK | **.NET 10 (LTS)** | .NET 8 et 9 sortent du support le **10/11/2026** (ADR-001) |
| UI | **WPF** + thème **Fluent natif** (`ThemeMode="System"`) | Pas de bibliothèque UI tierce au départ (ADR-002) |
| MVVM | CommunityToolkit.Mvvm | Générateurs de code `[ObservableProperty]`, `[RelayCommand]` |
| Composition | `Microsoft.Extensions.Hosting` (DI, config, logging) | Hôte générique dans `App.xaml.cs` |
| Données | **SQLite** via **EF Core 10** (`Microsoft.EntityFrameworkCore.Sqlite`) | Migrations EF, base unique locale |
| Logs | Serilog (sink fichier, rotation) | Local uniquement |
| PDF (facture A4) | QuestPDF Community (ADR-007) | Alternative : PDFsharp (MIT) |
| Ticket 80 mm | Émetteur ESC/POS maison + envoi RAW au spooler Windows | ADR-008 |
| Images produit | API WPF native (`BitmapDecoder`/`JpegBitmapEncoder`) | Redimensionnement sans dépendance |
| Graphiques | LiveCharts2 WPF (`LiveChartsCore.SkiaSharpView.WPF`), séries liées aux données MVVM | ADR-011 |
| Icônes | Police **Segoe Fluent Icons** (incluse dans Windows 11) | Zéro ressource distante |
| Tests | xUnit v3, Shouldly, NSubstitute, NetArchTest | [[08-Strategie-de-Tests]] |
| Installateur | `dotnet publish` self-contained + **Inno Setup** | ADR-009 |

> [!note] WPF vs WinUI 3
> WPF reste maintenu (thème Fluent ajouté en .NET 9, complété en .NET 10) mais n'évolue plus beaucoup. Pour une application de gestion **hors ligne, Windows uniquement**, c'est un choix pragmatique : impression, DataGrid, PDF, très large base de connaissances. WinUI 3 n'apporterait ici ni gain fonctionnel ni simplicité de packaging.

## 2. Vue d'ensemble

```mermaid
flowchart LR
  subgraph Desktop[UTech.Desktop - WPF]
    V[Views XAML] --> VM[ViewModels]
  end
  subgraph App[UTech.Application]
    UC[Cas d'usage]
    P[(Ports : interfaces)]
  end
  subgraph Dom[UTech.Domain]
    E[Entités / Money / Sku / Règles]
  end
  subgraph Infra[UTech.Infrastructure]
    EF[EF Core + SQLite]
    PR[Impression ESC/POS + PDF]
    BK[Sauvegarde / Hachage / Images]
  end
  VM --> UC
  UC --> E
  UC --> P
  EF -. implémente .-> P
  PR -. implémente .-> P
  BK -. implémente .-> P
  Desktop --> Infra
```

## 3. Structure de la solution

```text
U-tech/
├─ AGENTS.md                      ← règles agent (copie de la note AGENTS)
├─ UTech.slnx                     ← format de solution par défaut du SDK .NET 10
├─ global.json  Directory.Build.props  Directory.Packages.props
├─ .editorconfig  BannedSymbols.txt  .gitignore
├─ docs/                          ← ce vault (00-INDEX … 13) + CODE-REGISTRY.md
├─ scripts/
│  ├─ verify.ps1                  ← format + build + tests + couverture
│  └─ publish.ps1                 ← publish self-contained + Inno Setup
├─ installer/UTech.iss            ← script Inno Setup
├─ src/
│  ├─ UTech.Domain/               ← net10.0 · 0 dépendance
│  │   ├─ Common/                 (Money, Result, Error, Entity base)
│  │   ├─ Catalog/                (Product, ProductVariant, Category, SizeScale, Size, Color, Sku, InternalBarcode)
│  │   ├─ Inventory/              (StockMovement, StockMovementType)
│  │   ├─ Sales/                  (Sale, SaleLine, Payment, PaymentMethod, SaleCancellation)
│  │   ├─ Cash/                   (CashSession, CashMovement, CashRemittance, CashDueCalculator)
│  │   ├─ Identity/               (User, Role, Permissions)
│  │   └─ Settings/               (ShopSettings)
│  ├─ UTech.Application/          ← net10.0 · réf. Domain
│  │   ├─ Abstractions/           (ports : IUnitOfWork, IClock, IPasswordHasher, IReceiptPrinter, IBackupService, IAuthorizationService, IScanInput…)
│  │   ├─ Features/               (un dossier par fonctionnalité : Auth, Catalog, Inventory, Sales, Cash, Reports, Settings)
│  │   │    └─ Sales/CompleteSale/ (CompleteSaleCommand, Handler, Validator, Result)
│  │   └─ Printing/               (ReceiptDocument + builders — indépendant du matériel)
│  ├─ UTech.Infrastructure/       ← net10.0-windows · réf. Application
│  │   ├─ Persistence/            (UTechDbContext, Configurations/, Migrations/, Seeds/, SqliteConnectionInterceptor)
│  │   ├─ Printing/               (EscPosRenderer, RawSpoolerTransport, MemoryReceiptPrinter, QuestPdfInvoiceRenderer)
│  │   ├─ Security/               (Pbkdf2PasswordHasher)
│  │   ├─ Backup/                 (SqliteBackupService)
│  │   └─ Imaging/                (ProductImageStore)
│  └─ UTech.Desktop/              ← net10.0-windows10.0.19041 · WinExe · réf. Application + Infrastructure
│      ├─ App.xaml(.cs)           (Host, DI, ThemeMode, instance unique, gestionnaire d'exceptions global)
│      ├─ Resources/              (Strings.resx, Styles/, Converters/)
│      ├─ Shell/                  (MainWindow, navigation, verrouillage)
│      └─ Features/               (miroir de Application : Sales/ (POS), Catalog/, Inventory/, Cash/, Dashboard/, Settings/, Auth/)
└─ tests/
   ├─ UTech.Domain.Tests/  UTech.Application.Tests/  UTech.Infrastructure.Tests/
   ├─ UTech.Desktop.Tests/        (ViewModels, converters)
   └─ UTech.Architecture.Tests/   (NetArchTest : couches, API bannies, nommage)
```

> [!note] État implémenté (2026-11-25)
> Les agrégats de vente, caisse et référentiels (`SaleRecord`, `CashSessionRecord`, `Category`, `Size`, `Color`, `ShopSettings`, etc.) sont aujourd'hui des entités de persistance dans `UTech.Infrastructure/Persistence/Entities`; le Domain porte les objets-valeurs et calculs purs (`Money`, `Sku`, `CashDueCalculator`, `CartDiscountCalculator`, `Permissions`). L'atomicité est portée par les stores d'infrastructure (`ISalesStore`, `IInventoryStore`, etc.) et non par un `IUnitOfWork` générique. Cette variante est assumée tant qu'aucun ADR ne demande de déplacer ces agrégats dans le Domain.

> [!tip] Cas d'usage = classes simples
> Pas de médiateur. Chaque cas d'usage est une classe `XxxHandler` avec `ExecuteAsync(command, ct)` injectée dans le ViewModel (ADR-005). Facile à trouver, à tester, à supprimer.

## 4. Règles de dépendance (vérifiées par tests)

| De → vers | Domain | Application | Infrastructure | Desktop |
|---|:---:|:---:|:---:|:---:|
| **Domain** | — | ❌ | ❌ | ❌ |
| **Application** | ✅ | — | ❌ | ❌ |
| **Infrastructure** | ✅ | ✅ | — | ❌ |
| **Desktop** | ✅ | ✅ | ✅ (composition seulement) | — |

Autres règles d'architecture : aucune référence à `System.Windows` hors `Desktop` ; aucune référence à `Microsoft.EntityFrameworkCore` hors `Infrastructure` ; classes de cas d'usage suffixées `Handler` ; ViewModels suffixés `ViewModel`.

## 5. Contrats clés (squelettes — pas d'implémentation)

```csharp
namespace UTech.Application.Abstractions;

public interface IUnitOfWork
{
    Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken ct);
}

public interface IBusinessClock               // enveloppe TimeProvider + fuseau Indian/Antananarivo
{
    DateTime UtcNow { get; }
    DateOnly Today { get; }                   // BusinessDate du jour
    DateOnly ToBusinessDate(DateTime utc);
}

public interface INumberSequence              // sans trou, dans la transaction appelante
{
    Task<string> NextTicketNumberAsync(CancellationToken ct);   // T-2026-000123
    Task<string> NextInvoiceNumberAsync(CancellationToken ct);  // F-2026-000045
}

public interface ICurrentUser { UserId Id { get; } Role Role { get; } }

public interface IAuthorizationService
{
    Result Ensure(Permission permission);     // Failure(Errors.Forbidden) sinon
}

public interface IPasswordHasher
{
    PasswordHash Hash(string password);
    bool Verify(string password, PasswordHash hash);
}

public interface IReceiptPrinter              // impl. : EscPos/spooler, Memory (tests), Pdf (secours)
{
    Task<Result> PrintAsync(ReceiptDocument document, CancellationToken ct);
    Task<Result> OpenCashDrawerAsync(CancellationToken ct);
}

public interface IBackupService
{
    Task<Result<BackupInfo>> CreateAsync(BackupReason reason, CancellationToken ct);
    Task<Result> RestoreAsync(string backupPath, CancellationToken ct);
}

public interface IScanInput { IObservable<string> Scans { get; } }          // V2
public interface IFiscalReporter { Task ReportAsync(SaleId id, CancellationToken ct); } // V2
```

## 6. Flux « Valider une vente » (atomique)

```mermaid
sequenceDiagram
  participant VM as POS ViewModel
  participant H as CompleteSaleHandler
  participant A as IAuthorizationService
  participant U as IUnitOfWork
  participant DB as SQLite (1 transaction)
  participant P as IReceiptPrinter
  VM->>H: ExecuteAsync(CompleteSaleCommand)
  H->>A: Ensure(Sell)
  H->>H: Valider panier, remise, paiements (Domain)
  H->>U: ExecuteInTransactionAsync
  U->>DB: BEGIN
  H->>DB: Numéro de ticket (séquence)
  H->>DB: Vérifier stock + créer Sale/Lines/Payments
  H->>DB: StockMovement(Sale) par ligne + MAJ quantité
  H->>DB: AuditLog
  U->>DB: COMMIT
  H-->>VM: Result<SaleReceipt>
  VM->>P: PrintAsync(ReceiptDocument)  %% hors transaction
  Note over VM,P: Échec d'impression ≠ échec de vente : message + bouton « Réimprimer »
```

**Règle :** l'impression a lieu **après** le `COMMIT`. Une imprimante en panne ne doit jamais empêcher ni annuler une vente.

## 7. SQLite : configuration impérative

Appliquée à **chaque ouverture de connexion** (intercepteur EF, testé) :

```sql
PRAGMA journal_mode = WAL;      -- lectures pendant écriture, meilleure résilience
PRAGMA synchronous  = FULL;     -- durabilité maximale en cas de coupure de courant
PRAGMA foreign_keys = ON;       -- intégrité référentielle
PRAGMA busy_timeout = 5000;     -- attente si verrou
```

- Une seule instance de l'application (Mutex nommé) ; message clair si une 2ᵉ est lancée.
- Toute opération multi-tables = **une transaction**.
- Un **test d'intégration** vérifie que les 4 PRAGMA sont actifs et qu'une transaction interrompue ne laisse aucune ligne partielle.
- `decimal` banni dans le schéma (voir [[03-Modele-de-donnees]] §3).

## 8. Fichiers de l'application et sauvegarde

| Élément | Emplacement par défaut | Note |
|---|---|---|
| Base | `%ProgramData%\U-tech\data\utech.db` | Dossier créé par l'installateur avec droits « Utilisateurs : modification » (ADR-012) |
| Images produits | `%ProgramData%\U-tech\images\` | Chemin **relatif** stocké en base, miniatures 256 px |
| Sauvegardes | `%ProgramData%\U-tech\data\backups\` + copie sur support amovible prêt si détecté | Fichier SQLite `.db` horodaté |
| Logs | `%ProgramData%\U-tech\logs\` | Rotation 30 jours |

**Sauvegarde** : API de sauvegarde en ligne de SQLite (`SqliteConnection.BackupDatabase`), jamais une copie brute du fichier ouvert.
Déclencheurs : à la clôture de caisse, au démarrage si la dernière sauvegarde applicative date de plus de 24 h, **avant chaque migration**, bouton manuel dans Paramètres. Les sauvegardes applicatives sont copiées vers chaque support amovible prêt détecté sous `U-tech/backups`; les snapshots pré-migration restent séparés. Rétention des sauvegardes applicatives : 30 plus récentes et une par mois, localement et sur chaque support amovible. **Restauration** : assistant Propriétaire, sauvegarde de sécurité de l'état courant avant remplacement, redémarrage forcé.

**Migrations** : au démarrage, `SqliteMigrationCoordinator` crée une sauvegarde SQLite dans `data/backups` avant toute migration en attente ; en cas d'échec, il restaure cette sauvegarde et laisse l'erreur remonter au gestionnaire de démarrage. Une base neuve et une base sans migration en attente ne génèrent pas de snapshot pré-migration. La sauvegarde manuelle/quotidienne et sa rétention relèvent de M6-01; `integrity_check` et l'assistant de restauration restent au périmètre M6-02.

## 9. Hors ligne : garanties vérifiables

- `BannedSymbols.txt` interdit `HttpClient`/`WebClient` ([[13-Socle-technique-config]]).
- Aucune police, icône, script ou image distante ; XAML sans `pack://` externe.
- Pas de vérification de licence/mise à jour/télémétrie.
- Test de recette M6 : **Wi-Fi coupé**, toutes les fonctions MVP utilisables.
- Mise à jour = nouvel installateur copié par USB ; l'installateur ne touche jamais à `%ProgramData%\U-tech\data`.

## 10. Gestion d'erreurs, logs, i18n, thème

- Gestionnaires globaux (`DispatcherUnhandledException`, `TaskScheduler.UnobservedTaskException`) : journalisent, affichent un message en français sans détail technique, proposent « sauvegarder et fermer ».
- Erreurs métier = `Result`/`Error` avec **code stable** (`Stock.Insufficient`, `Auth.Forbidden`…) mappé vers un libellé `Strings.resx`.
- Serilog structuré ; jamais de mot de passe ni de contenu de ticket complet dans les logs.
- Culture `fr-FR` ; montants « 25 000 Ar » (espace insécable) via un seul formateur ; dates `dd/MM/yyyy`.
- `ThemeMode="System"` ; styles partagés dans `Resources/Styles` ; **pas** de couleur codée en dur dans les vues.

## 11. Performance

- Lecture : `AsNoTracking`, projections vers DTO, pagination, index sur `Sku`, `Barcode`, `Name`, `BusinessDate`, `SoldByUserId`.
- Listes : `VirtualizingStackPanel` / `DataGrid` virtualisé ; recherche produit avec délai (debounce 200 ms).
- Dashboard : agrégations SQL (`SUM` sur colonnes `long` — possible précisément parce que l'argent n'est pas en `decimal`).
- Images : miniatures pré-générées ; chargement asynchrone et mis en cache.

## 12. Packaging

- `dotnet publish -c Release -r win-x64 --self-contained true` (le PC cible n'a pas besoin d'installer .NET). **Pas de trimming** (non supporté pour WPF). ReadyToRun optionnel pour accélérer le démarrage.
- Installateur Inno Setup : raccourci bureau, droits sur `%ProgramData%\U-tech`, désinstallation **sans** supprimer les données.
- Le SmartScreen peut avertir si l'installateur n'est pas signé : documenté dans [[09-Guides-Installation]].
