---
title: 10 — Roadmap et backlog
tags: [u-tech, roadmap, backlog, jalons]
status: draft-v1
---

# 10 — Roadmap et backlog

Retour : [[00-INDEX]] · Règles : [[AGENTS]] · Tests : [[08-Strategie-de-Tests]]

> [!important] Mode de travail
> **Un jalon à la fois.** Un jalon est terminé quand tous ses critères d'acceptation sont verts **et** `scripts/verify.ps1` est VERT. L'agent n'entame pas le jalon suivant sans validation du Propriétaire du projet. Taille : S (≈ ½ jour) · M (≈ 1–2 jours) · L (≈ 3+ jours).

```mermaid
flowchart LR
  M0[M0 Fondations] --> M1[M1 Référentiels · Produits · Stock]
  M1 --> M2[M2 Caisse & ventes]
  M2 --> M3[M3 Sessions de caisse & remise]
  M3 --> M4[M4 Impression & factures]
  M4 --> M5[M5 Dashboard & rapports]
  M5 --> M6[M6 Sauvegarde · Installateur · Recette]
```

## M0 — Fondations *(socle technique, aucune fonctionnalité visible)*

- [ ] M0-01 Dépôt Git, `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `BannedSymbols.txt` ([[13-Socle-technique-config]]) — S
- [ ] M0-02 Solution `UTech.slnx` + 4 projets + 5 projets de tests ([[09-Guides-Installation]] §4) — S
- [ ] M0-03 `scripts/verify.ps1` (format, build `-warnaserror`, tests, couverture, seuils) — M
- [ ] M0-04 Tests d'architecture (couches, API bannies, nommage) — S
- [ ] M0-05 Domain : `Money`, `Result/Error`, `Entity`, `Sku`, `InternalBarcode` (**TDD**, vecteurs EAN) — M
- [ ] M0-06 `UTechDbContext` + intercepteur PRAGMA + 1ʳᵉ migration (référentiels + seeds) + fixture de test SQLite — M
- [ ] M0-07 `IBusinessClock` (TimeProvider + Indian/Antananarivo) + `INumberSequence` — S
- [ ] M0-08 Hôte (`Host`), DI, Serilog, instance unique, gestionnaire d'erreurs global, `Strings.resx`, `ThemeMode` — M
- [ ] M0-09 `Pbkdf2PasswordHasher` + `IAuthorizationService` + matrice de permissions (test paramétré) — M
- [ ] M0-10 `docs/CODE-REGISTRY.md` initialisé à partir de [[12-CODE-REGISTRY]] — S

**Acceptation M0** : `verify.ps1` VERT ; l'application démarre sur une fenêtre vide thémée ; la base se crée et se migre ; **aucun** `HttpClient`/`DateTime.Now` possible (le build casse si on en écrit un) ; 100 % des vecteurs EAN passent.

## M1 — Référentiels, produits, stock

- [x] M1-01 Assistant de première exécution (Propriétaire + boutique) + connexion/déconnexion/verrouillage — M
- [x] M1-02 Gestion des comptes (créer, désactiver, réinitialiser, dernier Propriétaire protégé BR-60) — M
- [x] M1-03 Référentiels : catégories ↔ tailles, tailles, couleurs, modes de paiement — M
- [x] M1-04 Création produit + variantes + génération **code produit/SKU/EAN** (une transaction) — L
- [x] M1-05 Images produit (sélection, recadrage, miniature, stockage relatif) — M
- [x] M1-06 Liste produits : recherche instantanée, filtres, pagination — M
- [x] M1-07 Stock : réception, ajustement avec motif, historique, invariant BR-44, alertes stock bas — L
- [x] M1-08 Désactivation produit/variante (BR-45) — S

**Acceptation M1** : créer « T-shirt coton » (cat. TSH) en 3 couleurs × 5 tailles → 15 variantes aux SKU/EAN uniques ; impossible d'ajouter la taille `42` (chaussures) à un T-shirt ; `QuantityOnHand = Σ mouvements` partout ; le Vendeur voit les produits en **lecture seule**.

## M2 — Caisse et ventes

- [x] M2-01 Écran Caisse : recherche/scan, grille, sélecteur de variantes — L
- [x] M2-02 Panier, quantités, remise (plafond vendeur BR-04) — M
- [x] M2-03 Fenêtre d'encaissement : espèces + monnaie, mobile money + référence, paiement mixte — L
- [x] M2-04 `CompleteSaleHandler` **atomique** + numéro de ticket sans trou (BR-09/10) — L
- [x] M2-05 Panier en attente (BR-13) — S
- [x] M2-06 Annulation par le Propriétaire + remise en stock + audit (BR-30…36) — M
- [x] M2-07 Historique des ventes (Propriétaire) — M

**Vérification** : M2-03…M2-07 sont couverts par les tests de paiement, vente SQLite transactionnelle, reprise du panier, annulation/remboursement, autorisations, filtres et détail d'historique. La recette manuelle (dont la vente en < 10 s au clavier) n'a pas été exécutée dans cette session.

**Acceptation M2** : vente complète en < 10 s au clavier ; deux ventes simultanées sur la dernière pièce → une seule passe ; exception avant COMMIT → rien d'écrit ; le Vendeur n'a **aucun** moyen d'annuler (test + UI) ; annulation remet bien le stock.

## M3 — Sessions de caisse, journal, remise d'argent

- [x] M3-01 Ouverture de caisse + fond (BR-50), blocage des ventes si fermée (BR-01), alerte session de la veille (BR-53) — M
- [x] M3-02 Journal du jour : colonnes « À remettre » + cumul + autres modes (BR-52, §5.3) — L
- [x] M3-03 `CashDueCalculator` (exemple chiffré de [[04-Regles-Metier]] §5.2 en test) — M
- [x] M3-04 Mouvements de caisse (BR-58) — S
- [x] M3-05 Clôture : décompte des billets, écart, motif, fond laissé, remise (BR-54…56) — L
- [x] M3-06 Confirmation de réception par le Propriétaire + badge (BR-57) — S
- [x] M3-07 Écran Caisses et versements (Propriétaire) — M

**Acceptation M3** : le scénario chiffré (fond 20 000 → à remettre **91 000 Ar**, écart −1 000) est reproduit à l'identique dans un test d'intégration ; session clôturée = immuable ; le Vendeur ne voit que le journal du jour.

**Vérification M3-01 et M3-03** : les tests couvrent l'ouverture avec fond, le refus de vente sans session, l'alerte et le blocage face à une session antérieure, sa clôture depuis l'écran Caisse, ainsi que l'exemple de calcul de §5.2 (20 000 Ar de fond, 112 000 Ar attendus, écart −1 000 Ar et remise 91 000 Ar). La recette manuelle Windows n'a pas été exécutée.

**Vérification M3-02** : le journal lit uniquement la session ouverte de la date métier courante, affiche les ventes et statuts, le montant espèces et son cumul par ticket, les paiements non-espèces par mode, les totaux de vente, annulations, mouvements et espèces attendues. Les tests Application vérifient l'autorisation vendeur et la date métier; les tests SQLite vérifient la portée de session et les agrégats. Le registre propriétaire multi-sessions/dates et vendeurs reste prévu en M3-07.

**Vérification M3-04** : les tests Application couvrent l'autorisation, la validation montant/motif et le refus sans session. Les tests SQLite couvrent les trois types, leurs signes, la persistance transactionnelle, l'audit, le recalcul du journal et le refus après clôture. L'écran Caisse présente les actions au Vendeur et au Propriétaire et actualise le journal après saisie. `verify.ps1` est VERT (335 tests, 0 échec). La recette manuelle Windows est décrite dans [[05-Ecrans-et-UX]] mais n'a pas été exécutée.

**Vérification M3-05** : l'écran Caisse décompte les billets par coupure et prévisualise les espèces attendues, l'écart et la remise; un motif est exigé si l'écart n'est pas nul. La clôture fige la session, écrit une remise distincte et l'audit dans la transaction, puis déclenche une sauvegarde SQLite post-commit. L'aperçu du bordereau comprend les totaux, les tickets et les lignes de signature, et peut être imprimé par la boîte de dialogue Windows. Les tests SQLite reproduisent l'exemple de §5.2 (20 000 Ar de fond, 112 000 Ar attendus, 111 000 Ar comptés, écart −1 000 Ar, remise 91 000 Ar), vérifient l'immuabilité après clôture et rouvrent le snapshot sauvegardé pour contrôler la session et la remise. `verify.ps1` est VERT : 346 tests, 0 échec; couverture Domain/App/Infra/Desktop : 96,3 % / 97,8 % / 96,2 % / 81,8 %. La recette manuelle et l'impression sur une imprimante physique ne sont pas exécutées.

**Vérification M3-06** : `ConfirmRemittance` protège lecture et confirmation côté Application; le Vendeur est refusé avant tout accès au store. La confirmation enregistre ensemble Propriétaire et date UTC, plus un audit dans la même transaction. Les tests SQLite couvrent la liste des seuls versements en attente, la confirmation, le refus d'une seconde confirmation, l'identifiant inconnu, le rollback si l'audit échoue et la migration d'un versement existant. L'écran principal affiche au Propriétaire le nombre et les lignes en attente, et actualise la liste après confirmation ou clôture; les tests ViewModel confirment l'absence d'accès vendeur. `verify.ps1` est VERT : 362 tests, 0 échec; couverture Domain/App/Infra/Desktop : 96,3 % / 97,8 % / 96,1 % / 82,0 %. La recette manuelle Windows n'a pas été exécutée.

**Vérification M3-07** : le panneau « Caisses et versements » est affiché selon `ViewSalesHistory`; le Vendeur est refusé dans le handler avant la lecture du store. Le registre SQLite réel inclut sessions ouvertes et clôturées, filtre par dates et utilisateur d'ouverture, trie par date métier puis heure/id décroissants, et pagine par 25. Les lignes montrent les montants de clôture, l'écart et son motif, ainsi que l'état du versement, la date UTC et le Propriétaire confirmateur. Tests Application, SQLite et ViewModel ajoutés; aucune migration n'est nécessaire. `verify.ps1` est VERT : 371 tests, 0 échec; couverture Domain/App/Infra/Desktop : 96,3 % / 97,2 % / 96,1 % / 82,1 %. Aucun fichier source orphelin. La recette manuelle Windows reste à effectuer.

## M4 — Impression et factures

- [x] M4-01 `ReceiptDocument` + `ReceiptDocumentBuilder` + `TextPreviewRenderer` + golden files 42/48 col. — M
- [x] M4-02 `EscPosRenderer` (golden bytes), `ReceiptTextSanitizer`, page de codes — L
- [x] M4-03 `RawSpoolerTransport` + `MemoryReceiptPrinter` + écran Paramètres imprimante + page de test — M
- [x] M4-04 Impression automatique du ticket après COMMIT + « Réimprimer » + échec géré (BR-11) — M
- [x] M4-05 Facture A4 PDF (numérotation BR-21, total en lettres `AmountToWordsFr`) — L
- [x] M4-06 Bordereau de remise + récapitulatif de fin de journée — M

**Acceptation M4** : aperçu = golden file ; chaînes hostiles neutralisées ; imprimante en erreur → vente conservée ; facture avec NIF/STAT et total en lettres exact. *(Test sur matériel réel reporté à l'achat — checklist [[09-Guides-Installation]] §9.)*

**Vérification M4-01** : le modèle typé, le builder et l'aperçu texte couvrent les tickets de référence à 42 et 48 colonnes, les désignations longues, les paiements non espèces, les champs optionnels et les largeurs invalides. Le formatage Ariary partagé utilise des espaces insécables et sert également au bordereau de remise. `verify.ps1` est VERT : 386 tests, 0 échec; couverture Domain/Application/Infrastructure/Desktop : 96,4 % / 96,5 % / 96,1 % / 82,0 %; aucun fichier source orphelin. Aucun écran de ticket ni impression physique n'est inclus ou testé; l'assainissement ESC/POS reste en M4-02.

**Vérification M4-02** : le rendu ESC/POS est couvert par le golden hex de l'initialisation, de l'index de page configurable, des accents PC858, de l'alignement, du gras et des colonnes. Les tests confirment la suppression des contrôles ESC/C1, le remplacement des caractères absents de l'encodage, la troncature et le refus des encodages multi-octets. `verify.ps1` est VERT : 391 tests, 0 échec; couverture Domain/Application/Infrastructure/Desktop : 96,4 % / 96,5 % / 95,8 % / 82,0 %; aucun fichier source orphelin. Le spooler, les réglages UI et le test matériel restent hors de ce jalon.

**Vérification M4-03** : les réglages imprimante sont validés et protégés par `ManageShopSettings`, persistés par une migration additive et testés en aller-retour sur SQLite réel, y compris depuis le schéma précédent. Le panneau Paramètres est propriétaire seulement; la page mémoire couvre l'encodage, l'EAN-13, la coupe, le transport d'octets et les erreurs. Depuis M4-04, `RawSpoolerTransport` et `WindowsPrinterCatalog` sont testés derrière `IWinspoolApi` avec un faux; seule la classe P/Invoke `NativeWinspoolApi` reste à 0 % (« testé à l'achat »), car aucun périphérique réel n'est disponible.

**Vérification M4-04** : `CompleteSale_PrintsOnlyAfterSaleStoreCompletesAndKeepsTicketReprintable` vérifie que l'impression commence après l'enregistrement retourné et que la vente refusée n'imprime pas; `Receipt_PrintFailureLeavesCommittedSaleAndDecrementedStock` vérifie sur SQLite réel que l'échec conserve la vente et décrémente le stock. L'échec est rendu comme résultat métier, avec message français et réimpression disponible; `Execute_WhenPrinterIsNotConfigured_ReturnsSettingsMessageAndTextPreview` et le test ViewModel confirment l'aperçu `TextPreviewRenderer` et l'accès propriétaire aux Paramètres imprimante. `CompleteSale_DisablesCheckoutAndReprintWhilePrinterIsBusy` protège contre le double envoi. `Receipt_BR52AllowsSellerToReprintAnySaleInCurrentSessionOnly` prouve qu'un Vendeur peut réimprimer un ticket d'un autre vendeur de la session ouverte, mais pas un ticket rattaché à une autre session ou à une autre date; le Propriétaire peut lire toutes dates. `Receipt_ReprintWritesAuditEntryEvenWhenPrintFails` vérifie l'audit même si le transport échoue. Les golden files 42/48 colonnes couvrent « DUPLICATA » (hypothèse Q-17 à valider par le Propriétaire), « *** ANNULE *** » et « (gros) ». Les tests Winspool vérifient l'ordre des appels, la fermeture des handles et l'erreur stable `Printer.Unavailable`; seule `NativeWinspoolApi` reste à 0 % (« testé à l'achat »). `verify.ps1` est VERT : 432 tests, 0 échec; couverture Domain/Application/Infrastructure/Desktop : 96,4 % / 96,7 % / 94,6 % / 84,9 %; branches Domain/Application : 100,0 % / 93,1 %; aucun fichier source orphelin. La recette UI manuelle et l'impression sur matériel réel ne sont pas exécutées.

**Vérification M4-05** : le flux d'encaissement propose « Facture A4 » et saisit nom/NIF/adresse; l'historique et le journal permettent aussi l'émission/réimpression. `EfInvoiceStore` persiste les données client/boutique, lignes, paiements et logo instantané dans la transaction de `INumberSequence`; les tests couvrent numéro sans trou après rollback, unicité par vente, vente annulée, réimpression, audit et limites vendeur/session. Le Propriétaire peut choisir ou retirer un logo PNG/JPEG de 2 Mo maximum dans Paramètres; l'image est décodée avant stockage SQLite et est figée dans chaque facture pour préserver la réimpression. Les tests SQLite vérifient le schéma, la migration additive depuis le schéma facture précédent, la persistance du logo et son instantané; les tests PDF vérifient golden files texte (sans TVA, champs conditionnels, tarifs gros, état « ANNULÉE ») et l'intégration d'une image. `ShopLogoHandlerTests` vérifie la permission Propriétaire/Vendeur et la validation; `ShopLogoViewModelTests` vérifie l'état pendant l'enregistrement. Le ViewModel de facturation conserve « Réessayer la facture » après échec. Le test rouge observé avant la migration était `InitializeAsync_CreatesLogoStorageForShopAndInvoiceSnapshots` (colonne absente). `scripts/verify.ps1` est VERT : build 0 avertissement/0 erreur, 475 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,4 % / 96,8 % / 95,1 % / 83,6 %, branches Domain/Application : 100,0 % / 94,4 %; aucun fichier source orphelin. La recette manuelle du choix du logo, de l'enregistrement/ouverture du PDF et la validation du document par le comptable ne sont pas exécutées; l'imprimante réelle demeure « testée à l'achat ».

**Vérification M4-06** : `CashReportDocumentBuilderTests` vérifie les golden texte du bordereau et du récapitulatif quotidien à 42 et 48 colonnes, l'absence de tickets et les largeurs invalides; `PrintCashReportHandlerTests` vérifie les permissions, l'aperçu si l'imprimante n'est pas configurée et le refus de paramètres invalides. `Render_CashRemittanceSlip_MatchesEscPosGoldenBytes` fixe également les octets ESC/POS du bordereau. `PrintCashDailySummary_DisablesCommandWhilePrinterIsBusy` protège contre le double envoi. Le test rouge des golden texte (4 cas) et le test rouge du golden ESC/POS ont été constatés avant validation. `scripts/verify.ps1` est VERT : build 0 avertissement/0 erreur, 488 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,4 % / 97,1 % / 95,1 % / 83,6 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. Les recettes manuelles et la vérification sur imprimante physique restent à effectuer après l'achat.

## M5 — Dashboard et rapports

- [x] M5-01 Services de période (jour/semaine ISO/mois/année/libre) testés aux bornes — M
- [x] M5-02 CA + comparaison période précédente + panier moyen — M
- [ ] M5-UX Restructuration du shell et des pages : navigation par rôle, un écran par fonction, flux Caisse/Journal/Produits/Stock et harmonisation visuelle — L
- [ ] M5-UX-AUTH Carte partagée AuthCard, connexion corrigée et première configuration en deux étapes — S *(code, tests ciblés et vérification complète verts; recette visuelle à valider)*
- [x] M5-03 **Produit le plus vendu** (quantité / CA, filtres) — M
- [ ] M5-04 Ventes par catégorie / vendeur / mode de paiement, marge, stock mort — M
- [ ] M5-05 Graphiques (spike de choix de bibliothèque → ADR-011) — M
- [ ] M5-06 Export CSV (`;`, UTF-8 BOM) — S

**Acceptation M5** : jeu de données de référence (fixtures) → chiffres identiques à un calcul indépendant ; vente à 23 h 30 UTC comptée au bon jour ; ventes annulées exclues.

**Acceptation M5-UX** : menus vendeur/propriétaire limités aux permissions; après connexion l'accueil dépend du rôle; une page fonctionnelle à la fois dans un `ContentControl` à `DataTemplate`; aucun défilement vertical hors listes à 1366×768 à 100 % et 125 %; raccourcis caisse actifs; montants avec séparateurs français; aucune mention de points de base ou d'identifiant brut; tests ViewModel et `verify.ps1` verts après chaque page migrée. La recette visuelle finale demeure obligatoire et doit être validée avant la clôture de M5-UX. Le 9 novembre 2026, le Propriétaire a explicitement autorisé le démarrage de M5-03 avant cette recette; cette exception de séquencement ne vaut pas validation visuelle de M5-UX.

**Avancement M5-UX** : les recettes Auth/Connexion et Caisse ont été confirmées par le Propriétaire en modes clair/sombre et aux échelles 100 %/125 %. Tableau de bord, Journal, Produits, Stock, Ventes (historique), Caisses et versements et Utilisateurs sont désormais des pages dédiées. À la demande du Propriétaire, le peaufinage et la revue visuels sont regroupés à la fin de M5-UX. Le Propriétaire a explicitement demandé le 9 novembre 2026 de poursuivre avec M5-03 avant cette revue; M5-UX reste non validé, et cette décision ne remplace pas la recette visuelle finale. Les migrations restantes prévues dans M5-UX restent à réaliser.

**Vérification M5-UX — étape Caisse** : l'écran Caisse utilise un catalogue et un panier en deux colonnes, l'affichage du prix « Gros » regroupe les unités par produit sur toutes les variantes, et les commandes de vente sont bloquées si la caisse est fermée. Les tests ViewModel couvrent le seuil de cinq paniers, les remises par rôle, l'autorisation ponctuelle du Propriétaire, les raccourcis et les étapes de clôture; `Cart_BR03_ThreeUnitsAcrossVariantsUseWholesalePriceForEachLine` couvre trois variantes d'un même produit. Les 29 tests ciblés `PosCartViewModelTests` passent. `scripts/verify.ps1` est VERT : build sans avertissement, 558 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,7 % / 97,2 % / 95,1 % / 76,9 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste le seul code à 0 % (« testé à l'achat »). Le Propriétaire a confirmé la recette Windows à 1366 × 768, aux échelles 100 %/125 % et en modes clair/sombre.

**Avancement M5-UX — shell et messages** : les corrections du shell déjà engagées couvrent les palettes clair/sombre, la visibilité de la Caisse, l'accès au Journal et aux actions de caisse, l'alerte de session antérieure et l'alignement partagé. Les filtres/saisies ont leurs libellés, et `StatusMessage` applique le thème et des icônes aux messages du shell, de la Caisse et du paiement. Le Propriétaire a confirmé la recette Auth/Caisse; la revue visuelle des pages restantes est regroupée en fin de M5-UX. Le démarrage de M5-03 avant cette revue a ensuite été autorisé explicitement; son implémentation et sa vérification sont consignées ci-dessous.

**Vérification M5-UX — étape Journal** : le journal de la caisse courante est extrait de `MainWindow` dans `CashJournalView`, mappé par le shell et adossé au même `SalesOperationsViewModel`. Les commandes d'ouverture/clôture, les totaux, les tickets, l'émission de facture et l'impression du récapitulatif restent accessibles; seule la liste des tickets défile. Le test rouge d'architecture a constaté l'absence de la page avant implémentation; `CashJournalPage_IsMappedAndSeparatesJournalFromMainWindow` et `ShellAndJournal_ExposeCashOpeningAndClosingActions` passent, ainsi que les 14 tests ciblés `SalesOperationsViewModelTests`. `scripts/verify.ps1` est VERT : formatage conforme, build 0 avertissement/0 erreur, 583 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,7 % / 97,2 % / 95,1 % / 76,9 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste le seul code à 0 % (« testé à l'achat »). Recette Windows et peaufinage visuel reportés à la revue finale M5-UX; selon le séquencement initial, M5-03 restait alors bloqué, avant l'autorisation ultérieure du Propriétaire consignée ci-dessus.

**Vérification M5-UX — étape Ventes (historique)** : les filtres, la liste et le détail des ventes, l'émission de facture et l'annulation sont regroupés dans `SalesHistoryView`, mappé par le shell; `MainWindow` conserve les confirmations et l'émission de facture existantes. La page réutilise `SalesOperationsViewModel` et ne modifie aucune règle métier. Le test rouge d'architecture a constaté l'absence de la page avant implémentation; `SalesHistoryPage_IsMappedAndSeparatesHistoryFromMainWindow` puis les 14 tests ciblés `SalesOperationsViewModelTests` passent. `scripts/verify.ps1` est VERT : formatage conforme, build 0 avertissement/0 erreur, 584 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,7 % / 97,2 % / 95,1 % / 76,9 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste le seul code à 0 % (« testé à l'achat »). La recette Windows et le peaufinage visuel sont reportés à la revue finale M5-UX; selon le séquencement initial, M5-03 restait alors bloqué, avant l'autorisation ultérieure du Propriétaire consignée ci-dessus.

**Vérification M5-UX — étape Caisses et versements** : l'historique paginé des sessions, ses filtres et la confirmation des versements en attente sont regroupés dans `CashSessionsView`, mappé par le shell. La vue réutilise `CashSessionHistoryViewModel` et `SalesOperationsViewModel`; les autorisations et le handler de confirmation BR-57 restent inchangés. Le test rouge d'architecture a constaté l'absence de la vue avant implémentation; `CashSessionsPage_IsMappedAndSeparatesRemittancesAndHistoryFromMainWindow` et le test `CashSessionHistoryViewModelTests` passent. `scripts/verify.ps1` est VERT : formatage conforme, build 0 avertissement/0 erreur, 585 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,7 % / 97,2 % / 95,1 % / 76,9 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste le seul code à 0 % (« testé à l'achat »). La recette Windows et le peaufinage visuel sont reportés à la revue finale M5-UX; selon le séquencement initial, M5-03 restait alors bloqué, avant l'autorisation ultérieure du Propriétaire consignée ci-dessus.

**Vérification M5-UX — étape Tableau de bord** : les filtres de période, les indicateurs M5-02 et les messages sont extraits dans `DashboardView`, mappé comme page dédiée. La vue réutilise `SalesReportViewModel` et ne modifie aucun calcul de rapport. Le test rouge d'architecture a constaté l'absence de la vue avant implémentation; `DashboardPage_IsMappedAndSeparatesSalesReportFromMainWindow` et les 5 tests `SalesReportViewModelTests` passent. `scripts/verify.ps1` est VERT : formatage conforme, build 0 avertissement/0 erreur, 586 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,7 % / 97,2 % / 95,1 % / 76,9 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste le seul code à 0 % (« testé à l'achat »). La recette Windows et le peaufinage visuel sont reportés à la revue finale M5-UX; selon le séquencement initial, M5-03 restait alors bloqué, avant l'autorisation ultérieure du Propriétaire consignée ci-dessus.

**Vérification M5-UX — étape Utilisateurs** : la gestion des comptes est extraite dans `UsersView`, mappé comme page dédiée et réutilisant `MainWindowViewModel`; création, changement de rôle, réinitialisation et désactivation restent inchangés, tout comme l'effacement des champs secrets. Aucun handler, hachage, règle BR-62 ni comportement métier/authentification n'a été modifié. Le test rouge d'architecture a constaté l'absence de la vue avant implémentation; `UsersPage_IsMappedAndSeparatesUserManagementFromMainWindow` et les 11 tests ciblés `MainWindowViewModelTests` passent. `scripts/verify.ps1` est VERT : formatage conforme, build 0 avertissement/0 erreur, 587 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,7 % / 97,2 % / 95,1 % / 76,9 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste le seul code à 0 % (« testé à l'achat »). La recette visuelle Windows de cette page est reportée à la revue finale M5-UX; selon le séquencement initial, M5-03 restait alors bloqué, avant l'autorisation ultérieure du Propriétaire consignée ci-dessus.

**Vérification M5-UX — étape Stock** : l'inventaire, la réception, les ajustements et l'historique sont affichés dans `StockView`, une page distincte mappée par le shell et réutilisant `InventoryViewModel`/`InventoryHandler`. La navigation Stock requiert désormais explicitement `ManageInventory`; les vendeurs n'y ont pas accès, conformément au contrôle Application et à la section 6 de `docs/05-Ecrans-et-UX.md`. `StockPage_IsMappedAndSeparatesInventoryFromMainWindow` passe; les 11 tests `NavigationServiceTests` et les 2 tests `InventoryViewModelTests` passent également. `scripts/verify.ps1` est VERT : formatage conforme, build 0 avertissement/0 erreur, 582 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,7 % / 97,2 % / 95,1 % / 76,9 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste le seul code à 0 % (« testé à l'achat »). La recette Windows et le peaufinage visuel sont reportés à la revue finale M5-UX; selon le séquencement initial, M5-03 restait alors bloqué, avant l'autorisation ultérieure du Propriétaire consignée ci-dessus.

**Vérification M5-UX — étape Produits** : le catalogue a été déplacé dans `ProductsView`, mappé depuis le shell et séparé des blocs Produits de `MainWindow`; la vue réutilise les ViewModels existants et propose filtres, pagination, détails/variantes et création propriétaire en quatre étapes. Le stock initial reste à zéro, sans changement de logique métier. `ProductsPage_IsMappedAndSeparatesCatalogFromMainWindow`, `FiltersAndReferenceInputs_HaveVisibleLabelsAndAllDefaults`, `ProductCreationNavigation_StartsAndMovesBetweenSteps` et `CreateProduct_WhenColorAndSizesSelected_CreatesTheirCrossProduct` couvrent le mapping, les libellés, la navigation et la création. Le premier contrôle d'architecture a révélé l'absence de libellé visible pour la recherche; le libellé a été ajouté et les 13 tests d'architecture ciblés passent. `scripts/verify.ps1` est VERT : build 0 avertissement/0 erreur, 581 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,7 % / 97,2 % / 95,1 % / 76,9 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste le seul code à 0 % (« testé à l'achat »). La recette visuelle Windows de Produits (1366 × 768, modes clair/sombre, échelles 100 %/125 %, Propriétaire puis lecture seule Vendeur) reste à faire et à faire valider par le Propriétaire; selon le séquencement initial, aucune autre migration ni M5-03 ne devait commencer avant cette validation. Le Propriétaire a ensuite autorisé M5-03 avant la recette; celle-ci reste requise pour clôturer M5-UX.

**Vérification M5-UX-AUTH** : la carte `AuthCard` est partagée entre Connexion et l'assistant de première configuration; celui-ci sépare les informations boutique et la création du Propriétaire en deux étapes, avec validation réactive, conservation des valeurs au retour et effacement des secrets après erreur serveur. Les messages localisés couvrent identifiants invalides, compte désactivé et durée de verrouillage. Les tests ciblés des handlers d'identité, de `MainWindowViewModel`, du formateur, des ressources, du store SQLite, des règles d'architecture et des opérations caisse réussissent. `scripts/verify.ps1` est VERT : formatage conforme, build 0 avertissement/0 erreur, 579 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,7 % / 97,2 % / 95,1 % / 77,0 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste le seul code à 0 % (« testé à l'achat »). Les règles de hachage, le handler de création initiale du Propriétaire et l'algorithme de verrouillage BR-62 ne sont pas modifiés; seuls les retours nécessaires à la présentation des erreurs ont été structurés. Le Propriétaire a confirmé la recette visuelle Connexion/assistant en modes clair/sombre et aux échelles 100 %/125 %.

**Vérification M5-01** : `ReportingPeriodCalculator` produit des bornes inclusives pour les périodes jour, semaine ISO (lundi→dimanche), mois, année et libre. Les 11 tests couvrent les bornes du lundi/dimanche, une semaine traversant l'année civile, février bissextile, les bornes libres, les plages inversées/incomplètes, un enum invalide et le débordement à `DateOnly.MaxValue`. Le rouge TDD a été constaté au build : l'espace de noms `UTech.Domain.Reporting` manquait avant l'implémentation. Après compilation, le runner xUnit v3 ciblé (`-class "UTech.Domain.Tests.Reporting.ReportingPeriodCalculatorTests"`) a réussi, puis `scripts/verify.ps1` est VERT : build 0 avertissement/0 erreur, 499 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,5 % / 97,1 % / 95,1 % / 83,6 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste le seul code à 0 % (« testé à l'achat »), déjà justifié dans le registre.

**Vérification M5-02** : recherche anti-doublon sur `Revenue`, `Turnover`, `AverageBasket`, `SalesReport`, `CompletedSales` : aucun indicateur de performance n'existait; le calcul réutilise `ReportingDateRange`, `Permission.ViewSalesHistory` et `MoneyFormatter`. `SalesPerformanceCalculator` fournit CA, comparaison en Ariary/pourcentage et panier moyen arrondi half-up. `EfSalesReportStore` regroupe en une requête les ventes `Completed` par date métier; un test SQLite réel vérifie les bornes inclusives et exclut annulations/hors période. Le handler réserve le rapport au Propriétaire et compare avec la plage immédiatement précédente de même nombre de jours; le tableau de bord propose jour/semaine/mois/année/plage libre et affiche explicitement l'absence de ventes et un pourcentage « Non comparable » si la base précédente est nulle. Le rouge TDD a été constaté avant l'implémentation (symboles Domain manquants), puis les tests ciblés Domain/Application/SQLite/ViewModel sont passés. `scripts/verify.ps1` est VERT : build 0 avertissement/0 erreur, 517 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,7 % / 97,2 % / 95,1 % / 82,5 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste seul à 0 % avec justification « testé à l'achat ». La recette manuelle du tableau de bord Windows reste à effectuer; le classement est détaillé dans la vérification M5-03 ci-dessous.

**Vérification M5-03** : le classement réutilise la période du tableau de bord et `EfSalesReportStore`; il ne retient que les ventes `Completed` dans les bornes inclusives de date métier, applique les filtres catégorie/genre et agrège le total net des lignes par produit ou variante. Le handler vérifie `ViewSalesHistory`, valide les critères et limite la liste à dix résultats; quantité et CA sont les tris principaux, l'autre métrique départage les égalités. Les tests couvrent les autorisations/critères, le regroupement et les filtres sur SQLite réel, ainsi que le ViewModel et ses libellés. `scripts/verify.ps1` est VERT : formatage conforme, build 0 avertissement/0 erreur, 595 tests réussis, 0 échec/ignoré; couverture lignes Domain/Application/Infrastructure/Desktop : 96,7 % / 97,2 % / 95,1 % / 76,9 %, branches Domain/Application : 100,0 % / 94,7 %; aucun fichier source orphelin. `NativeWinspoolApi` reste le seul code à 0 % (« testé à l'achat »). La recette visuelle du tableau de bord reste à effectuer dans le cadre de la revue finale M5-UX; celle-ci n'est pas validée.

## M6 — Sauvegarde, durcissement, livraison

- [ ] M6-01 Sauvegarde automatique/manuelle (API de sauvegarde SQLite), rétention, copie USB — M
- [ ] M6-02 Restauration guidée + `integrity_check` — M
- [x] M6-03 Sauvegarde avant migration + retour arrière en cas d'échec — M *(réalisé en prérequis technique ; sauvegarde/restauration vérifiées sur SQLite réel)*
- [ ] M6-04 Journal d'audit (écran + filtres) — S
- [ ] M6-05 Script `publish.ps1` + `UTech.iss` (self-contained, droits ProgramData, données préservées) — L
- [ ] M6-06 Mesures de performance (démarrage, vente, 20 000 variantes) — M
- [ ] M6-07 Recette manuelle complète ([[08-Strategie-de-Tests]] §9) + manuel utilisateur court (PDF) — L
- [ ] M6-08 Revue finale : mutation testing, code mort, mise à jour du registre — M

**Acceptation M6** : installation sur un PC vierge **sans Internet** ; coupure de courant simulée en pleine vente → aucune corruption ; restauration réussie ; objectifs de performance de [[01-Vision-et-Perimetre]] §8 atteints.

## V2 (après mise en service)

Scanner de codes-barres · étiquettes · retours/échanges · inventaire par comptage · fournisseurs/achats · clients/fidélité · **facturation électronique DGI/EBM** (dès que la DGI publie les spécifications) · multi-postes · interface en malgache.

## Définition de « Terminé » d'une tâche

Voir [[AGENTS]] §12. En résumé : recherche anti-doublon faite · tests d'abord · architecture verte · zéro warning · couverture ≥ seuils · droits testés · textes en `resx` · registre à jour · rapport rédigé.
