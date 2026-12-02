---
title: 03 — Modèle de données
tags: [u-tech, sqlite, efcore, sku, tailles, code-barres]
status: draft-v1
---

# 03 — Modèle de données

Retour : [[00-INDEX]] · Règles de calcul : [[04-Regles-Metier]] · Architecture : [[02-Architecture]]

## 1. Diagramme entité-relation

```mermaid
erDiagram
  USER ||--o{ SALE : "vend"
  USER ||--o{ CASH_SESSION : "ouvre"
  CATEGORY }o--|| SIZE_SCALE : "utilise"
  SIZE_SCALE ||--|{ SIZE : "contient"
  CATEGORY ||--o{ PRODUCT : "classe"
  PRODUCT ||--|{ PRODUCT_VARIANT : "décliné en"
  COLOR ||--o{ PRODUCT_VARIANT : "couleur"
  SIZE ||--o{ PRODUCT_VARIANT : "taille"
  PRODUCT_VARIANT ||--o{ STOCK_MOVEMENT : "journalise"
  CASH_SESSION ||--o{ SALE : "regroupe"
  CASH_SESSION ||--o{ CASH_MOVEMENT : "sorties"
  CASH_SESSION ||--o| CASH_REMITTANCE : "remise"
  SALE ||--|{ SALE_LINE : "contient"
  SALE ||--|{ PAYMENT : "réglée par"
  SALE ||--o| SALE_CANCELLATION : "annulée par"
  SALE ||--o| INVOICE : "facturée"
  PAYMENT_METHOD ||--o{ PAYMENT : "mode"
  PRODUCT_VARIANT ||--o{ SALE_LINE : "vendu"
  USER ||--o{ AUDIT_LOG : "agit"
```

## 2. Conventions générales

| Sujet | Règle |
|---|---|
| Clés primaires | `long` auto-incrément (`INTEGER PRIMARY KEY`), nom `Id` (ADR-010) |
| Noms | Tables au pluriel anglais (`Sales`), colonnes `PascalCase` |
| Enums | Stockés en **texte** (`HasConversion<string>()`) pour lire la base à l'œil nu |
| Argent | `long` en Ariary (colonne `INTEGER`), suffixe `Ar` dans le nom : `TotalAr` |
| Dates/heures | `…AtUtc` = `DateTime` UTC ; `BusinessDate` = `DateOnly` (texte `yyyy-MM-dd`) |
| Suppression | Pas de `DELETE` sur données utilisées : `IsActive = 0` |
| Audit | Toute table métier : `CreatedAtUtc`, `CreatedByUserId` ; modifications sensibles → `AuditLogs` |
| Concurrence | Jeton `RowVersion` inutile (mono-poste) ; transactions suffisantes |
| Contraintes | `CHECK` pour montants ≥ 0, quantités, statuts ; `UNIQUE` pour SKU, code-barres, numéros |

## 3. Pourquoi l'argent est un `long`

> [!warning] Piège SQLite + EF Core
> SQLite n'a pas de type décimal natif : EF Core le stocke en texte et **ne sait pas traduire `Sum(decimal)` ni `OrderBy(decimal)`** (erreur « SQLite cannot order by expressions of type 'decimal' »). Un dashboard fondé sur des `decimal` forcerait des calculs en mémoire — lent et fragile.

- L'Ariary est utilisé **sans centimes** dans les échanges courants → montants entiers (`long`).
- Type de domaine `Money` (struct immuable, `long Ariary`), opérations `+ − × quantité`, `ApplyPercent(int basisPoints)` avec arrondi **half-up**, formatage « 25 000 Ar ».
- Remise en pourcentage : pourcentage stocké en **points de base** (5 % = 500) pour éviter les flottants.
- Option `CashRoundingStepAr` (défaut `1` = pas d'arrondi) si le propriétaire veut arrondir les totaux à 50/100 Ar — **question ouverte** Q-04.

## 4. Tables

### 4.1 Identité et paramètres

| Table | Colonnes principales | Contraintes |
|---|---|---|
| `Users` | Id, Username, DisplayName, Role (`Owner`/`Seller`), PasswordHash, PasswordSalt, Iterations, IsActive, FailedAttempts, LockedUntilUtc, MustChangePassword, CreatedAtUtc | `UNIQUE(Username)` (insensible à la casse) |
| `ShopSettings` (1 ligne) | ShopName, Address, Phone, Nif, Stat, InvoiceLogoBytes?, TicketFooter, Currency=`MGA`, ReceiptColumns (défaut **42**), PrinterName?, AllowNegativeStock (défaut 0), MaxSellerDiscountBp (défaut 0), LowStockDefault, TaxEnabled (0), TaxRateBp (0) | ligne unique (`CHECK(Id=1)`) |
| `AuditLogs` | Id, AtUtc, UserId, Action, EntityType, EntityId, DetailsJson | index `(AtUtc)`, `(EntityType, EntityId)` |
| `Counters` | Name (PK), Value | numéros de ticket/facture/produits par catégorie |

### 4.2 Catalogue

| Table | Colonnes principales | Contraintes |
|---|---|---|
| `SizeScales` | Id, Code, Name | `UNIQUE(Code)` |
| `Sizes` | Id, SizeScaleId, Code, Label, SortOrder, IsActive | `UNIQUE(SizeScaleId, Code)` |
| `Categories` | Id, Code (3 lettres), Name, SizeScaleId, SortOrder, IsActive | `UNIQUE(Code)` ; **chaque catégorie référence exactement un référentiel de tailles** |
| `Colors` | Id, Code (3 lettres), Name, Hex?, IsActive | `UNIQUE(Code)` |
| `Products` | Id, Code, Name, Description?, CategoryId, Gender (`Men`/`Women`/`Unisex`), SalePriceAr (détail), WholesalePriceAr (gros dès 3 unités du produit, toutes ses variantes (couleurs et tailles) incluses), CostPriceAr?, ImagePath?, ThumbnailPath?, IsActive, CreatedAtUtc | Prix fixés par le Propriétaire ; chemins relatifs vers l'image carrée et sa miniature ; `UNIQUE(Code)`, prix non négatifs; un prix de gros explicite doit être strictement inférieur au détail (Q-21) |
| `ProductVariants` | Id, ProductId, ColorId, SizeId, **Sku**, **Barcode**, PriceOverrideAr?, QuantityOnHand, ReorderLevel, IsActive | `UNIQUE(Sku)`, `UNIQUE(Barcode)`, `UNIQUE(ProductId, ColorId, SizeId)`; `QuantityOnHand >= 0` est contrôlé par le domaine et la migration `AllowConfiguredNegativeStock` retire la contrainte SQL quand `AllowNegativeStock` est activé (BR-42) |

> [!important] Règle d'intégrité « taille ↔ catégorie »
> Une variante n'est valide que si `Size.SizeScaleId == Product.Category.SizeScaleId`. La fabrique `ProductVariant.Create` reçoit actuellement les identifiants des deux référentiels et vérifie leur égalité; le store de catalogue revalide l'appartenance réelle en base et un **test d'intégration** couvre le cas.

### 4.3 Stock

| Table | Colonnes | Remarques |
|---|---|---|
| `StockMovements` (append-only) | Id, VariantId, Type, QuantityDelta (±), UnitCostAr?, Reason?, ReferenceType?, ReferenceId?, UserId, CreatedAtUtc, BusinessDate | Types : `Initial`, `Receipt`, `Sale`, `SaleCancellation`, `Adjustment`, `Return` |

`ProductVariants.QuantityOnHand` est une **valeur matérialisée** mise à jour **dans la même transaction** que chaque mouvement. Un test d'intégration vérifie en permanence : `QuantityOnHand == SUM(QuantityDelta)` (et une commande de diagnostic « Recalculer/vérifier le stock » existe côté Propriétaire).

### 4.4 Ventes et caisse

| Table | Colonnes principales | Contraintes |
|---|---|---|
| `PaymentMethods` | Id, Code, Name, **IsCash**, RequiresReference, IsActive, SortOrder | Seeds : `CASH` (IsCash), `MVOLA`, `ORANGE`, `AIRTEL`, `OTHER` |
| `CashSessions` | Id, BusinessDate, OpenedByUserId, OpenedAtUtc, OpeningFloatAr, Status (`Open`/`Closed`), ClosedAtUtc?, CashCountedAr?, CashExpectedAr?, VarianceAr?, VarianceReason?, FloatLeftAr?, RemittanceAr? | **Une seule session `Open`** à la fois; une session clôturée est figée |
| `Sales` | Id, **TicketNumber**, CashSessionId, SoldByUserId, CreatedAtUtc, BusinessDate, SubtotalAr, DiscountAr, TotalAr, Status (`Completed`/`Cancelled`), CustomerName? | `UNIQUE(TicketNumber)`, `CHECK(TotalAr = SubtotalAr - DiscountAr)` |
| `SaleLines` | Id, SaleId, VariantId, SkuSnapshot, DescriptionSnapshot, Quantity, UnitPriceAr, LineDiscountAr, LineTotalAr, UnitCostSnapshotAr? | `UnitPriceAr` fige le prix de détail ou de gros appliqué ; un ticket reste exact même si le produit change |
| `Payments` | Id, SaleId, PaymentMethodId, AmountAr (affecté à la vente), TenderedAr? (espèces remis), ChangeAr?, Reference? | `CHECK(AmountAr > 0)` ; Σ `AmountAr` = `TotalAr` |
| `SaleCancellations` | Id, SaleId (unique), CancelledByUserId, CancelledAtUtc, BusinessDate, Reason (obligatoire), RefundMethodId?, RefundAr | Owner uniquement |
| `Invoices` | Id, InvoiceNumber, SaleId, CustomerName, CustomerNif?, CustomerAddress?, IssuedAtUtc | `UNIQUE(InvoiceNumber)` |
| `CashMovements` | Id, CashSessionId, Type (`Expense`/`Withdrawal`/`Deposit`/`Refund`), AmountAr signé, Reason, UserId, CreatedAtUtc, ReferenceSaleId? | espèces seulement ; `Refund` est un mouvement négatif lié à la vente annulée (BR-34/35) |
| `CashRemittances` | Id, CashSessionId (unique), AmountAr, CreatedByUserId, CreatedAtUtc, ConfirmedByUserId?, ConfirmedAtUtc? | Les deux colonnes de confirmation sont nulles ensemble jusqu'à réception; enregistrement audité par le Propriétaire (M3-06) |

## 5. Référencement produit : code produit, **SKU**, code-barres

*(Question posée : « je ne sais pas encore comment faire le référencement » → voici la méthode, fondée sur les pratiques courantes du secteur habillement : un SKU identifie une **variante** = style × couleur × taille ; format lisible à 3–5 segments ; vocabulaire de couleurs/tailles strictement contrôlé ; la saison n'entre pas dans le SKU.)*

### 5.1 Trois niveaux

| Niveau | Exemple | Rôle |
|---|---|---|
| **Produit (modèle)** `Product.Code` | `TSH-0012` | Un modèle : « T-shirt col rond coton » |
| **Variante** `ProductVariant.Sku` | `TSH-0012-NOI-M` | Une combinaison couleur × taille ; **porte le stock et le prix** |
| **Code-barres interne** `ProductVariant.Barcode` | `2000000000121` | EAN-13 imprimable sur étiquette, lu plus tard par un scanner |

### 5.2 Algorithme

1. **Code produit** = `{CodeCatégorie}-{N°4 chiffres}`. Le numéro vient d'un compteur **par catégorie** (`Counters`, ex. `product:TSH`), jamais réutilisé. Exemple : `PAN-0003`.
2. **SKU** = `{CodeProduit}-{CodeCouleur}-{CodeTaille}`. Codes couleur : 3 lettres majuscules sans accent (`NOI`, `BLA`, `ROU`, `BLE`, `BMA` = bleu marine, `VER`, `GRI`, `BEI`, `MAR`, `KAK`, `ROS`, `JAU`, `ORA`, `VIO`). Codes taille : définis par le référentiel (`XS S M L XL XXL`, `38`, `42`, `TU`…) **sans tiret ni espace**.
3. **Le genre n'est pas dans le SKU** (attribut séparé, filtrable). Le **SKU est immuable** une fois créé (pas de renommage ; on désactive et on recrée).
4. **Code-barres** = `20` + numéro de séquence sur 10 chiffres (compteur `barcode`) + **clé de contrôle EAN-13**.

### 5.3 Pourquoi `20…` pour le code-barres interne

GS1 réserve des préfixes aux numéros à **circulation restreinte** utilisés par un commerçant pour ses propres articles (préfixe `02` et `20`–`29`). Ils ne fonctionnent que dans **votre** magasin : ne jamais les utiliser pour vendre ailleurs. Aucun achat de numéros GS1 n'est nécessaire. Si un article importé a déjà un EAN fabricant, on le stocke dans un champ distinct (`ManufacturerBarcode`, V2) sans toucher au code interne.

### 5.4 Clé de contrôle EAN-13 (spécification)

Pour les 12 premiers chiffres, multiplier de gauche à droite par `1,3,1,3,…`, sommer, clé = `(10 − (somme mod 10)) mod 10`.

| Charge utile (12 chiffres) | Somme | Clé | EAN-13 |
|---|:---:|:---:|---|
| `200000000012` | 9 | **1** | `2000000000121` |
| `400638133393` (vecteur public connu) | 89 | **1** | `4006381333931` |

> [!example] Tests unitaires imposés (`InternalBarcodeTests`)
> Les deux vecteurs ci-dessus ; clé `0` quand la somme est multiple de 10 ; rejet d'une longueur ≠ 12/13 ; rejet des caractères non numériques ; unicité sur 10 000 générations.

### 5.5 Recherche à la caisse

Une seule zone de saisie interprète : code-barres (13 chiffres) → variante exacte ; SKU → variante ; texte → recherche par nom/code produit. Le scanner USB (mode « clavier » + Entrée) fonctionnera donc **sans modification** quand il sera acheté.

## 6. Référentiel de tailles **par catégorie**

Exigence : *segmenter les référentiels de tailles par catégories de produits.* Une catégorie pointe vers **un** `SizeScale` ; l'écran de création de variante n'affiche **que** les tailles de ce référentiel.

### 6.1 Référentiels fournis (seeds, modifiables par le Propriétaire)

| Code référentiel | Tailles (Code → libellé) | Catégories typiques |
|---|---|---|
| `LETTERS` | `XS S M L XL XXL 3XL` | T-shirts, polos, chemises, pulls, vestes |
| `WOMEN_FR` | `34 36 38 40 42 44 46 48` | Robes, jupes, hauts femme |
| `MEN_PANTS` | `38 40 42 44 46 48 50 52` | Pantalons homme |
| `JEANS_W` | `28 29 30 31 32 33 34 36 38 40` (tour de taille en pouces) | Jeans |
| `SHOES_EU` | `35 36 37 38 39 40 41 42 43 44 45 46 47` | Chaussures |
| `BELT_CM` | `85 90 95 100 105 110 115 120` | Ceintures |
| `ONE_SIZE` | `TU` (taille unique) | Casquettes, écharpes, sacs, bijoux |
| `KIDS_AGE` *(optionnel)* | `2A 4A 6A 8A 10A 12A 14A` | Enfants, si un jour vendu |

> [!note] Ces listes sont un **point de départ**. À confirmer avec le Propriétaire (Q-02) : tailles réellement vendues, nomenclature (S/M/L vs 38/40) par type de vêtement.

### 6.2 Catégories de départ (seeds)

| Code | Catégorie | Référentiel |
|---|---|---|
| `TSH` | T-shirts | `LETTERS` |
| `CHM` | Chemises | `LETTERS` |
| `POL` | Polos | `LETTERS` |
| `PUL` | Pulls & sweats | `LETTERS` |
| `VES` | Vestes & manteaux | `LETTERS` |
| `PAN` | Pantalons | `MEN_PANTS` |
| `JEA` | Jeans | `JEANS_W` |
| `SHO` | Shorts | `LETTERS` |
| `ROB` | Robes | `WOMEN_FR` |
| `JUP` | Jupes | `WOMEN_FR` |
| `CHS` | Chaussures | `SHOES_EU` |
| `CEI` | Ceintures | `BELT_CM` |
| `ACC` | Accessoires | `ONE_SIZE` |

### 6.3 Règles de gestion des référentiels

- Ajouter une taille/catégorie : libre. **Supprimer** une taille déjà utilisée : interdit (désactivation).
- Changer le référentiel d'une catégorie qui a déjà des produits : **interdit** (créer une nouvelle catégorie).
- L'ordre d'affichage (`SortOrder`) est fixe et logique (`XS < S < M < L…`), jamais alphabétique.

## 7. Index recommandés

`ProductVariants(Sku)` unique · `ProductVariants(Barcode)` unique · `Products(Name)` · `Products(CategoryId, IsActive)` · `Sales(BusinessDate, Status)` · `Sales(CashSessionId)` · `SaleLines(VariantId)` · `StockMovements(VariantId, CreatedAtUtc)` · `AuditLogs(AtUtc)`.

## 8. Migrations et données initiales

- Seeds par `HasData` avec Id fixes : référentiels de tailles, catégories, couleurs, modes de paiement, ligne `ShopSettings`.
- Le **Propriétaire n'est pas un seed** : créé par l'assistant de première exécution.
- Jamais de modification d'une migration publiée. Test « base de la version N-1 (fichier golden) → N ».
- Convention de nom : `20261105_AddCashRemittance`.

## 9. Squelette d'entité (exemple de style attendu)

```csharp
namespace UTech.Domain.Catalog;

public sealed class ProductVariant
{
    public long Id { get; private set; }
    public long ProductId { get; private set; }
    public long ColorId { get; private set; }
    public long SizeId { get; private set; }
    public Sku Sku { get; private set; }
    public InternalBarcode Barcode { get; private set; }
    public Money? PriceOverride { get; private set; }
    public int QuantityOnHand { get; private set; }
    public int ReorderLevel { get; private set; }
    public bool IsActive { get; private set; } = true;

    private ProductVariant() { }  // EF

    public static Result<ProductVariant> Create(Product product, Color color, Size size,
                                                Sku sku, InternalBarcode barcode)
    {
        if (size.SizeScaleId != product.Category.SizeScaleId)
            return Errors.Catalog.SizeNotInCategoryScale;   // règle du §4.2
        // … reste de l'initialisation
        return new ProductVariant { /* … */ };
    }

    /// Seul point d'entrée pour modifier le stock : appelé avec un StockMovement dans la même transaction.
    public Result Apply(StockMovement movement) { /* refuse < 0 sauf AllowNegativeStock */ return Result.Success(); }
}
```
