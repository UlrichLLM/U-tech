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
- [ ] M2-02 Panier, quantités, remise (plafond vendeur BR-04) — M
- [ ] M2-03 Fenêtre d'encaissement : espèces + monnaie, mobile money + référence, paiement mixte — L
- [ ] M2-04 `CompleteSaleHandler` **atomique** + numéro de ticket sans trou (BR-09/10) — L
- [ ] M2-05 Panier en attente (BR-13) — S
- [ ] M2-06 Annulation par le Propriétaire + remise en stock + audit (BR-30…36) — M
- [ ] M2-07 Historique des ventes (Propriétaire) — M

**Acceptation M2** : vente complète en < 10 s au clavier ; deux ventes simultanées sur la dernière pièce → une seule passe ; exception avant COMMIT → rien d'écrit ; le Vendeur n'a **aucun** moyen d'annuler (test + UI) ; annulation remet bien le stock.

## M3 — Sessions de caisse, journal, remise d'argent

- [ ] M3-01 Ouverture de caisse + fond (BR-50), blocage des ventes si fermée (BR-01), alerte session de la veille (BR-53) — M
- [ ] M3-02 Journal du jour : colonnes « À remettre » + cumul + autres modes (BR-52, §5.3) — L
- [ ] M3-03 `CashDueCalculator` (exemple chiffré de [[04-Regles-Metier]] §5.2 en test) — M
- [ ] M3-04 Mouvements de caisse (BR-58) — S
- [ ] M3-05 Clôture : décompte des billets, écart, motif, fond laissé, remise (BR-54…56) — L
- [ ] M3-06 Confirmation de réception par le Propriétaire + badge (BR-57) — S
- [ ] M3-07 Écran Caisses & remises (Propriétaire) — M

**Acceptation M3** : le scénario chiffré (fond 20 000 → à remettre **91 000 Ar**, écart −1 000) est reproduit à l'identique dans un test d'intégration ; session clôturée = immuable ; le Vendeur ne voit que le journal du jour.

## M4 — Impression et factures

- [ ] M4-01 `ReceiptDocument` + `ReceiptDocumentBuilder` + `TextPreviewRenderer` + golden files 42/48 col. — M
- [ ] M4-02 `EscPosRenderer` (golden bytes), `ReceiptTextSanitizer`, page de codes — L
- [ ] M4-03 `RawSpoolerTransport` + `MemoryReceiptPrinter` + écran Paramètres imprimante + page de test — M
- [ ] M4-04 Impression automatique du ticket après COMMIT + « Réimprimer » + échec géré (BR-11) — M
- [ ] M4-05 Facture A4 PDF (numérotation BR-21, total en lettres `AmountToWordsFr`) — L
- [ ] M4-06 Bordereau de remise + récapitulatif de fin de journée — M

**Acceptation M4** : aperçu = golden file ; chaînes hostiles neutralisées ; imprimante en erreur → vente conservée ; facture avec NIF/STAT et total en lettres exact. *(Test sur matériel réel reporté à l'achat — checklist [[09-Guides-Installation]] §9.)*

## M5 — Dashboard et rapports

- [ ] M5-01 Services de période (jour/semaine ISO/mois/année/libre) testés aux bornes — M
- [ ] M5-02 CA + comparaison période précédente + panier moyen — M
- [ ] M5-03 **Produit le plus vendu** (quantité / CA, filtres) — M
- [ ] M5-04 Ventes par catégorie / vendeur / mode de paiement, marge, stock mort — M
- [ ] M5-05 Graphiques (spike de choix de bibliothèque → ADR-011) — M
- [ ] M5-06 Export CSV (`;`, UTF-8 BOM) — S

**Acceptation M5** : jeu de données de référence (fixtures) → chiffres identiques à un calcul indépendant ; vente à 23 h 30 UTC comptée au bon jour ; ventes annulées exclues.

## M6 — Sauvegarde, durcissement, livraison

- [ ] M6-01 Sauvegarde automatique/manuelle (API de sauvegarde SQLite), rétention, copie USB — M
- [ ] M6-02 Restauration guidée + `integrity_check` — M
- [ ] M6-03 Sauvegarde avant migration + retour arrière en cas d'échec — M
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
