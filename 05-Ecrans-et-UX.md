---
title: 05 — Écrans et UX
tags: [u-tech, ui, ux, wpf, caisse]
status: draft-v1
---

# 05 — Écrans et UX

Retour : [[00-INDEX]] · Règles : [[04-Regles-Metier]] · Architecture : [[02-Architecture]]

## 1. Carte de navigation

```mermaid
flowchart TD
  L[Connexion] --> S{Rôle}
  S -->|Vendeur| C[Caisse]
  S -->|Propriétaire| D[Tableau de bord]
  C --> J[Journal du jour]
  C --> K[Clôture de caisse]
  C --> Q[Consulter produits / stock - lecture]
  D --> C
  D --> P[Produits]
  D --> ST[Stock]
  D --> V[Ventes - historique]
  D --> CA[Caisses & remises]
  D --> R[Rapports]
  D --> U[Utilisateurs]
  D --> RF[Référentiels]
  D --> PA[Paramètres / Sauvegarde / Audit]
```

Barre latérale (NavigationView maison, icônes Segoe Fluent) : les entrées **non autorisées ne sont pas affichées** (le cas d'usage les refuse de toute façon).

## 2. Liste des écrans

| Écran | Rôle | Contenu clé | Règles liées |
|---|---|---|---|
| **Assistant 1ʳᵉ exécution** | — | Infos boutique, NIF/STAT, création du Propriétaire, test imprimante (facultatif) | AUTH-01 |
| **Connexion** | tous | Nom d'utilisateur, mot de passe, message de verrouillage | BR-62 |
| **Caisse (POS)** | tous | Recherche/scan, grille produits, panier, remise, paiement | BR-01…13 |
| **Ouverture de caisse** | tous | Fond de caisse | BR-50 |
| **Journal du jour** | tous (vendeur : limité) | Tickets, heure, articles, total, mode, **À remettre**, cumul, annulée ? | BR-52, §5.3 |
| **Mouvements de caisse** | tous | Sortie/retrait/dépôt + motif | BR-58 |
| **Clôture de caisse** | tous | Comptage billets, écart, fond laissé, bordereau | BR-54…57 |
| **Tableau de bord** | Owner | CA jour/semaine/mois/année, top produits, alertes stock, remises en attente | DSH-01…04 |
| **Produits** | Owner (lecture : Vendeur) | Liste filtrable, fiche, variantes, image, SKU/code-barres | PRD-* |
| **Stock** | Owner | Niveaux, mouvements, réception, ajustement, alertes | STK-* |
| **Ventes (historique)** | Owner | Recherche par date/ticket/vendeur, détail, réimpression, **annulation**, facture | VTE-05…07 |
| **Caisses & remises** | Owner | Sessions, écarts, confirmation de réception | BR-57 |
| **Rapports** | Owner | Filtres, graphiques, export CSV | §7 de [[04-Regles-Metier]] |
| **Utilisateurs** | Owner | Créer, désactiver, réinitialiser | AUTH-03 |
| **Référentiels** | Owner | Catégories ↔ tailles, tailles, couleurs, modes de paiement | PRD-01…03 |
| **Paramètres** | Owner | Boutique, imprimante + test, sauvegarde/restauration, remise max vendeur | SYS-* |
| **Journal d'audit** | Owner | Filtres date/utilisateur/action | SYS-02 |

## 3. Écran Caisse — maquette

```text
┌──────────────────────────────────────────────────────────────────────────────┐
│ U-tech    Caisse ouverte 08:02 · Fond 20 000 Ar     Rivo (Vendeur)  🔒  ⏻   │
├───────────────────────────────────────────┬──────────────────────────────────┤
│ 🔍 Scanner ou rechercher (nom, SKU, code)   │  PANIER (3 articles)             │
│ ┌───────────────────────────────────────┐ │  T-shirt coton · Noir · M        │
│ │ ▢ ▢ ▢ ▢   Filtres : [Cat▼][Genre▼]    │ │   [−] 2 [+]  25 000      50 000  🗑│
│ └───────────────────────────────────────┘ │  Jean slim · Bleu · 42           │
│ ┌────────┐ ┌────────┐ ┌────────┐ ┌──────┐ │   [−] 1 [+]  65 000      65 000  🗑│
│ │ image  │ │ image  │ │ image  │ │image │ │  ──────────────────────────────  │
│ │T-shirt │ │ Jean   │ │ Robe   │ │ …    │ │  Sous-total            115 000   │
│ │25 000  │ │65 000  │ │48 000  │ │      │ │  Remise [ 0 %▼ ]            0    │
│ └────────┘ └────────┘ └────────┘ └──────┘ │  TOTAL              115 000 Ar   │
│  ← pastilles : stock (vert/orange/rouge)   │                                  │
│                                           │  [ Mettre en attente ] [ENCAISSER F12]│
└───────────────────────────────────────────┴──────────────────────────────────┘
```

**Sélecteur de variante** (clic sur un produit) : matrice **couleur × taille** limitée aux tailles du référentiel de la catégorie ; cases grisées si stock = 0 ; stock restant affiché.

**Fenêtre d'encaissement (F12)** : total en grand ; onglets/boutons de mode (Espèces, MVola, Orange Money, Airtel Money, Autre) ; paiement mixte par ajout de lignes ; pour espèces : montant remis (boutons de coupures rapides 1 000 / 2 000 / 5 000 / 10 000 / 20 000 / « Compte juste ») → **monnaie à rendre** en très gros ; référence obligatoire pour mobile money ; `Entrée` valide ; case « Facture A4 » (ouvre la saisie client) ; l'impression part seule.

### Raccourcis clavier

| Touche | Action | Touche | Action |
|---|---|---|---|
| `F2` | Focus recherche/scan | `F12` | Encaisser |
| `F3` | Remise | `Ctrl+L` | Verrouiller |
| `F4` | Mettre en attente / reprendre | `Échap` | Fermer dialogue |
| `F6` | Journal du jour | `Suppr` | Retirer la ligne sélectionnée |
| `F9` | Mouvement de caisse | `Ctrl+P` | Réimprimer le dernier ticket |

> [!tip] Prêt pour le scanner (V2)
> Le champ de recherche reste **toujours** prêt à recevoir une saisie rapide terminée par `Entrée` : c'est exactement le comportement d'un scanner USB « clavier ». Un scan exact ajoute la variante au panier (quantité +1) sans clic.

## 4. Écran Journal du jour (extrait)

```text
Journal de la caisse — Lundi 02/11/2026 — Session ouverte par Rivo (fond 20 000 Ar)

 Ticket          Heure  Art.  Total        Espèces à remettre   Autre (mode)        État
 T-2026-000121   08:15   1    50 000       50 000   → cumul  50 000                 ✔
 T-2026-000122   09:02   2    30 000       30 000   → cumul  80 000                 ✔
 T-2026-000123   10:47   1    25 000        —                    25 000 (MVola)     ✔
 T-2026-000124   11:30   2    25 000       15 000   → cumul  95 000  10 000 (Orange) ✔
──────────────────────────────────────────────────────────────────────────────────────────
 Totaux : 4 ventes · 130 000 Ar  |  Espèces conservées 95 000  |  Mobile money 35 000
 Sorties de caisse : −3 000   |  Espèces attendues en caisse : 112 000 Ar
 [Réimprimer ticket]   [Mouvement de caisse]   [Clôturer la caisse]
```

Vendeur : **aucun sélecteur de date**, pas de bouton « Annuler ». Propriétaire : filtres date/vendeur + bouton « Annuler la vente » (motif obligatoire, confirmation).

## 5. Fiche produit (Propriétaire)

1. **Identité** : nom, catégorie (détermine le référentiel de tailles), genre, description.
2. **Prix** : prix de vente (obligatoire), prix d'achat (optionnel, jamais visible du vendeur).
3. **Image** : choix d'un fichier (JPEG/PNG), recadrage carré, aperçu ; redimensionnée localement.
4. **Variantes** : tableau couleur × taille généré (cases à cocher des tailles du référentiel, choix des couleurs) ; **stock initial** par case ; seuil de réapprovisionnement.
5. **Référencement** : code produit, SKU et code-barres **générés et affichés en lecture seule** avant validation ; bouton « Prévisualiser l'étiquette » (V2).
6. Validation = **une seule transaction** ; en cas d'erreur, rien n'est créé.

## 6. Principes UX

- **Vitesse d'abord** : la caisse est utilisable sans souris ; aucune confirmation inutile pour les actions courantes ; confirmation uniquement pour les actions destructrices (annulation, clôture, restauration).
- **Messages en français simple**, jamais de trace technique : « Stock insuffisant : il reste 1 pièce de T-shirt Noir M. »
- **États vides utiles** : « Aucune vente aujourd'hui. Ouvrez la caisse pour commencer. »
- **Accessibilité** : cibles ≥ 44 px, contraste AA, focus visible, ordre de tabulation logique, couleur **jamais seule** porteuse d'information (stock : couleur + texte).
- **Thème** : clair/sombre automatiques (`ThemeMode="System"`), police par défaut Segoe UI Variable.
- **Retour d'action** : toasts discrets (vente enregistrée, imprimée) ; l'échec d'impression propose « Réimprimer ».
- **Protection** : fermeture de l'application avec caisse ouverte → avertissement (pas de blocage) + sauvegarde.
- **Locale** : `fr-FR` ; séparateur de milliers = espace insécable ; saisie des montants tolérante (« 25000 », « 25 000 »).

## 7. Composants UI réutilisables (à créer **une seule fois**, voir [[12-CODE-REGISTRY]])

`MoneyTextBox` · `MoneyText` (affichage) · `ProductTile` · `VariantMatrix` · `QuantityStepper` · `PaymentLine` · `StockBadge` · `ConfirmDialog` · `ReasonDialog` (motif obligatoire) · `EmptyState` · `Toast` · `PageHeader` · `BanknoteCounter` (décompte des billets).

Les styles/couleurs sont centralisés dans `Resources/Styles` ; **aucune** couleur ni taille de police en dur dans les vues.
