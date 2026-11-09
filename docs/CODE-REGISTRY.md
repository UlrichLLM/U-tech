# Registre du code U-tech

Retour : [[00-INDEX]] · Règle : [[AGENTS]] §2.4

**Statuts** : `ACTIF` = implémenté et utilisé · `PLANIFIÉ` = prévu mais pas encore implémenté.

## Domain

| Symbole | Fichier / projet | Rôle | Tests | Statut |
|---|---|---|---|---|
| `Money` | `UTech.Domain/Common` | Montant signé en Ariary (`long`), addition et remise avec arrondi half-up | `MoneyTests` | ACTIF |
| `MoneyFormatter` | `UTech.Domain/Common` | Formate les montants Ariary avec séparateurs insécables, avec ou sans suffixe | `MoneyFormatterTests`, `ReceiptDocumentBuilderTests`, `SalesOperationsViewModelTests` | ACTIF |
| `Entity` | `UTech.Domain/Common` | Identifiant de base des entités | `EntityTests` | ACTIF |
| `Error`, `Result`, `Result<T>` | `UTech.Domain/Common` | Erreurs métier stables et résultats sans exception de flux | `ResultTests` | ACTIF |
| `Sku` | `UTech.Domain/Catalog` | Validation d'un SKU composé de segments alphanumériques | `SkuTests` | ACTIF |
| `InternalBarcode` | `UTech.Domain/Catalog` | Création EAN-13 et validation de la clé de contrôle | `InternalBarcodeTests` | ACTIF |
| `ProductGender` | `UTech.Domain/Catalog` | Genre d'un produit, indépendant du SKU | `ProductTests` | ACTIF |
| `Product` | `UTech.Domain/Catalog` | Modèle de produit, prix de détail et de gros, catégorie, image et miniature relatives, désactivation logique | `ProductTests`, `EfCatalogStoreTests`, `ProductLifecycleStoreTests` | ACTIF |
| `ProductVariant` | `UTech.Domain/Catalog` | Variante couleur/taille, SKU/EAN, désactivation logique, vérifie le référentiel taille et n'applique le stock que par delta validé | `ProductVariantTests`, `EfCatalogStoreTests`, `EfInventoryStoreTests`, `ProductLifecycleStoreTests` | ACTIF |
| `StockMovementType`, `StockMovement` | `UTech.Domain/Inventory` | Types de mouvement et validation du journal append-only ; applique le delta au stock avec contrôle du stock négatif | `StockMovementTests`, `EfInventoryStoreTests` | ACTIF |
| `CartDiscountLine`, `CartDiscountSummary`, `CartDiscountCalculator` | `UTech.Domain/Sales` | Calcule sous-total, remises par ligne et globales et total en Ariary avec arrondi half-up et vérification du plafond vendeur BR-04 | `CartDiscountCalculatorTests`, `PosCartViewModelTests` | ACTIF |
| `CashDuePayment`, `CashDueSummary`, `CashJournalSaleInput`, `CashJournalSale`, `CashJournalSummary`, `CashDueCalculator`, `CashDenominationCount`, `CashDenominationCalculator` | `UTech.Domain/Cash` | Calcule espèces attendues/remise, journal et total du décompte validé des billets | `CashDueCalculatorTests`, `CashJournalCalculatorTests`, `CashDenominationCalculatorTests`, `EfSalesStoreTests` | ACTIF |
| `ReportingPeriodKind`, `ReportingDateRange`, `ReportingPeriodCalculator`, `SalesPeriodTotals`, `SalesPerformanceSummary`, `SalesPerformanceCalculator` | `UTech.Domain/Reporting` | Calcule les bornes de période et les indicateurs CA, évolution et panier moyen en Ariary | `ReportingPeriodCalculatorTests`, `SalesPerformanceCalculatorTests` | ACTIF |
| `PaymentAllocationInput`, `AllocatedPayment`, `PaymentAllocationSummary`, `PaymentAllocationCalculator` | `UTech.Domain/Sales` | Valide paiements exacts/mixés, référence mobile, montant espèces remis et monnaie BR-06…08 | `PaymentAllocationCalculatorTests`, `PaymentDialogViewModelTests` | ACTIF |
| `Role`, `Permission`, `Permissions` | `UTech.Domain/Identity` | Rôles et matrice unique de permissions | `PermissionMatrixTests` | ACTIF |
| `PasswordHash` | `UTech.Domain/Identity` | Valeur persistable du hachage, sel et nombre d'itérations | `Pbkdf2PasswordHasherTests` | ACTIF |
| `User` | `UTech.Domain/Identity` | Compte, rôle, activation, verrouillage BR-62 et changement de mot de passe forcé BR-61 | `UserTests` | ACTIF |

## Application

| Symbole | Fichier / projet | Rôle | Tests | Statut |
|---|---|---|---|---|
| `IAuthorizationService` | `UTech.Application/Abstractions` | Vérifie un droit métier dans les cas d'usage | `AuthorizationServiceTests` | ACTIF |
| `ICurrentUser` | `UTech.Application/Abstractions` | Utilisateur authentifié, rôle courant et état de changement obligatoire du mot de passe | — | ACTIF |
| `ISalesReportStore` | `UTech.Application/Abstractions` | Lit les agrégats d'indicateurs et le classement filtré des lignes de ventes validées | `EfSalesStoreTests` | ACTIF |
| `IPrinterSettingsStore`, `IInstalledPrinterCatalog`, `IReceiptPrinter`, `IReceiptTransport` | `UTech.Application/Abstractions` | Ports de réglages persistés, files Windows disponibles et envoi de tickets ESC/POS | `PrinterSettingsHandlerTests`, `TestReceiptPrinterHandlerTests`, `PrinterSettingsViewModelTests`, `ReceiptPrintingTests`, `InitialMigrationTests` | ACTIF |
| `IReceiptStore` | `UTech.Application/Abstractions` | Lit les tickets accessibles selon BR-52 et enregistre chaque demande de réimpression | `PrintSaleReceiptHandlerTests`, `EfSalesStoreTests` | ACTIF |
| `IBusinessClock` | `UTech.Application/Abstractions` | Heure UTC et date métier Antananarivo | `BusinessClockTests` | ACTIF |
| `INumberSequence` | `UTech.Application/Abstractions` | Contrat des numéros ticket/facture attribués dans leur transaction | `EfSalesStoreTests` | ACTIF |
| `ISalesStore`, `ICashSessionStore`, `ICashSessionBackup`, `CashSessionOpenOutcome`, `CashMovementType`, `CashMovementRecordOutcome`, `CashSessionStatus`, clôture, mouvement et journal de session | `UTech.Application/Abstractions` | Ports de vente, cycle de caisse, sauvegarde post-clôture et mouvements; le statut expose la date métier de la session ouverte | `EfSalesStoreTests`, `SalesWorkflowHandlerTests`, `CashJournalHandlerTests`, `CloseCashSessionHandlerTests`, `RecordCashMovementHandlerTests` | ACTIF |
| `IPasswordHasher` | `UTech.Application/Security` | Contrat de hachage et vérification de mot de passe | `Pbkdf2PasswordHasherTests` | ACTIF |
| `AuthorizationService` | `UTech.Application/Authorization` | Applique les permissions du rôle courant | `AuthorizationServiceTests` | ACTIF |
| `BusinessClock` | `UTech.Application/Time` | Convertit l'heure injectée et les horodatages UTC en heure/date métier Antananarivo | `BusinessClockTests` | ACTIF |
| `IIdentityStore` | `UTech.Application/Abstractions` | Port de lecture du nom boutique, d'authentification et de persistance du profil/gestion des comptes | `IdentityHandlersTests`, `UserManagementTests`, `EfIdentityStoreTests` | ACTIF |
| `SetupOwnerCommand`, `SetupOwnerHandler` | `UTech.Application/Features/Identity` | Crée une seule fois le Propriétaire initial et le profil boutique | `IdentityHandlersTests` | ACTIF |
| `SignInCommand`, `SignInHandler` | `UTech.Application/Features/Identity` | Vérifie les identifiants et applique les verrouillages BR-62 | `IdentityHandlersTests` | ACTIF |
| `AuthenticatedUser` | `UTech.Application/Features/Identity` | Résumé d'identité sans données de hachage destiné à la session | `IdentityHandlersTests`, `MainWindowViewModelTests` | ACTIF |
| `ShopProfile` | `UTech.Application/Features/Identity` | Informations boutique saisies à la première exécution | `IdentityHandlersTests`, `EfIdentityStoreTests` | ACTIF |
| `UserSession` | `UTech.Application/Features/Identity` | Session courante réinitialisable au verrouillage/déconnexion | `UserSessionTests` | ACTIF |
| `UserSummary`, `UserChangeOutcome` | `UTech.Application/Features/Identity` | Vue sans hachage et issue des opérations de gestion des comptes | `UserManagementTests`, `EfIdentityStoreTests` | ACTIF |
| `ListUsersHandler`, `CreateUserCommand`, `CreateUserHandler`, `DeactivateUserCommand`, `DeactivateUserHandler`, `ChangeUserRoleCommand`, `ChangeUserRoleHandler` | `UTech.Application/Features/Identity` | Liste et gestion des comptes protégées par `ManageUsers`, avec invariant BR-60 | `UserManagementTests`, `EfIdentityStoreTests` | ACTIF |
| `ResetUserPasswordCommand`, `ResetUserPasswordHandler`, `CompletePasswordChangeCommand`, `CompletePasswordChangeHandler` | `UTech.Application/Features/Identity` | Réinitialisation avec mot de passe temporaire et changement forcé BR-61 | `UserManagementTests`, `EfIdentityStoreTests`, `MainWindowViewModelTests` | ACTIF |
| `IReferenceDataStore` | `UTech.Application/Abstractions` | Port de lecture et d'enregistrement transactionnel des référentiels | `EfReferenceDataStoreTests` | ACTIF |
| `ReferenceDataSnapshot`, références et `ReferenceDataSaveOutcome` | `UTech.Application/Features/ReferenceData` | Modèles des référentiels et issues métier de persistance | `ReferenceDataHandlerTests`, `EfReferenceDataStoreTests` | ACTIF |
| `ReferenceDataHandler` | `UTech.Application/Features/ReferenceData` | Autorise `ManageReferenceData` et valide les codes, noms et couleurs | `ReferenceDataHandlerTests` | ACTIF |
| `ICatalogStore` | `UTech.Application/Abstractions` | Port de lecture du catalogue, des options et de création atomique produit/variantes | `CreateProductHandlerTests`, `ListProductsHandlerTests`, `EfCatalogStoreTests` | ACTIF |
| `IProductImageStorage` | `UTech.Application/Abstractions` | Port de normalisation, stockage relatif et suppression compensatoire des images produit | `CreateProductHandlerTests`, `ProductImageStorageTests` | ACTIF |
| `CatalogOptions`, requête/résultats de liste, commandes, `ProductImageFiles` | `UTech.Application/Features/Catalog` | Options actives, prix de détail/gros, recherche/filtres/pagination, variantes et chemins relatifs d'image/miniature | `CreateProductHandlerTests`, `ListProductsHandlerTests`, `CatalogProductViewModelTests`, `ProductListViewModelTests`, `EfCatalogStoreTests` | ACTIF |
| `CreateProductHandler` | `UTech.Application/Features/Catalog` | Autorise `ManageCatalog`, valide la saisie et refuse les combinaisons de variantes dupliquées | `CreateProductHandlerTests` | ACTIF |
| `ListProductsHandler` | `UTech.Application/Features/Catalog` | Autorise `ViewCatalog`, valide les critères et masque le prix d'achat au Vendeur | `ListProductsHandlerTests` | ACTIF |
| `IProductLifecycleStore` | `UTech.Application/Abstractions` | Port de lecture des variantes actives et de désactivation auditée des produits/variantes | `ProductLifecycleHandlerTests`, `ProductLifecycleStoreTests` | ACTIF |
| `ProductLifecycleHandler`, `CatalogVariantItem` | `UTech.Application/Features/Catalog` | Autorise la consultation et la désactivation de catalogue, fournit les prix détail/gros à la caisse et conserve les historiques | `ProductLifecycleHandlerTests` | ACTIF |
| `IInventoryStore` | `UTech.Application/Abstractions` | Port de lecture d'inventaire et d'historique et d'enregistrement transactionnel des mouvements | `InventoryHandlerTests`, `EfInventoryStoreTests` | ACTIF |
| `ICartDiscountPolicyStore` | `UTech.Application/Abstractions` | Port de lecture du plafond de remise vendeur configuré dans la boutique | `GetCartDiscountPolicyHandlerTests`, `EfCartDiscountPolicyStoreTests` | ACTIF |
| `GetCartDiscountPolicyHandler` | `UTech.Application/Features/Sales` | Autorise la remise et fournit 100 % au Propriétaire ou le plafond configuré au Vendeur | `GetCartDiscountPolicyHandlerTests` | ACTIF |
| `SaleCartLine`, `SalePayment`, `PaymentMethodOption`, `CompleteSaleCommand`, snapshots/commits et `CompletedSale` | `UTech.Application/Features/Sales` | Contrats de calcul puis de sauvegarde d'une vente et de ses paiements | `EfSalesStoreTests` | ACTIF |
| `CompleteSaleSaveOutcome`, `SalesHistoryQuery`, modèles de liste/détail, `PagedSalesHistory`, `SaleCancellationCommand`, `SaleCancellationOutcome` | `UTech.Application/Features/Sales` | Résultats typés pour ventes, filtres documentés, instantanés d'historique et annulation | `EfSalesStoreTests`, `SalesAccessHandlerTests` | ACTIF |
| `CompleteSaleHandler` | `UTech.Application/Features/Sales` | Autorise la vente, exige une session ouverte à la date métier courante, revalide stock/prix/remises/paiements puis demande la sauvegarde atomique | `EfSalesStoreTests` | ACTIF |
| `CancelSaleHandler`, `SalesHistoryHandler`, `ListPaymentMethodsHandler` | `UTech.Application/Features/Sales` | Annulation Owner avec motif, historique/detail Owner avec filtres, modes de paiement actifs | `SalesAccessHandlerTests`, `EfSalesStoreTests` | ACTIF |
| `HeldCartLine`, `HeldCart`, `HeldCartStore`, `HoldCartCommand`, `HoldCartHandler`, `ResumeHeldCartHandler` | `UTech.Application/Features/Sales` | Panier en attente mémoire, supprimé à la déconnexion et revalidé avant reprise BR-13 | `HeldCartStoreTests`, `EfSalesStoreTests` | ACTIF |
| `OpenCashSessionCommand`, `OpenCashSessionHandler` | `UTech.Application/Features/Cash` | Ouvre une session avec fond, vérifie `ManageCashSession` et bloque l'ouverture si une session antérieure doit être clôturée | `EfSalesStoreTests`, `SalesWorkflowHandlerTests` | ACTIF |
| `CloseCashSessionCommand`, `CashSessionCloseResult`, `CloseCashSessionHandler`, `CashRemittanceSlip`, `CashRemittanceSlipBuilder` | `UTech.Application/Features/Cash` | Autorise la prévisualisation/clôture, calcule le comptage des coupures, persiste l'écart, prépare le bordereau et déclenche la sauvegarde après commit | `CloseCashSessionHandlerTests`, `CashRemittanceSlipBuilderTests`, `EfSalesStoreTests` | ACTIF |
| `CashReportLabels`, `CashReportDocumentBuilder` | `UTech.Application/Features/Cash` | Compose les tickets de bordereau de versement et de récapitulatif quotidien à partir des modèles de caisse existants | `CashReportDocumentBuilderTests` (golden 42/48 colonnes) | ACTIF |
| `ICashRemittanceStore`, `PendingCashRemittance`, `CashRemittanceConfirmationOutcome`, `CashRemittanceHandler` | `UTech.Application/Abstractions`, `UTech.Application/Features/Cash` | Réserve la consultation des versements en attente et leur confirmation au Propriétaire (`ConfirmRemittance`) | `CashRemittanceHandlerTests`, `EfCashRemittanceStoreTests` | ACTIF |
| `ICashSessionHistoryStore`, `CashSessionHistoryQuery`, `CashSessionHistoryItem`, `PagedCashSessionHistory`, `CashSessionHistoryHandler` | `UTech.Application/Abstractions`, `UTech.Application/Features/Cash` | Autorise `ViewSalesHistory`, filtre et pagine le registre propriétaire des sessions, écarts et états de remise | `CashSessionHistoryHandlerTests`, `EfCashSessionHistoryStoreTests` | ACTIF |
| `RecordCashMovementCommand`, `RecordCashMovementHandler` | `UTech.Application/Features/Cash` | Autorise les dépenses, retraits et dépôts, valide montant/motif et refuse l'écriture sans session ouverte | `RecordCashMovementHandlerTests`, `EfSalesStoreTests` | ACTIF |
| `CashJournalHandler` | `UTech.Application/Features/Cash` | Autorise `ViewCurrentCashJournal` et demande le journal borné à la date métier courante | `CashJournalHandlerTests`, `EfSalesStoreTests` | ACTIF |
| `SalesPerformanceReport`, `GetSalesPerformanceHandler` | `UTech.Application/Features/Reports` | Protège les indicateurs par `ViewSalesHistory`, calcule la période précédente de même durée et expose CA, évolution et panier moyen | `GetSalesPerformanceHandlerTests`, `EfSalesStoreTests` | ACTIF |
| `SalesReportCategory`, `TopSellingProductsQuery`, `TopSellingProductsSort`, `TopSellingProduct`, `GetTopSellingProductsHandler` | `UTech.Application/Features/Reports` | Autorise le classement Owner, valide période/catégorie/genre, renvoie les dix premiers produits ou variantes triés par quantité ou CA | `GetTopSellingProductsHandlerTests`, `EfSalesStoreTests` | ACTIF |
| `ReceiptDocument`, `ReceiptBlock`, `ReceiptTextBlock`, `ReceiptColumnsBlock`, `ReceiptSeparatorBlock`, `ReceiptBarcodeBlock`, `ReceiptCutBlock`, `ReceiptTextAlignment`, `ReceiptTextStyle`, `ReceiptShopData`, `ReceiptLineData`, `ReceiptPaymentData`, `ReceiptSaleData`, `ReceiptLabels`, `SalePriceTier` | `UTech.Application/Features/Sales` | Modèle typé du ticket, statuts duplicata/annulation et niveau de prix persisté, indépendant des périphériques | `ReceiptDocumentBuilderTests`, `EfSalesStoreTests`, `ReceiptPrintingTests` | ACTIF |
| `ReceiptDocumentBuilder`, `TextPreviewRenderer` | `UTech.Application/Features/Sales` | Construit le ticket standard et le rend en aperçu monospace sur largeur configurable | `ReceiptDocumentBuilderTests` (golden 42/48 colonnes) | ACTIF |
| `PrinterSettings`, `PrinterSettingsHandler`, `TestReceiptPrinterHandler` | `UTech.Application/Features/Printing` | Valide et persiste les paramètres imprimante; protège l'impression de test par `ManageShopSettings` | `PrinterSettingsHandlerTests`, `TestReceiptPrinterHandlerTests`, `PrinterSettingsViewModelTests` | ACTIF |
| `ReceiptPrintData`, `ReceiptPrintOutcome`, `PrintSaleReceiptHandler` | `UTech.Application/Features/Printing` | Autorise `ReprintCurrentTicket`, prépare aperçu/duplicata à partir du ticket persisté et journalise les réimpressions | `PrintSaleReceiptHandlerTests` | ACTIF |
| `PrintCashReportHandler` | `UTech.Application/Features/Printing` | Autorise et imprime bordereau/récapitulatif avec paramètres thermiques et aperçu si aucune imprimante n'est configurée | `PrintCashReportHandlerTests` | ACTIF |
| `IInvoiceStore`, `IInvoicePdfRenderer`, `IInvoiceFileDelivery` | `UTech.Application/Abstractions` | Ports de facture SQLite, rendu PDF et livraison locale Enregistrer sous/ouverture | `IssueInvoiceHandlerTests`, `EfSalesStoreTests`, `SalesOperationsViewModelTests` | ACTIF |
| `IShopLogoStore` | `UTech.Application/Abstractions` | Lit et persiste le logo de facture configuré par le Propriétaire | `ShopLogoHandlerTests`, `InitialMigrationTests` | ACTIF |
| `InvoiceCustomerDetails`, `InvoiceLine`, `InvoicePayment`, `InvoiceData`, `InvoiceDocument`, `InvoicePdfFile` | `UTech.Application/Features/Invoices` | Données client assainies et instantanés immuables de facture/document/PDF | `IssueInvoiceHandlerTests`, `InvoiceTextSanitizerTests`, `InvoicePdfGoldenTests` | ACTIF |
| `AmountToWordsFr`, `InvoiceTextSanitizer`, `IssueInvoiceHandler` | `UTech.Application/Features/Invoices` | Convertit un montant Ariary en lettres, assainit les champs client, vérifie les droits et orchestre l'émission PDF | `AmountToWordsFrTests`, `InvoiceTextSanitizerTests`, `InvoicePermissionTests`, `IssueInvoiceHandlerTests` | ACTIF |
| `ShopLogoHandler` | `UTech.Application/Features/Invoices` | Autorise la gestion Propriétaire et valide le type/taille du logo boutique | `ShopLogoHandlerTests` | ACTIF |
| `InventoryQuery`, `StockMovementQuery`, modèles paginés et `RecordStockMovementCommand` | `UTech.Application/Features/Inventory` | Filtres, résultats d'inventaire/historique et commande de réception ou d'ajustement motivé | `InventoryHandlerTests`, `EfInventoryStoreTests` | ACTIF |
| `InventoryHandler` | `UTech.Application/Features/Inventory` | Exige `ManageInventory`, valide les opérations, l'historique et les alertes stock bas | `InventoryHandlerTests` | ACTIF |

## Infrastructure

| Symbole | Fichier / projet | Rôle | Tests | Statut |
|---|---|---|---|---|
| `UTechDbContext` | `UTech.Infrastructure/Persistence` | Contexte EF Core et seeds de référentiels | `InitialMigrationTests` | ACTIF |
| `UTechDbContextFactory` | `UTech.Infrastructure/Persistence` | Construction du contexte pour les outils EF | migration `InitialReferences` | ACTIF |
| `SqliteConnectionInterceptor` | `UTech.Infrastructure/Persistence` | Applique WAL, synchronous FULL, clés étrangères et busy timeout de 5 000 ms à chaque ouverture EF | `SqliteConnectionInterceptorTests` | ACTIF |
| `AuditLog` | `UTech.Infrastructure/Persistence/Entities` | Événements d'authentification sans données de mot de passe | `EfIdentityStoreTests` | ACTIF |
| `SizeScale`, `Size`, `Category`, `Color`, `PaymentMethod`, `ShopSettings` | `UTech.Infrastructure/Persistence/Entities` | Entités persistées et référentiels initiaux | `InitialMigrationTests` | ACTIF |
| `Pbkdf2PasswordHasher` | `UTech.Infrastructure/Security` | PBKDF2-SHA256, sel aléatoire 16 octets, ≥ 600 000 itérations et comparaison constante | `Pbkdf2PasswordHasherTests` | ACTIF |
| `EfIdentityStore` | `UTech.Infrastructure/Persistence` | Persistance transactionnelle des comptes, protections du dernier Propriétaire actif et audit | `EfIdentityStoreTests` | ACTIF |
| `EfReferenceDataStore` | `UTech.Infrastructure/Persistence` | Lecture et sauvegarde auditée des catégories, tailles, couleurs et modes de paiement | `EfReferenceDataStoreTests` | ACTIF |
| `EfCatalogStore` | `UTech.Infrastructure/Persistence` | Recherche/pagine les seules données actives ; crée le catalogue et désactive produit/variantes avec audit transactionnel | `EfCatalogStoreTests`, `ProductLifecycleStoreTests` | ACTIF |
| `ProductImageStorage` | `UTech.Infrastructure/Images` | Recadre au carré centré, redimensionne et stocke localement les JPEG et miniatures | `ProductImageStorageTests` | ACTIF |
| `EfInventoryStore` | `UTech.Infrastructure/Persistence` | Met à jour le stock et ajoute mouvement/audit dans une transaction ; sert l'historique et les alertes | `EfInventoryStoreTests` | ACTIF |
| `EfCartDiscountPolicyStore` | `UTech.Infrastructure/Persistence` | Lit le plafond vendeur depuis le réglage unique de la boutique | `EfCartDiscountPolicyStoreTests` | ACTIF |
| `NumberCounter` | `UTech.Infrastructure/Persistence/Entities` | Compteurs atomiques des codes produit, EAN internes, tickets et factures | `EfCatalogStoreTests`, `EfSalesStoreTests` | ACTIF |
| `InitialReferences` | `UTech.Infrastructure/Persistence/Migrations` | Création du schéma et insertion des référentiels initiaux | `InitialMigrationTests` | ACTIF |
| `ManageReferenceData` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute `Sizes.IsActive` sans modifier les migrations antérieures | `InitialMigrationTests` | ACTIF |
| `CreateCatalogProducts` | `UTech.Infrastructure/Persistence/Migrations` | Crée produits, variantes, contraintes uniques et table `Counters` | `EfCatalogStoreTests`, `InitialMigrationTests` | ACTIF |
| `StoreProductImages` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute les chemins relatifs de l'image et de la miniature sans modifier les migrations antérieures | `InitialMigrationTests` | ACTIF |
| `AddProductWholesalePrice` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute le prix de gros et migre les produits existants au prix de détail | `EfCatalogStoreTests`, `InitialMigrationTests` | ACTIF |
| `RecordStockMovements`, `AllowConfiguredNegativeStock` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute le journal append-only et autorise le stock négatif uniquement si le réglage boutique le permet | `EfInventoryStoreTests`, `InitialMigrationTests` | ACTIF |
| `CashSessionRecord`, `CashRemittanceRecord`, `SaleRecord`, `SaleLineRecord`, `PaymentRecord`, `SaleCancellationRecord`, `CashMovementRecord` | `UTech.Infrastructure/Persistence/Entities` | Sessions, remise séparée avec confirmation Propriétaire, ventes/paiements, annulation et mouvements espèces | `EfSalesStoreTests`, `EfCashRemittanceStoreTests` | ACTIF |
| `EfSalesStore` | `UTech.Infrastructure/Persistence` | Vente et séquence ticket atomiques, validation stock/prix/modes, annulation append-only, remboursement et historique | `EfSalesStoreTests` | ACTIF |
| `EfSalesReportStore` | `UTech.Infrastructure/Persistence` | Agrège les ventes `Completed` par période et classe par produit/variante avec filtres de période, catégorie et genre | `EfSalesStoreTests` | ACTIF |
| `EfCashSessionStore` | `UTech.Infrastructure/Persistence` | Journal du jour, ouverture/clôture, remise et mouvements signés transactionnels avec audit BR-53…58 | `EfSalesStoreTests` | ACTIF |
| `EfCashRemittanceStore` | `UTech.Infrastructure/Persistence` | Liste les versements en attente et persiste confirmation Propriétaire + audit atomiquement | `EfCashRemittanceStoreTests` | ACTIF |
| `EfCashSessionHistoryStore` | `UTech.Infrastructure/Persistence` | Lit les sessions avec ouverture, clôture, écart et réception de remise, filtrées et paginées pour le registre propriétaire | `EfCashSessionHistoryStoreTests` | ACTIF |
| `EfReceiptStore` | `UTech.Infrastructure/Persistence` | Lit tickets et tarifs instantanés depuis SQLite selon BR-52, autorise les annulés au Propriétaire et journalise les réimpressions | `EfSalesStoreTests` | ACTIF |
| `ReceiptCodePage`, `ReceiptTextSanitizer`, `EscPosRenderer` | `UTech.Infrastructure/Printing` | Configure l'index ESC/POS et l'encodage mono-octet, neutralise/convertit le texte et rend le document en octets ESC/POS | `ReceiptPrintingTests` (golden hex et texte hostile) | ACTIF |
| `EfPrinterSettingsStore` | `UTech.Infrastructure/Persistence` | Lit et persiste les réglages de l'imprimante thermique dans `ShopSettings` | `InitialMigrationTests` (migration SQLite et aller-retour) | ACTIF |
| `RawSpoolerTransport`, `WindowsPrinterCatalog`, `EscPosReceiptPrinter`, `MemoryReceiptPrinter`, `MemoryReceiptPrintJob` | `UTech.Infrastructure/Printing` | Énumère les files et envoie les octets RAW via une frontière Winspool testable sans matériel | `ReceiptPrintingTests`, `RawSpoolerTransportTests`; seuls les P/Invoke sont testés à l'achat | ACTIF |
| `IWinspoolApi`, `NativeWinspoolApi` | `UTech.Infrastructure/Printing` | Isole les appels Winspool de l'adaptateur natif pour tester l'ordre, les échecs et les handles | `RawSpoolerTransportTests`; P/Invoke « testé à l'achat » | ACTIF |
| `SqliteCashSessionBackup`, `SqliteDatabaseBackup` | `UTech.Infrastructure/Persistence` | Sauvegarde SQLite après clôture et mécanisme de copie partagé avec les sauvegardes pré-migration | `EfSalesStoreTests`, `SqliteMigrationCoordinatorTests` | ACTIF |
| `EfNumberSequence` | `UTech.Infrastructure/Persistence` | Compteurs ticket/facture annuels transactionnels sans réutilisation après commit | `EfSalesStoreTests` | ACTIF |
| `InvoiceRecord`, `InvoiceLineRecord`, `InvoicePaymentRecord` | `UTech.Infrastructure/Persistence/Entities` | Entête, lignes et paiements d'une facture unique liée à une vente | `InvoicePersistenceTests`, `EfSalesStoreTests` | ACTIF |
| `ShopSettings.InvoiceLogoBytes`, `InvoiceRecord.ShopLogoBytes` | `UTech.Infrastructure/Persistence/Entities` | Stocke le logo de la boutique et son instantané immuable par facture | `InitialMigrationTests`, `EfSalesStoreTests` | ACTIF |
| `EfShopLogoStore` | `UTech.Infrastructure/Persistence` | Persiste le logo courant de boutique dans SQLite | `InitialMigrationTests` | ACTIF |
| `EfInvoiceStore` | `UTech.Infrastructure/Persistence` | Crée/retrouve les factures dans la transaction de séquence, contrôle la portée vendeur et journalise émission/réimpression | `InvoicePersistenceTests`, `EfSalesStoreTests` | ACTIF |
| `AddInvoices` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute les tables facture/lignes/paiements, index unique vente/numéro et contraintes sans modifier les migrations antérieures | `InvoicePersistenceTests`, `EfSalesStoreTests` | ACTIF |
| `PersistInvoiceLogo` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute le logo BLOB à la boutique et l'instantané BLOB par facture sans altérer les migrations antérieures | `InitialMigrationTests` | ACTIF |
| `QuestPdfInvoiceRenderer` | `UTech.Infrastructure/Printing` | Rend une facture PDF A4 sans TVA, avec image de logo optionnelle, champs conditionnels et montant en lettres, QuestPDF Community | `InvoicePdfGoldenTests` | ACTIF |
| `SqliteMigrationCoordinator` | `UTech.Infrastructure/Persistence` | Sauvegarde la base SQLite avant les migrations en attente et restaure le snapshot si la migration échoue | `SqliteMigrationCoordinatorTests` | ACTIF |
| `AddSalesAndCashSessions` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute le schéma caisse/ventes/paiements/annulations/mouvements sans modifier les migrations livrées | `EfSalesStoreTests` | ACTIF |
| `CloseCashSession` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute les champs d'instantané de clôture à la session sans modifier les migrations livrées | `EfSalesStoreTests` | ACTIF |
| `PersistCashRemittance` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute la table de versement liée de façon unique à la session | `EfSalesStoreTests` | ACTIF |
| `ConfirmCashRemittance` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute les colonnes d'identité/date de réception et leur contrainte de cohérence sans modifier les migrations précédentes | `EfCashRemittanceStoreTests` | ACTIF |
| `ConfigureReceiptPrinter` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute les colonnes de paramètres d'imprimante à `ShopSettings` sans modifier les migrations précédentes | `InitialMigrationTests` | ACTIF |
| `PersistSalePriceTier` | `UTech.Infrastructure/Persistence/Migrations` | Ajoute `SaleLines.PriceTier` avec la valeur historique Retail par défaut pour reconstruire les tickets | `EfSalesStoreTests`, `InitialMigrationTests` | ACTIF |

## Desktop

| Symbole | Fichier / projet | Rôle | Tests | Statut |
|---|---|---|---|---|
| `Strings` | `UTech.Desktop/Resources` | Accès centralisé aux ressources UI françaises | `StringsTests` | ACTIF |
| `App`, `MainWindow`, `AllFilterComboBoxStyle` | `UTech.Desktop` | Composition de l'hôte et fenêtre WPF; filtres partagés avec valeur par défaut « Tous » et libellés accessibles | `StringsTests`, `ArchitectureRulesTests` | ACTIF |
| `NavigationPage`, `NavigationItem` | `UTech.Desktop/Shell` | Identifiant et libellé d'une page de navigation du shell | `NavigationServiceTests` | ACTIF |
| `NavigationService` | `UTech.Desktop/Shell` | Filtre les pages avec `IAuthorizationService` et choisit l'accueil selon les permissions; Journal du jour accessible au Vendeur et au Propriétaire | `NavigationServiceTests` | ACTIF |
| `ShellViewModel` | `UTech.Desktop/Shell` | Menu par permission, accueil selon le rôle, identité affichée, état réel de session et alerte datée avec accès à la clôture | `NavigationServiceTests`, `SalesOperationsViewModelTests.InitializePreviousDaySession_ShowsAlertAndBlocksOpeningAndCheckout`, `ArchitectureRulesTests.Shell_ShowsPreviousSessionWarningAndCloseNowAction` | ACTIF |
| `PageVisibilityConverter` | `UTech.Desktop/Shell` | Affiche le contenu correspondant à la page active du shell | `NavigationServiceTests` | ACTIF |
| `WindowsThemeManager` | `UTech.Desktop/Shell` | Applique les palettes claire/sombre locales depuis le réglage de thème Windows et suit ses changements | `WindowsThemeManagerTests`, `ArchitectureRulesTests` | ACTIF |
| `Theme.xaml` | `UTech.Desktop/Resources/Styles` | Palettes sémantiques WPF claire/sombre; seul fichier XAML autorisé à définir les couleurs littérales | `ArchitectureRulesTests.Xaml_UsesThemeResourcesInsteadOfLiteralColors`, `ArchitectureRulesTests.Theme_DeclaresLightAndDarkPalettesForShellBrushes` | ACTIF |
| `StatusMessage`, `StatusMessageKind` | `UTech.Desktop/Controls` | Message d'information, succès ou erreur avec icône et contraste clair/sombre issus des ressources de thème | `ArchitectureRulesTests.StatusMessages_UseTheSharedThemedControlAndIcons` | ACTIF |
| `AuthCard` | `UTech.Desktop/Controls`, `Resources/Styles/AuthCard.xaml` | Carte d'authentification centrée (420 px, minimum 320 px), marque, nom boutique et brosses du thème partagés par Connexion et première configuration | `ArchitectureRulesTests.AuthenticationScreens_UseSharedCenteredAuthCardAndNoFormScrolling` | ACTIF |
| `AuthenticationErrorMessageFormatter` | `UTech.Desktop/Features/Identity` | Messages localisés d'identifiants invalides, compte inactif et verrouillage avec durée pour Connexion et l'autorisation de remise | `AuthenticationErrorMessageFormatterTests`, `MainWindowViewModelTests` | ACTIF |
| `MainWindowViewModel` | `UTech.Desktop/Features/Identity` | Assistant de création en deux étapes avec validation réactive, connexion et messages localisés, gestion des comptes, changement de mot de passe forcé, verrouillage | `MainWindowViewModelTests` | ACTIF |
| `UsersView` | `UTech.Desktop/Features/Identity` | Page dédiée de gestion des comptes propriétaire : création, rôle, réinitialisation de mot de passe et désactivation; les champs secrets sont effacés selon les changements du ViewModel | `ArchitectureRulesTests.UsersPage_IsMappedAndSeparatesUserManagementFromMainWindow`, `MainWindowViewModelTests`, recette Windows à effectuer | ACTIF |
| `SalesReportViewModel`, `TopSellingProductRow` | `UTech.Desktop/Features/Reports` | Tableau de bord: filtres de période/catégorie/genre, classement quantité/CA et variante, formatage français | `SalesReportViewModelTests` | ACTIF |
| `DashboardView` | `UTech.Desktop/Features/Reports` | Page dédiée au tableau de bord propriétaire avec indicateurs M5-02 et classement M5-03 filtrable | `ArchitectureRulesTests.DashboardPage_IsMappedAndSeparatesSalesReportFromMainWindow`, `SalesReportViewModelTests`, recette Windows à effectuer | ACTIF |
| `ReferenceDataViewModel` | `UTech.Desktop/Features/ReferenceData` | Chargement et gestion des quatre listes de référentiels pour le Propriétaire | `MainWindowViewModelTests` | ACTIF |
| `CatalogProductViewModel` | `UTech.Desktop/Features/Catalog` | Pilote la création Propriétaire en quatre étapes, prévisualise l'image et affiche les références générées après succès; stock initial nul | `CatalogProductViewModelTests`, `MainWindowViewModelTests` | ACTIF |
| `ProductListViewModel` | `UTech.Desktop/Features/Catalog` | Recherche temporisée, filtres, pagination et variantes actives réutilisés par la page Produits et l'écran Caisse ; désactivation confirmée réservée au Propriétaire | `ProductListViewModelTests`, `MainWindowViewModelTests` | ACTIF |
| `ProductsView` | `UTech.Desktop/Features/Catalog` | Page dédiée au catalogue et au parcours de création en quatre étapes; variantes en lecture seule pour le Vendeur | `ArchitectureRulesTests.ProductsPage_IsMappedAndSeparatesCatalogFromMainWindow`, recette Windows à effectuer | ACTIF |
| `InventoryViewModel`, `InventoryMovementRow` | `UTech.Desktop/Features/Inventory` | Modèle réutilisé par la page Stock dédiée : filtre stock bas, réception, ajustement motivé et historique paginé, réservé au Propriétaire | `InventoryViewModelTests`, `MainWindowViewModelTests`, `ArchitectureRulesTests.StockPage_IsMappedAndSeparatesInventoryFromMainWindow` | ACTIF |
| `StockView` | `UTech.Desktop/Features/Inventory` | Page dédiée d'inventaire, mouvements et historique, réservée au Propriétaire; le Vendeur n'a pas la permission `ManageInventory` | `ArchitectureRulesTests.StockPage_IsMappedAndSeparatesInventoryFromMainWindow`, recette Windows à effectuer | ACTIF |
| `PosCartViewModel`, `PosCartLineViewModel` | `UTech.Desktop/Features/Sales` | Panier de caisse, quantités bornées par stock, prix de gros affiché à partir de trois unités regroupées par produit, remises par ligne/globales et totaux calculés par le Domain | `PosCartViewModelTests`, `MainWindowViewModelTests` | ACTIF |
| `CashierViewModel` | `UTech.Desktop/Features/Sales` | Composition de la Caisse, accès aux remises par rôle, authentification ponctuelle du Propriétaire sous le plafond Vendeur, cinq paniers en attente maximum et assistant de clôture en trois étapes | `PosCartViewModelTests`, `SalesOperationsViewModelTests` | ACTIF |
| `CashierView`, `CashierShortcutResolver` | `UTech.Desktop/Features/Sales` | Écran Caisse à deux colonnes, catalogue et panier à défilement interne, raccourcis clavier, blocage à caisse fermée et panneaux de mouvement/clôture | `PosCartViewModelTests`, `ArchitectureRulesTests.CashierPage_IsMappedAndContainsSaleEntryAndCheckout`, démarrage manuel Windows | ACTIF |
| `PaymentEntryViewModel`, `PaymentDialogViewModel`, `PaymentWindow` | `UTech.Desktop/Features/Sales` | Fenêtre de paiement mixte, montant remis/rendu, référence et demande de facture A4 | `PaymentDialogViewModelTests`, `StringsTests` | ACTIF |
| `SalesOperationsViewModel`, `CashDenominationCountViewModel` | `UTech.Desktop/Features/Sales` | Modèle réutilisé par le Journal dédié et la Caisse : journal/mouvements, alerte de session antérieure, clôture, paniers en attente, impression des rapports/tickets et émission PDF | `SalesOperationsViewModelTests`, `PaymentDialogViewModelTests` | ACTIF |
| `CashJournalView` | `UTech.Desktop/Features/Sales` | Page dédiée du journal de la caisse courante : totaux, tickets, émissions de facture et impression du récapitulatif | `ArchitectureRulesTests.CashJournalPage_IsMappedAndSeparatesJournalFromMainWindow`, `ShellAndJournal_ExposeCashOpeningAndClosingActions`, recette Windows à effectuer | ACTIF |
| `SalesHistoryView` | `UTech.Desktop/Features/Sales` | Page propriétaire dédiée aux filtres, à l'historique/détail des ventes, aux factures et à l'annulation confirmée | `ArchitectureRulesTests.SalesHistoryPage_IsMappedAndSeparatesHistoryFromMainWindow`, recette Windows à effectuer | ACTIF |
| `InvoiceCustomerWindow`, `LocalInvoiceFileDelivery` | `UTech.Desktop/Features/Invoices` | Saisie française du client et sauvegarde locale puis ouverture du PDF par l'application Windows par défaut | `SalesOperationsViewModelTests` | ACTIF |
| `ShopLogoViewModel` | `UTech.Desktop/Features/Invoices` | Expose l'état de configuration du logo, l'enregistrement et le retrait dans les Paramètres propriétaire | `ShopLogoViewModelTests` | ACTIF |
| `CashSessionHistoryViewModel` | `UTech.Desktop/Features/Sales` | Filtres date/vendeur, navigation paginée et état du registre propriétaire des caisses et remises | `CashSessionHistoryViewModelTests` | ACTIF |
| `CashSessionsView` | `UTech.Desktop/Features/Sales` | Page dédiée propriétaire des sessions, filtres/historique paginé et confirmation des versements en attente (BR-57) | `ArchitectureRulesTests.CashSessionsPage_IsMappedAndSeparatesRemittancesAndHistoryFromMainWindow`, `CashSessionHistoryViewModelTests`, recette Windows à effectuer | ACTIF |
| `PrinterSettingsViewModel` | `UTech.Desktop/Features/Printing` | Charge les files Windows et réglages; enregistre et lance une page test EAN-13 réservée au Propriétaire | `PrinterSettingsViewModelTests`, `MainWindowViewModelTests` | ACTIF |
| `CatalogColorChoice`, `CatalogSizeChoice` | `UTech.Desktop/Features/Catalog` | Sélections de couleurs et tailles dans la matrice de variantes | `CatalogProductViewModelTests` | ACTIF |

## Composants planifiés

| Symbole | Rôle | Statut |
|---|---|---|
| `SqliteBackupService` | Sauvegarde/restauration SQLite | PLANIFIÉ |

## Journal des suppressions

| Date | Symbole supprimé | Raison |
|---|---|---|
| 2026-11-03 | Fichiers `Class1.cs` et `UnitTest1.cs` des modèles | Squelettes vides générés, remplacés par des composants utilisés et testés |
