---
title: 08 — Stratégie de tests
tags: [u-tech, tests, tdd, xunit, qualite]
status: draft-v1
---

# 08 — Stratégie de tests

Retour : [[00-INDEX]] · Règles : [[AGENTS]] §3–4 · Config : [[13-Socle-technique-config]]

**Objectif** : un fonctionnement garanti, sans bug connu et **sans code mort**. Chaque règle `BR-xx` de [[04-Regles-Metier]] est traçable à au moins un test.

## 1. Pyramide

```text
            ▲  Recette manuelle (checklist M6, imprimante réelle)
           ╱ ╲
          ╱UI ╲   ViewModels + quelques tests UI de fumée (V2 : FlaUI)
         ╱─────╲
        ╱Intégr.╲  SQLite réel, EF Core, transactions, migrations, sauvegarde, ESC/POS, PDF
       ╱─────────╲
      ╱ Unitaires ╲ Domain + Application : règles, calculs, validations, droits
     ╱─────────────╲
    ╱ Architecture  ╲ couches, API bannies, conventions (NetArchTest)
```

## 2. Outils

| Besoin | Outil | Remarque |
|---|---|---|
| Framework | **xUnit v3** (`dotnet new xunit3`) | S'exécute sur *Microsoft Testing Platform* ; `global.json` doit contenir `"test": {"runner": "Microsoft.Testing.Platform"}` avec le SDK 10 |
| Assertions | **Shouldly** | FluentAssertions ≥ 8 est payant (ADR-006) |
| Doubles | **NSubstitute** | Pour les ports (`IReceiptPrinter`, `IBusinessClock`…) ; **jamais** pour `DbContext` |
| Temps | `FakeTimeProvider` (`Microsoft.Extensions.TimeProvider.Testing`) | Aucune dépendance à l'horloge réelle |
| Architecture | **NetArchTest.Rules** | Dépendances de couches, interdits |
| Couverture | Extension de couverture de Microsoft Testing Platform (`dotnet test --coverage`) + ReportGenerator | Vérifier la syntaxe exacte avec `dotnet test --help` ; format Cobertura |
| Mutation (qualité des tests) | Stryker.NET — **à valider** avec xUnit v3 / MTP ; sinon passage ponctuel avant chaque jalon | Cible : score ≥ 70 % sur Domain + Application |
| Golden files | Comparaison de fichiers maison (ou *Verify*) | Tickets, octets ESC/POS, texte PDF |

### Lancer un test ciblé avec xUnit v3 / MTP

`dotnet test --help` confirme le runner Microsoft.Testing.Platform et ses options générales. Le ciblage xUnit v3 (`-method` ou `-class`) se transmet directement au binaire de test après compilation :

```powershell
dotnet tests\UTech.Application.Tests\bin\Release\net10.0\UTech.Application.Tests.dll -method "UTech.Application.Tests.Printing.PrintSaleReceiptHandlerTests.Execute_WhenPrinterIsNotConfigured_ReturnsSettingsMessageAndTextPreview"
dotnet tests\UTech.Infrastructure.Tests\bin\Release\net10.0-windows\UTech.Infrastructure.Tests.dll -class "UTech.Infrastructure.Tests.Printing.RawSpoolerTransportTests"
```

Les sélecteurs ne sont pas des options de `dotnet test --project`; `-method` lance une méthode exacte et `-class` une classe entière. Ce sont les commandes utilisées pour observer les échecs TDD puis vérifier les correctifs.

## 3. Seuils (échec de `verify.ps1` en dessous)

| Projet | Lignes | Branches |
|---|:---:|:---:|
| UTech.Domain | ≥ 95 % | ≥ 85 % |
| UTech.Application | ≥ 90 % | ≥ 80 % |
| UTech.Infrastructure | ≥ 80 % | — |
| UTech.Desktop (ViewModels/converters seulement) | ≥ 70 % | — |
| Tout code de production à **0 %** | **interdit** sans justification écrite (candidat à suppression) | |

## 4. Conventions

- Projet de test par projet de prod : `UTech.X.Tests`, même arborescence de dossiers.
- Nom : `Methode_Scenario_ResultatAttendu` — ex. `Complete_WhenStockInsufficient_ReturnsStockError`.
- Structure **Arrange / Act / Assert** visible ; **une** intention par test ; pas de logique conditionnelle dans un test.
- **Builders** : `ProductBuilder`, `SaleBuilder`, `CashSessionBuilder` dans `tests/Shared/` (un seul exemplaire — [[AGENTS]] §2). Valeurs par défaut valides, surcharge fluide.
- Tests paramétrés (`[Theory]`) pour les tableaux de cas (arrondis, remises, caisse).
- Pas d'accès au réseau, au disque réel hors dossier temporaire, ni à l'imprimante.
- Chaque bug corrigé = **test rouge d'abord** (nom du test cite le ticket : `Bug_M2_07_…`).
- Un test instable est **corrigé ou supprimé** le jour même, jamais ignoré.

## 5. Tests d'intégration : base SQLite réelle

```csharp
// tests/UTech.Infrastructure.Tests/Support/SqliteTestDatabase.cs (squelette)
public sealed class SqliteTestDatabase : IAsyncLifetime
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"utech-test-{Guid.NewGuid():N}.db");
    public UTechDbContext CreateContext() { /* mêmes options + intercepteur PRAGMA que la prod */ }

    public async ValueTask InitializeAsync()
    {
        await using var ctx = CreateContext();
        await ctx.Database.MigrateAsync();            // les vraies migrations
    }

    public ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_path); File.Delete(_path + "-wal"); File.Delete(_path + "-shm");
        return ValueTask.CompletedTask;
    }
}
```

- Une base **par classe de tests** (fixture partagée) ; nettoyage par transaction annulée ou recréation.
- On applique les **vraies migrations** (pas `EnsureCreated`) : on teste aussi le schéma.
- Le même intercepteur de PRAGMA que la production est utilisé.

## 6. Catalogue de tests obligatoires (par domaine)

### Domain / Application (unitaires)
- `Money` : addition, multiplication, `ApplyPercent` (arrondi half-up, cas limites 0 / 1 Ar / très grands), formatage « 25 000 Ar », refus des valeurs négatives là où interdit.
- `InternalBarcode` : vecteurs `200000000012 → 2000000000121` et `400638133393 → 4006381333931`, clé 0, entrées invalides.
- `Sku` : composition, caractères interdits, immuabilité, unicité (cas Application).
- `ProductVariant.Create` : refus d'une taille hors référentiel de la catégorie.
- `CashDueCalculator` : exemple chiffré de [[04-Regles-Metier]] §5.2 + variantes (paiement mixte, rendu de monnaie, sortie de caisse, annulation, écart positif/négatif, aucun mouvement).
- `ReportingPeriodCalculator` : dates inclusives des périodes jour, semaine ISO (lundi→dimanche), mois, année et libre ; bornes de semaine, changement d'année, février bissextile et plages libres invalides.
- `SalesPerformanceCalculator` / `GetSalesPerformanceHandler` : CA validé, comparaison en Ariary et pourcentage, moyenne half-up, CA précédent nul, permissions et période précédente contiguë de même durée.
- `GetTopSellingProductsHandler` / `EfSalesReportStore` : classement par quantité puis CA ou par CA puis quantité, filtres catégorie/genre/période, ventes annulées exclues et regroupement par variante.
- `CompleteSaleHandler` : succès, stock insuffisant, produit inactif, caisse fermée, remise au-delà du plafond vendeur, paiement ≠ total, référence mobile money manquante.
- **Permissions** : pour **chaque** cas d'usage, un test « Vendeur refusé » et « Propriétaire autorisé » (table de vérité de [[01-Vision-et-Perimetre]] §4, test paramétré).
- `CancelSaleHandler` : Vendeur refusé, motif obligatoire, double annulation refusée, remise en stock, session clôturée (BR-35).
- `AmountToWordsFr` : 0, 1, 21, 71, 80, 91, 100, 1 000, 109 250, 2 000 000 (règles du français).
- `ReceiptDocumentBuilder` : lignes longues, remises, paiements mixtes.

### Infrastructure (intégration)
- PRAGMA actifs (WAL, synchronous FULL, foreign_keys, busy_timeout).
- **Vente atomique** : exception injectée après l'écriture des lignes → rollback complet (aucune `Sale`, `StockMovement` ni numéro orphelin).
- **Concurrence** : deux `CompleteSale` parallèles sur la dernière unité → une seule réussit.
- **Invariant stock** : `QuantityOnHand == Σ QuantityDelta` après une séquence aléatoire (graine fixe) de ventes/annulations/ajustements.
- **Séquences sans trou** (ticket/facture) y compris après un rollback.
- Contraintes DB : `UNIQUE(Sku)`, une seule `CashSession` ouverte, `CHECK` montants.
- **Migrations** : base vide → dernière version ; base *golden* N-1 → N sans perte ; sauvegarde automatique avant migration.
- **M6-01 sauvegarde** : `SqliteBackupService` sur SQLite réel vérifie la sauvegarde d'une base ouverte, copie amovible, copie USB en échec avec snapshot local conservé, déclenchement quotidien au plus une fois par 24 h et rétention (30 récentes + une par mois). Vérifier que les snapshots de migration ne sont pas inclus dans le nettoyage applicatif.
- **Réinitialisation usine** : tests Application vérifient mot de passe propriétaire, refus vendeur et absence de réinitialisation en cas d'identifiants invalides. Tests SQLite réels vérifient le snapshot `.bak` intègre contenant l'état précédent, le remplacement complet de la base par les migrations et seeds, la suppression des images, le refus si la sauvegarde échoue et la restauration de la base précédente si une migration échoue.
- **Sauvegarde / restauration** : restauration d'une sauvegarde, intégrité (`PRAGMA integrity_check` = `ok`) — M6-02.
- Requêtes de rapports : `SUM`/`GROUP BY` sur `long`, bornes de période (lundi→dimanche, fin de mois, année bissextile), fuseau (vente à 23 h 30 UTC = lendemain à Antananarivo).
- M5-02 : agrégats SQLite réels vérifiant les dates de début/fin inclusives, l'exclusion des ventes annulées et hors période, et le rapprochement des montants et nombres de ventes.
- Images produit : redimensionnement, chemin relatif, fichier absent toléré.
- **ESC/POS** : golden bytes du ticket standard, ticket annulé, bordereau ; assainissement des chaînes hostiles.
- **Spooler Windows** : `IWinspoolApi` est substitué par un faux pour vérifier l'ordre des appels, la fermeture des handles après échec et l'erreur stable `Printer.Unavailable`. Seuls les appels P/Invoke de `NativeWinspoolApi` restent « testé à l'achat ».
- Mot de passe : hachage ≠ clair, vérification, deux hachages du même mot de passe diffèrent (sel), temps de vérification mesuré (< 1 s).

### Desktop (ViewModels)
- `PosViewModel` : ajout/retrait de ligne, totaux, désactivation du bouton Encaisser sans caisse ouverte, mise en attente/reprise, message d'erreur de stock.
- `SalesReportViewModel` : affichage owner-only, choix de période, date libre, valeurs CA/comparaison/panier moyen et état vide.
- Visibilité des entrées de menu selon le rôle (basée sur les permissions, pas sur un `if` local).
- `CreateBackupHandler` : Propriétaire autorisé, Vendeur refusé; `BackupViewModel` affiche les emplacements et avertissements de copie.
- Converters : montants, dates, états de stock.

### Architecture
- `Domain` ne référence rien ; `Application` ne référence ni EF Core ni WPF ; `Infrastructure` ne référence pas `Desktop` ; aucune référence à `System.Windows` hors `Desktop`.
- Aucun usage de `HttpClient`, `DateTime.Now` (double filet avec l'analyseur).
- Handlers suffixés `Handler`, ViewModels suffixés `ViewModel`, aucune classe nommée `*Helper`/`*Utils`/`*Manager`.

## 7. Qualité des tests eux-mêmes

- **Mutation testing** régulier : un test qui ne tue aucun mutant est suspect.
- Revue : un test sans `Assert`/`Should` explicite est refusé.
- Les données de test sont **fictives** (pas de vrais noms de clients, pas de vrais NIF).
- Les temps de test sont suivis : suite unitaire < 30 s, intégration < 2 min ; sinon enquête.

## 8. Script de vérification unique

`scripts/verify.ps1` ([[13-Socle-technique-config]] §6) enchaîne : format → build `-warnaserror` → tests → couverture → seuils → détection de fichiers orphelins. **Un seul voyant** : VERT ou ROUGE. Aucun commit sur `main` en ROUGE.

## 9. Recette manuelle (jalon M6, matériel réel)

Checklist signée par le Propriétaire : vente espèces / mobile money / mixte ; ticket lisible avec accents ; annulation par Propriétaire ; refus vendeur ; clôture avec écart ; bordereau ; coupure de courant simulée en pleine vente (débrancher le PC) puis relance ; restauration d'une sauvegarde ; application utilisée **Wi-Fi coupé** ; lecture de codes-barres imprimés par un scanner prêté (pré-test V2).
