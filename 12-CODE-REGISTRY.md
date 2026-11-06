---
title: 12 — Registre du code (CODE-REGISTRY)
tags: [u-tech, registre, anti-doublons]
status: template
---

# CODE-REGISTRY — inventaire vivant des composants réutilisables

Retour : [[00-INDEX]] · Règle : [[AGENTS]] §2.4

> [!important] À copier dans le dépôt sous `docs/CODE-REGISTRY.md`
> **Avant** de créer une fonction/classe : chercher ici **et** avec `rg`. **Après** tout ajout, renommage ou suppression d'un symbole public : mettre ce fichier à jour dans le **même commit**. Un symbole absent du registre est considéré comme inexistant.

**Statuts** : `PLANIFIÉ` (prévu, pas encore codé — **ne pas créer un doublon sous un autre nom**) · `ACTIF` · `OBSOLÈTE` (à supprimer, ne plus utiliser).

## Domain

| Symbole | Fichier / projet | Rôle (1 ligne) | Tests | Statut |
|---|---|---|---|---|
| `Money` | Domain/Common | Montant en Ariary (`long`) : opérations, `ApplyPercent` (half-up), formatage | `MoneyTests` | PLANIFIÉ |
| `Result` / `Result<T>` / `Error` | Domain/Common | Retour des cas métier sans exceptions | `ResultTests` | PLANIFIÉ |
| `Sku` | Domain/Catalog | Objet-valeur SKU `{Produit}-{Couleur}-{Taille}` + validation | `SkuTests` | PLANIFIÉ |
| `InternalBarcode` | Domain/Catalog | EAN-13 interne `20…` + clé de contrôle | `InternalBarcodeTests` | PLANIFIÉ |
| `ProductVariant.Create` / `Deactivate` | Domain/Catalog | Fabrique, vérifie le référentiel de tailles et désactive logiquement sans suppression | `ProductVariantTests`, `ProductLifecycleStoreTests` | ACTIF |
| `Product.Deactivate` | Domain/Catalog | Désactive logiquement un produit, sans supprimer variantes ni historique | `ProductLifecycleStoreTests` | ACTIF |
| `StockMovementType` / `StockMovement` | Domain/Inventory | Types de mouvement et validation du journal append-only, delta appliqué au stock avec contrôle du stock négatif | `StockMovementTests`, `EfInventoryStoreTests` | ACTIF |
| `Sale`, `SaleLine`, `Payment` | Domain/Sales | Agrégat vente ; totaux, cohérence paiements | `SaleTests` | PLANIFIÉ |
| `CashSession` | Domain/Cash | Cycle Open → Closed → Remitted | `CashSessionTests` | PLANIFIÉ |
| `CashDueCalculator` | Domain/Cash | **Seul** calcul de l'espèces attendue, de l'écart et de l'argent à remettre | `CashDueCalculatorTests` | PLANIFIÉ |
| `Permissions` / `Permission` | Domain/Identity | Matrice rôle → droits (source unique) | `PermissionMatrixTests` | PLANIFIÉ |

## Application

| Symbole | Fichier / projet | Rôle | Tests | Statut |
|---|---|---|---|---|
| `IBusinessClock` | Application/Abstractions | Heure UTC, `BusinessDate` du jour (fuseau Antananarivo) | via implémentation | PLANIFIÉ |
| `INumberSequence` | Application/Abstractions | Numéros ticket/facture sans trou | intégration | PLANIFIÉ |
| `IAuthorizationService` | Application/Abstractions | Vérifie un droit pour l'utilisateur courant | `AuthorizationTests` | PLANIFIÉ |
| `IUnitOfWork` | Application/Abstractions | Exécute un bloc dans **une** transaction | intégration | PLANIFIÉ |
| `CompleteSaleHandler` | Application/Features/Sales | Valide une vente (atomique) | unit + intégration | PLANIFIÉ |
| `CancelSaleHandler` | Application/Features/Sales | Annulation (Owner) + remise en stock | unit + intégration | PLANIFIÉ |
| `CloseCashSessionHandler` | Application/Features/Cash | Clôture, écart, remise | unit + intégration | PLANIFIÉ |
| `ReceiptDocumentBuilder` | Application/Printing | Construit le `ReceiptDocument` d'une vente / d'un bordereau | `ReceiptDocumentBuilderTests` | PLANIFIÉ |
| `ReceiptTextSanitizer` | Application/Printing | **Seul** assainisseur du texte envoyé à l'imprimante | `ReceiptTextSanitizerTests` | PLANIFIÉ |
| `AmountToWordsFr` | Application/Printing | **Seul** convertisseur « montant → lettres » (français) | `AmountToWordsFrTests` | PLANIFIÉ |
| `SalesPeriodService` | Application/Features/Reports | Bornes jour/semaine ISO/mois/année | `SalesPeriodServiceTests` | PLANIFIÉ |
| `IInventoryStore` | Application/Abstractions | Lecture d'inventaire et d'historique, enregistrement transactionnel des mouvements | `InventoryHandlerTests`, `EfInventoryStoreTests` | ACTIF |
| `InventoryHandler` et modèles d'inventaire | Application/Features/Inventory | Autorisation `ManageInventory`, validation des réceptions/ajustements, historique et alertes de stock bas | `InventoryHandlerTests` | ACTIF |
| `IProductLifecycleStore`, `ProductLifecycleHandler` | Application/Catalog | Lecture des variantes actives et désactivation de produit/variante autorisée/auditée | `ProductLifecycleHandlerTests`, `ProductLifecycleStoreTests` | ACTIF |

## Infrastructure

| Symbole | Fichier / projet | Rôle | Tests | Statut |
|---|---|---|---|---|
| `UTechDbContext` | Infrastructure/Persistence | Contexte EF Core SQLite | intégration | PLANIFIÉ |
| `SqliteConnectionInterceptor` | Infrastructure/Persistence | Applique les PRAGMA (WAL, synchronous FULL, FK, busy_timeout) | intégration | PLANIFIÉ |
| `Pbkdf2PasswordHasher` | Infrastructure/Security | Hachage PBKDF2 + comparaison temps constant | unit | PLANIFIÉ |
| `SqliteBackupService` | Infrastructure/Backup | Sauvegarde en ligne, restauration, rétention | intégration | PLANIFIÉ |
| `EscPosRenderer` | Infrastructure/Printing | `ReceiptDocument` → octets ESC/POS | golden bytes | PLANIFIÉ |
| `RawSpoolerTransport` | Infrastructure/Printing | Envoi RAW au spooler Windows | checklist matériel | PLANIFIÉ |
| `MemoryReceiptPrinter` | Infrastructure/Printing | Imprimante factice pour tests | — | PLANIFIÉ |
| `InvoicePdfRenderer` | Infrastructure/Printing | Facture A4 | texte PDF golden | PLANIFIÉ |
| `ProductImageStore` | Infrastructure/Imaging | Import, miniature, chemin relatif | intégration | PLANIFIÉ |
| `EfInventoryStore` | Infrastructure/Persistence | Solde et journal append-only dans une transaction, historique et stock bas | `EfInventoryStoreTests` | ACTIF |
| `EfCatalogStore` | Infrastructure/Persistence | Recherche limitée aux données actives, création et désactivation logique transactionnelle du catalogue | `EfCatalogStoreTests`, `ProductLifecycleStoreTests` | ACTIF |

## Desktop (UI)

| Symbole | Fichier / projet | Rôle | Tests | Statut |
|---|---|---|---|---|
| `MoneyFormatter` / `MoneyTextBox` / `MoneyText` | Desktop/Resources | **Seuls** formatage/saisie des montants | converter tests | PLANIFIÉ |
| `ProductTile`, `VariantMatrix`, `QuantityStepper`, `StockBadge`, `ReasonDialog`, `ConfirmDialog`, `EmptyState`, `Toast`, `BanknoteCounter` | Desktop/Resources | Composants partagés ([[05-Ecrans-et-UX]] §7) | VM tests | PLANIFIÉ |
| Styles / couleurs | `Resources/Styles/*.xaml` | **Seule** source des couleurs, tailles, espacements | — | PLANIFIÉ |
| `Strings.resx` | Resources | **Seule** source des textes (fr) | — | PLANIFIÉ |
| `InventoryViewModel` / `InventoryMovementRow` | Desktop/Features/Inventory | Réception, ajustement motivé et historique paginé, panneau réservé au Propriétaire | `InventoryViewModelTests` | ACTIF |
| `ProductListViewModel` | Desktop/Features/Catalog | Recherche, filtres, pagination, consultation des variantes et désactivation confirmée | `ProductListViewModelTests` | ACTIF |

## Journal des suppressions (traçabilité du « zéro code mort »)

| Date | Symbole supprimé | Raison | Commit |
|---|---|---|---|
| — | — | — | — |
