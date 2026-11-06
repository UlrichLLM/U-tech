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
| **Ventes (historique)** | Owner | Filtres date/ticket/vendeur, détail fondé sur les instantanés, **annulation** avec motif ; les factures restent prévues en M4 | VTE-05…07 |
| **Caisses & remises** | Owner | Sessions, écarts, confirmation de réception | BR-57 |
| **Rapports** | Owner | Filtres, graphiques, export CSV | §7 de [[04-Regles-Metier]] |
| **Utilisateurs** | Owner | Créer, désactiver, réinitialiser | AUTH-03 |
| **Référentiels** | Owner | Catégories ↔ tailles, tailles, couleurs, modes de paiement | PRD-01…03 |
| **Paramètres** | Owner | Boutique, imprimante + test, sauvegarde/restauration, remise max vendeur | SYS-* |
| **Journal d'audit** | Owner | Filtres date/utilisateur/action | SYS-02 |

**Tableau de bord (M5-02)** : le Propriétaire voit le CA, le CA de la période précédente de même durée, l'écart en Ariary et en pourcentage, ainsi que le panier moyen. Les périodes jour/semaine/mois/année utilisent une date de référence; « Personnalisée » demande deux dates inclusives. Les mesures ne comptent que les ventes validées. Sans vente, l'écran affiche un message explicite; si le CA précédent est nul, le pourcentage indique « Non comparable ».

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

Le panier ajoute la variante sélectionnée avec son prix de vente (prix spécial de la variante s'il existe), permet d'augmenter/réduire la quantité dans la limite du stock affiché, de retirer une ligne et de vider le panier. Les remises par ligne et globales acceptent un pourcentage en points de base (100 = 1 %) ou un montant en Ariary. Le total est recalculé en entiers avec l'arrondi half-up ; pour le Vendeur, le cumul des remises ne peut pas dépasser `MaxSellerDiscountBp`.

**Fenêtre d'encaissement (F12)** : total et reste à affecter ; modes actifs de la boutique ; paiement mixte par ajout/suppression de lignes ; pour chaque ligne espèces, montant affecté et montant remis, avec calcul de la monnaie ; référence obligatoire pour tout mode qui l'exige ; validation autorisée uniquement si les montants affectés totalisent exactement la vente. L'attribution du ticket et l'enregistrement de la vente sont atomiques. Après validation, l'impression du ticket est automatique et peut être relancée depuis l'écran Caisse; les factures restent prévues en M4.

**Historique des ventes (Propriétaire)** : filtres documentés par numéro de ticket, bornes de date métier et vendeur ; pagination ; détail des lignes et paiements à partir des instantanés conservés. Le Vendeur ne voit ni l'écran ni les commandes correspondantes ; la protection est aussi appliquée dans les handlers.

**Paniers en attente** : conservés en mémoire pour la session utilisateur uniquement, sans réservation du stock ; la reprise vérifie à nouveau l'état actif des références et le stock. Ils sont supprimés au verrouillage/déconnexion.

**Clôture de caisse (M3-05)** : dans l'écran Caisse, saisir le nombre de billets pour chaque coupure (20 000, 10 000, 5 000, 2 000, 1 000, 500, 200 et 100 Ar), puis le fond laissé. Le total compté, les espèces attendues, l'écart et le montant à remettre sont prévisualisés; un écart exige un motif. La confirmation clôture la session avec audit et crée une remise liée; une sauvegarde SQLite est déclenchée après le commit. Le bordereau récapitulatif est présenté à l'écran et peut être imprimé depuis la boîte de dialogue Windows. La confirmation de réception reste M3-06.

### Vérification manuelle de clôture (M3-05)

Connecté comme Vendeur, ouvrir une caisse et réaliser plusieurs ventes. Compter les coupures dans la grille, vérifier le total, puis saisir le fond laissé et actualiser l'aperçu. Vérifier qu'un écart sans motif est refusé, qu'un motif valide permet de clôturer, et que la remise égale espèces comptées moins fond laissé. Après clôture, vérifier le bordereau (date, session, vendeur, fond, espèces attendues/comptées, écart, remise, tickets, signatures), lancer son impression Windows, et vérifier qu'une copie `utech-after-close-*.db` contient la session clôturée et sa remise. Cette recette manuelle n'a pas été exécutée.

**Réception des remises (M3-06)** : sur l'écran principal après connexion comme Propriétaire, le badge affiche le nombre de remises non confirmées et chaque ligne donne session, date et montant. Le bouton « Confirmer la réception » enlève la remise de la liste après enregistrement de l'horodatage, de l'identifiant du Propriétaire et de l'audit. Le Vendeur ne voit ni badge ni lignes.

### Vérification manuelle de réception (M3-06)

Clôturer une session avec une remise, puis se connecter comme Propriétaire : vérifier que le badge apparaît avec le bon nombre et que la ligne affiche le montant attendu. Confirmer la réception, vérifier que le badge/l'entrée disparaît et que l'identité, l'heure UTC et l'audit sont enregistrés. Se connecter comme Vendeur et confirmer que ces informations ne sont pas visibles. Cette recette manuelle n'a pas été exécutée.

**Registre propriétaire des caisses (M3-07)** : le Propriétaire consulte les sessions ouvertes et clôturées, triées par date métier décroissante, avec filtres par dates et utilisateur d'ouverture et pagination de 25 lignes. Chaque ligne affiche le vendeur, l'état, le fond d'ouverture, les espèces attendues/comptées, l'écart et son motif, le fond laissé, la remise et son état de réception; une remise reçue indique aussi la date UTC et le Propriétaire confirmateur. Sans vendeur sélectionné, le filtre inclut tous les utilisateurs. L'écran et le cas d'usage exigent `ViewSalesHistory`; le Vendeur ne voit pas le panneau et est aussi refusé avant lecture du store.

### Vérification manuelle du registre M3-07

Connecté comme Propriétaire, ouvrir « Caisses et remises » et vérifier que les sessions ouvertes et clôturées apparaissent par date décroissante. Filtrer par dates et vendeur, parcourir les pages, puis comparer une session avec écart à son bordereau. Vérifier qu'une remise non confirmée est marquée « En attente » et qu'une remise reçue indique la date UTC et le nom du Propriétaire. Se connecter comme Vendeur et confirmer que le registre n'est pas affiché. Cette recette manuelle Windows n'a pas été exécutée.

**Annulation** : action Owner seulement, motif obligatoire et confirmation ; une vente déjà annulée est refusée. La remise en stock est journalisée ; un remboursement espèces écrit un mouvement négatif sur la session ouverte du jour.

**Journal de caisse** : sous la caisse, le Vendeur consulte uniquement le journal de la session ouverte pour la date métier courante; il ne dispose d'aucun sélecteur de date ou d'accès aux sessions précédentes. Chaque ticket affiche son total, son statut, les espèces conservées et le cumul espèces; les paiements non-espèces sont détaillés par mode. Le résumé affiche les ventes validées/annulées, le fond d'ouverture, les totaux par mode, les mouvements signés et les espèces attendues. Le journal est actualisé après validation d'une vente et après annulation. Le journal propriétaire multi-sessions est prévu en M3-07.

Le journal courant propose « Imprimer le récapitulatif du jour » sur le ticket thermique; après clôture, le bordereau de remise peut être imprimé depuis le même écran. Les deux utilisent les réglages ESC/POS et conservent un aperçu texte si l'imprimante n'est pas configurée; le Propriétaire peut alors ouvrir Paramètres imprimante.

**Mouvements de caisse (M3-04)** : pendant une session ouverte, le Vendeur ou le Propriétaire saisit un montant strictement positif et un motif de 5 à 250 caractères, puis enregistre une dépense, un retrait ou un dépôt. Dépense et retrait sont persistés comme sorties négatives; dépôt comme entrée positive. Chaque mouvement et son audit sont écrits transactionnellement, puis le journal et les espèces attendues sont actualisés. Aucune opération n'est possible sur une session fermée.

### Vérification manuelle des mouvements M3-04

Connecté comme Vendeur, ouvrir la caisse puis saisir un montant et un motif valide. Enregistrer successivement une dépense, un retrait et un dépôt; vérifier les signes dans le journal et la variation des espèces attendues. Confirmer qu'un montant nul/négatif, un motif trop court et l'absence de session ouverte empêchent l'enregistrement. Vérifier également l'audit de chaque mouvement. Cette recette manuelle n'a pas été exécutée.

### Vérification manuelle M2

1. Connecté comme Vendeur, ouvrir une session de caisse, ajouter un article et ouvrir l'encaissement. Vérifier qu'un paiement espèces exact est accepté, qu'un montant remis supérieur affiche la monnaie, et qu'un paiement mixte exige une référence pour le mobile money et une affectation égale au total.
2. Valider une vente. Vérifier le ticket, puis ajouter le même article jusqu'à épuisement du stock dans une autre vente. Mettre un panier en attente, vendre le stock restant, puis reprendre le panier : la reprise doit signaler le stock insuffisant sans l'avoir réservé.
3. Connecté comme Propriétaire, consulter l'historique avec les filtres ticket, dates et vendeur, puis ouvrir le détail et vérifier les valeurs conservées sur les lignes et paiements.
4. Depuis le détail, annuler avec un motif valide. Vérifier le retour en stock, le mouvement de caisse négatif si le remboursement est en espèces et l'audit ; une seconde annulation doit être refusée. Connecté comme Vendeur, vérifier que l'historique et l'action d'annulation ne sont pas accessibles.

Le parcours BR-35 (session d'origine clôturée, remboursement dans la session du jour) est aussi vérifié par test d'intégration SQLite.

### Vérification manuelle de clôture (M3 partiel)

Connecté comme Vendeur, saisir le total compté et le fond laissé dans l'écran Caisse, calculer l'écart, puis confirmer. Vérifier qu'un écart sans motif est refusé et qu'un motif valide clôture la session. Si une session de la veille existe, vérifier qu'elle peut être clôturée avant l'ouverture de celle du jour. Ce parcours, l'impression du bordereau et la sauvegarde post-clôture n'ont pas encore été vérifiés manuellement.

### Vérification manuelle M4-06

Avec une imprimante configurée, imprimer le récapitulatif du journal courant et comparer les ventes validées/annulées, le chiffre d'affaires, les montants par mode, les mouvements et les espèces attendues. Clôturer ensuite la session et imprimer le bordereau; vérifier la date, la session, le vendeur, le fond, les espèces attendues/comptées, l'écart, le montant à remettre, les tickets et les signatures. Sans imprimante configurée, vérifier le message et l'aperçu texte, puis ouvrir Paramètres imprimante comme Propriétaire. La validation sur matériel réel reste à effectuer après l'achat de l'imprimante.

### Vérification manuelle du tableau de bord (M5-02)

Connecté comme Propriétaire, vérifier le CA du jour, choisir une semaine/mois/année et confirmer les bornes, puis essayer une plage personnalisée. Comparer les ventes validées à l'historique et confirmer qu'une vente annulée ne change pas le CA ni le panier moyen. Vérifier l'écart courant/précédent en Ariary et en pourcentage, l'affichage « Non comparable » quand la période précédente n'a aucun CA, puis se connecter comme Vendeur et confirmer que le tableau de bord n'est pas visible. Cette recette Windows n'a pas encore été exécutée.

**Impression des tickets (M4-04)** : après l'enregistrement réussi de la vente, le ticket est imprimé à partir des données persistées. En cas d'échec, la vente reste validée et l'erreur est affichée; le bouton « Réimprimer le ticket courant » et `Ctrl+P` relancent l'impression. L'autorisation et la lecture du ticket sont contrôlées dans Application, et le Vendeur est limité à ses ventes. La vérification manuelle avec une imprimante physique n'a pas été exécutée.

**Facture A4 (M4-05)** : la fenêtre d'encaissement propose la case « Facture A4 »; elle demande alors le nom obligatoire et le NIF/adresse facultatifs avant de valider la vente. Une facture peut aussi être demandée depuis une ligne du journal courant ou une vente de l'historique. Le PDF est enregistré via « Enregistrer sous… », puis ouvert par le lecteur PDF Windows par défaut. Si le rendu ou la sortie échoue, la vente et la facture persistée ne sont pas annulées; « Réessayer la facture » relance la génération ou la sortie. Le Propriétaire choisit un logo PNG/JPEG dans le panneau Paramètres; il est stocké dans SQLite et figé dans chaque facture émise. La recette manuelle du dialogue et du lecteur PDF n'a pas été exécutée.

**Paramètres imprimante et logo (M4-03/M4-05)** : le panneau Paramètres est visible uniquement au Propriétaire. Il permet de choisir une file Windows installée, la largeur du ticket, l'encodage mono-octet et l'index `ESC t n` propre au modèle; l'index ESC/POS n'est pas universel. « Imprimer la page de test » envoie des accents français, un EAN-13 et une commande de coupe. Le même panneau permet de choisir ou retirer le logo PNG/JPEG de facture (2 Mo maximum). Les fichiers sont décodés avant persistance; seule une copie est conservée en BLOB dans la base, et chaque nouvelle facture capture le logo courant sans changer les précédentes. Les files Windows, la persistance SQLite et le document test sont couverts par tests automatisés; la vérification manuelle avec une imprimante physique n'a pas été exécutée.

### Vérification manuelle de l'imprimante (M4-03)

Connecté comme Propriétaire, ouvrir Paramètres, choisir la file installée et régler la largeur et la page de codes documentées par le fabricant. Enregistrer, fermer puis rouvrir l'application pour vérifier la persistance. Imprimer la page de test et vérifier les accents, le code-barres EAN-13 et la coupe. Recommencer avec un nom de file invalide ou une imprimante hors ligne et confirmer qu'un échec est affiché sans message de succès. Cette recette matérielle n'a pas été exécutée; aucun modèle d'imprimante n'est disponible pour la valider.

### Vérification manuelle du journal M3-02

Connecté comme Vendeur, ouvrir une session, réaliser une vente espèces, une vente mixte et une vente avec paiement mobile, puis vérifier les montants par ticket, le cumul espèces, les autres modes et les totaux. Annuler une vente comme Propriétaire et vérifier le statut annulé, les totaux et le mouvement de remboursement. Confirmer que l'écran vendeur ne propose ni filtre de date ni accès aux sessions antérieures. Cette recette manuelle n'a pas été exécutée.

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
2. **Prix** : prix de détail et prix de gros (obligatoires, fixés par le Propriétaire), prix d'achat (optionnel, jamais visible du vendeur). Le prix de gros s'applique à partir de trois unités de la même variante.
3. **Image** : choix d'un fichier JPEG/PNG de 20 Mo maximum, aperçu avec recadrage carré centré ; l'image est convertie localement en JPEG carré 1024 × 1024 et en miniature 256 × 256, stockées sous `data/images/products` avec chemins relatifs.
4. **Variantes** : tableau couleur × taille généré (cases à cocher des tailles du référentiel, choix des couleurs) ; stock initial à zéro ; seuil de réapprovisionnement par défaut depuis les paramètres boutique. Le stock évolue ensuite par mouvements dédiés.
5. **Référencement** : à la validation, code produit par catégorie, SKU et code-barres EAN-13 interne sont générés puis affichés en lecture seule ; bouton « Prévisualiser l'étiquette » (V2).
6. Validation = **une seule transaction** ; en cas d'erreur, produit, variantes, audit et séquences sont annulés.
7. Depuis le catalogue, le Propriétaire peut désactiver le produit et ses variantes, ou une seule variante après confirmation explicite ; les références et historiques restent conservés. Une variante inactive n'est plus proposée dans les listes actives du catalogue et du stock.

## 6. Gestion du stock (Propriétaire)

- Le panneau Stock est réservé au Propriétaire ; les opérations restent également protégées par `ManageInventory` dans les cas d'usage.
- La liste paginée présente produit, couleur, taille, SKU, quantité en stock et seuil de réapprovisionnement, avec filtre stock bas.
- Une réception ajoute une quantité positive et peut enregistrer le coût unitaire et un motif. Un ajustement accepte un delta signé et exige un motif explicite.
- L'historique paginé affiche date métier, type, delta, coût unitaire, motif et utilisateur ; les mouvements sont append-only.
- Chaque mouvement, son audit et la mise à jour du solde sont persistés dans une seule transaction. Le stock négatif est refusé par défaut et n'est permis que si le réglage boutique l'autorise.

## 7. Principes UX

- **Vitesse d'abord** : la caisse est utilisable sans souris ; aucune confirmation inutile pour les actions courantes ; confirmation uniquement pour les actions destructrices (annulation, clôture, restauration).
- **Messages en français simple**, jamais de trace technique : « Stock insuffisant : il reste 1 pièce de T-shirt Noir M. »
- **États vides utiles** : « Aucune vente aujourd'hui. Ouvrez la caisse pour commencer. »
- **Accessibilité** : cibles ≥ 44 px, contraste AA, focus visible, ordre de tabulation logique, couleur **jamais seule** porteuse d'information (stock : couleur + texte).
- **Thème** : clair/sombre automatiques (`ThemeMode="System"`), police par défaut Segoe UI Variable.
- **Retour d'action** : toasts discrets (vente enregistrée, imprimée) ; l'échec d'impression propose « Réimprimer ».
- **Protection** : fermeture de l'application avec caisse ouverte → avertissement (pas de blocage) + sauvegarde.
- **Locale** : `fr-FR` ; séparateur de milliers = espace insécable ; saisie des montants tolérante (« 25000 », « 25 000 »).

## 8. Composants UI réutilisables (à créer **une seule fois**, voir [[12-CODE-REGISTRY]])

`MoneyTextBox` · `MoneyText` (affichage) · `ProductTile` · `VariantMatrix` · `QuantityStepper` · `PaymentLine` · `StockBadge` · `ConfirmDialog` · `ReasonDialog` (motif obligatoire) · `EmptyState` · `Toast` · `PageHeader` · `BanknoteCounter` (décompte des billets).

Les styles/couleurs sont centralisés dans `Resources/Styles` ; **aucune** couleur ni taille de police en dur dans les vues.
