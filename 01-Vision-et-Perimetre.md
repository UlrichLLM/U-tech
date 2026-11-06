---
title: 01 — Vision et périmètre
tags: [u-tech, perimetre, roles, fonctionnalites]
status: draft-v1
---

# 01 — Vision et périmètre

Retour : [[00-INDEX]]

## 1. Objectif

Remplacer le cahier / les fichiers Excel de la boutique par une application unique qui :

1. encaisse vite (ticket imprimé en quelques secondes) ;
2. sait **à tout moment** combien il reste de chaque article (modèle × couleur × taille) ;
3. dit au propriétaire **combien d'argent il doit récupérer** en fin de journée, vente par vente ;
4. donne le chiffre d'affaires (jour / semaine / mois / année) et les produits qui se vendent le mieux ;
5. fonctionne **sans Internet**, même avec des coupures de courant.

## 2. Contraintes du contexte (Madagascar)

| Contrainte | Conséquence de conception |
|---|---|
| Pas de connexion garantie | 100 % local, installateur autonome (runtime embarqué), aucune dépendance en ligne |
| Coupures d'électricité (délestage) | Transactions atomiques SQLite, WAL + `synchronous=FULL`, sauvegarde automatique, recommander un **onduleur** (PC + imprimante) — voir [[02-Architecture]] |
| Ariary, paiements espèces + mobile money (MVola, Orange Money, Airtel Money) | Modes de paiement paramétrables ; seul l'**espèces** compte dans « argent à remettre » ([[04-Regles-Metier]]) |
| Interface en français | Ressources `.resx`, malgache possible plus tard |
| Mentions fiscales (NIF, STAT) sur les documents | Champs dans les paramètres boutique, imprimés sur ticket et facture ([[06-Impression-Tickets-Factures]]) |
| Évolution réglementaire (facturation électronique DGI) | Point d'extension `IFiscalReporter`, numérotation continue dès le départ ([[11-Decisions-Risques-Questions]]) |

## 3. Rôles

| Rôle | Description |
|---|---|
| **Propriétaire** (`Owner`) | Voit tout, gère comptes, produits, stock, prix, annulations, rapports, paramètres |
| **Vendeur** (`Seller`) | Encaisse, consulte le catalogue et le stock, voit **uniquement** le journal du jour de sa caisse, clôture sa caisse |

Un seul compte Propriétaire minimum (créé à la 1ʳᵉ exécution). Plusieurs vendeurs possibles. Un vendeur désactivé ne peut plus se connecter mais son historique reste.

## 4. Matrice de permissions

| Action | Vendeur | Propriétaire |
|---|:---:|:---:|
| Se connecter / changer son mot de passe | ✅ | ✅ |
| **Vendre** n'importe quel produit en stock | ✅ | ✅ |
| Appliquer une remise | ≤ plafond (défaut **0 %**) | ✅ |
| Rechercher / consulter produits et stock (lecture) | ✅ | ✅ |
| Voir les **prix d'achat** et marges | ❌ | ✅ |
| Journal des ventes — **jour courant de sa caisse** | ✅ | ✅ |
| Journal des ventes — historique complet, tous vendeurs | ❌ | ✅ |
| Réimprimer un ticket du jour | ✅ | ✅ |
| Réimprimer / facture A4 (toute date) | ❌ | ✅ |
| **Annuler une vente** | ❌ | ✅ |
| Ouvrir / clôturer la caisse | ✅ | ✅ |
| Confirmer la **remise d'argent** reçue | ❌ | ✅ |
| Créer / modifier produits, prix, images | ❌ | ✅ |
| Réceptionner du stock, ajuster, inventaire | ❌ | ✅ |
| Référentiels (catégories, tailles, couleurs, modes de paiement) | ❌ | ✅ |
| Dashboard, CA, produit le plus vendu, marges | ❌ | ✅ |
| Gérer les comptes utilisateurs | ❌ | ✅ |
| Paramètres boutique, imprimante, sauvegarde/restauration | ❌ | ✅ |
| Consulter le journal d'audit | ❌ | ✅ |

> [!note] Application de la matrice
> La matrice est codée **une seule fois** (`Permissions` + `IAuthorizationService` dans Application) et testée cas par cas. L'interface ne fait que **masquer** ce que le cas d'usage refuserait de toute façon.

## 5. Fonctionnalités — MVP (obligatoires v1)

### Authentification & comptes
- `AUTH-01` Assistant de première exécution : crée le Propriétaire + infos boutique
- `AUTH-02` Connexion / déconnexion / changement de mot de passe
- `AUTH-03` Gestion des comptes (Propriétaire) : créer, désactiver, réinitialiser le mot de passe
- `AUTH-04` Verrouillage après échecs répétés ; verrouillage d'écran manuel (touche dédiée)

### Produits & référentiels
- `PRD-01` Catégories (ex. T-shirts, Chemises, Pantalons, Robes, Chaussures, Accessoires)
- `PRD-02` **Référentiel de tailles par catégorie** (voir [[03-Modele-de-donnees]] §6)
- `PRD-03` Couleurs (référentiel)
- `PRD-04` Fiche produit : nom, catégorie, genre (Homme / Femme / Mixte), prix de vente, prix d'achat (optionnel), image, description, variantes (couleur × taille) avec stock
- `PRD-05` **Génération automatique** du code produit, des **SKU** et du **code-barres interne EAN-13** (voir [[03-Modele-de-donnees]] §5)
- `PRD-06` Recherche instantanée (nom, SKU, code-barres) + filtres (catégorie, genre, couleur, taille, stock bas)
- `PRD-07` Désactiver un produit/variante (jamais supprimer s'il a été vendu)

### Stock
- `STK-01` Réception / entrée de stock (avec motif et prix d'achat optionnel)
- `STK-02` Ajustement manuel avec motif obligatoire (casse, perte, correction)
- `STK-03` Historique des mouvements par variante (journal append-only)
- `STK-04` Seuil de réapprovisionnement et **alertes stock bas**
- `STK-05` Valorisation du stock (au prix d'achat) — Propriétaire

### Vente / caisse
- `VTE-01` Panier : ajout par recherche, sélection couleur/taille, quantités, suppression de ligne
- `VTE-02` Remise ligne ou ticket (plafond vendeur paramétrable)
- `VTE-03` Paiement : espèces (somme remise → **monnaie à rendre**), mobile money (référence de transaction), paiement mixte
- `VTE-04` **Ticket de caisse** imprimé automatiquement (80 mm) + prévisualisation
- `VTE-05` **Facture A4** nominative à la demande (nom client, NIF client optionnel), numérotation distincte
- `VTE-06` Réimpression de ticket
- `VTE-07` **Annulation de vente — Propriétaire uniquement**, motif obligatoire, remet le stock
- `VTE-08` Mise en attente d'un panier (client qui revient) — non persistant entre sessions de caisse

### Gestion de la caisse
- `CAI-01` Ouverture de caisse avec **fond de caisse**
- `CAI-02` **Journal des ventes du jour** (compte en charge de la caisse), total par mode de paiement
- `CAI-03` Mouvements de caisse (sortie pour dépense, retrait) avec motif
- `CAI-04` Clôture : comptage des espèces, **écart** attendu/compté
- `CAI-05` **Montant à remettre au propriétaire** : par vente et cumulé ; bordereau de remise imprimé
- `CAI-06` Confirmation de réception par le Propriétaire

### Pilotage (Propriétaire)
- `DSH-01` CA **jour / semaine / mois / année** + période libre, comparaison à la période précédente
- `DSH-02` **Produit le plus vendu** (par quantité et par CA ; filtres période, catégorie, genre)
- `DSH-03` Ventes par catégorie, par vendeur, par mode de paiement
- `DSH-04` Marge brute (si prix d'achat renseigné)
- `DSH-05` Export CSV des ventes (pour le comptable)

### Système
- `SYS-01` **Sauvegarde automatique** + manuelle, **restauration** guidée (voir [[02-Architecture]] §8)
- `SYS-02` Journal d'audit consultable
- `SYS-03` Paramètres boutique (nom, adresse, tél, **NIF, STAT**, logo, pied de ticket)
- `SYS-04` Paramètres imprimante + page de test
- `SYS-05` Mise à jour par nouvel installateur (clé USB) sans perte de données
- `SYS-06` Journaux techniques locaux (diagnostic)

## 6. Prévu après le MVP (V2) — l'architecture doit permettre l'ajout sans refonte

| Fonction | Point d'extension déjà prévu |
|---|---|
| **Scanner de codes-barres** (USB « clavier ») | Champ de saisie « scan » toujours actif dans la caisse ; `IScanInput` ; codes EAN-13 internes déjà générés |
| Impression d'**étiquettes** code-barres | `ILabelPrinter` ; données déjà présentes |
| **Retours / échanges** (taille) | `SaleReturn` + mouvements de stock « Return » |
| Inventaire physique par comptage | `StockCount` |
| Fournisseurs & bons d'achat | table `Suppliers`, `StockMovement.Reference` |
| Clients & fidélité | `Customers` optionnel lié à `Sale` |
| **Facturation électronique DGI / EBM** | `IFiscalReporter` (aucune implémentation en v1) |
| Multi-postes / synchronisation | Pas en v1 ; clés `long` simples — voir ADR-010 |
| Interface en malgache | Resx par culture |

## 7. Hors périmètre v1

Boutique en ligne, application mobile, comptabilité complète, paie, multi-boutiques, cloud, TVA (désactivée, paramètre prévu).

## 8. Exigences non fonctionnelles

| Domaine | Cible |
|---|---|
| Démarrage | < 3 s à froid sur un PC modeste (4 Go RAM, SSD ou HDD) |
| Vente simple (1 article, espèces) | < 10 s du clic à l'impression |
| Volume | 20 000 variantes, 200 000 lignes de vente sans ralentissement visible |
| Robustesse | Aucune perte de vente validée après coupure de courant ; base jamais corrompue |
| Sécurité | Mots de passe hachés, RBAC, audit, aucun réseau |
| Utilisabilité | Utilisable au clavier et au tactile ; messages d'erreur en français clair |
| Maintenabilité | Couverture de tests élevée, zéro code mort, architecture vérifiée par tests ([[AGENTS]]) |
