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
  L[Connexion] --> S{Rôle et permissions}
  S -->|Vendeur| C[Caisse]
  S -->|Vendeur| J[Journal du jour]
  S -->|Vendeur, lecture seule| P[Produits]
  S -->|Propriétaire| ST[Stock]
  S -->|Propriétaire| D[Tableau de bord]
  D --> C
  D --> J
  D --> P
  D --> ST
  D --> V[Ventes]
  D --> CA[Caisses et versements]
  D --> U[Utilisateurs]
  D --> RF[Référentiels]
  D --> PA[Paramètres]
  D --> AU[Journal d'audit]
```

La fenêtre authentifiée comporte une barre latérale permanente (icônes Segoe Fluent), une barre haute « Connecté : nom (rôle) » avec l'état de la caisse et le verrouillage, puis un `ContentControl` qui affiche l'écran sélectionné. Les entrées non autorisées ne sont pas affichées; les cas d'usage continuent aussi de vérifier les permissions côté Application. Le Vendeur arrive sur Caisse et le Propriétaire sur Tableau de bord. Installation, connexion et changement obligatoire de mot de passe restent des écrans hors navigation authentifiée.

| Navigation vendeur | Navigation propriétaire |
|---|---|
| Caisse · Journal du jour · Produits (lecture) | Tableau de bord · Caisse · Ventes · Caisses et versements · Produits · Stock · Utilisateurs · Référentiels · Paramètres · Journal d'audit |

Une fonction correspond à une page dédiée; seuls les cadres de listes défilent. À 1366×768, la page doit rester visible à 100 % et à 125 % d'échelle. Les formulaires secondaires utilisent des dialogues ou des volets. Les rapports et sauvegardes ne sont pas ajoutés au menu avant leurs jalons.

## 2. Liste des écrans

| Écran | Rôle | Contenu clé | Règles liées |
|---|---|---|---|
| **Assistant 1ʳᵉ exécution** | — | Deux étapes : informations boutique, puis création du compte Propriétaire | AUTH-01 |
| **Connexion** | tous | Nom d'utilisateur, mot de passe avec affichage/masquage, message de verrouillage | BR-62 |
| **Caisse (POS)** | tous | Recherche/scan, grille produits, panier, remise, paiement | BR-01…13 |
| **Ouverture de caisse** | tous | Fond de caisse | BR-50 |
| **Journal du jour** | tous (vendeur : limité) | Tickets, heure, articles, total, mode, **À remettre**, cumul, annulée ? | BR-52, §5.3 |
| **Mouvements de caisse** | tous | Sortie/retrait/dépôt + motif | BR-58 |
| **Clôture de caisse** | tous | Comptage billets, écart, fond laissé, bordereau | BR-54…57 |
| **Tableau de bord** | Owner | Page dédiée : CA jour/semaine/mois/année, comparaison et panier moyen; M5-03 ajoute le classement des produits par quantité/CA et ses filtres | DSH-01…04, M5-03 |
| **Produits** | Owner (lecture : Vendeur) | Liste filtrable, fiche, variantes, image, SKU/code-barres | PRD-* |
| **Stock** | Owner | Niveaux, mouvements, réception, ajustement, alertes | STK-* |
| **Ventes (historique)** | Owner | Page dédiée; filtres date/ticket/vendeur, détail fondé sur les instantanés, émission de facture, **annulation** avec motif | VTE-05…07 |
| **Caisses et versements** | Owner | Page dédiée : sessions, écarts, filtres/pagination, versements en attente et confirmation de réception | BR-57 |
| **Rapports** | Owner | Pages dédiées : tableau de bord M5-02/M5-03 et analyses M5-04 par catégorie, vendeur et mode de paiement, marge brute et stock mort; graphiques des CA par catégorie/vendeur et montants par mode en M5-05; export CSV M5-06 de l'analyse chargée | §7 de [[04-Regles-Metier]] |
| **Utilisateurs** | Owner | Page dédiée : création, changement de rôle, réinitialisation de mot de passe et désactivation | AUTH-03 |
| **Référentiels** | Owner | Catégories ↔ tailles, tailles, couleurs, modes de paiement | PRD-01…03 |
| **Paramètres** | Owner | Boutique, imprimante + test, sauvegardes, réinitialisation usine avec confirmation du mot de passe propriétaire, remise max vendeur | SYS-* |
| **Journal d'audit** | Owner | Filtres date/utilisateur/action | SYS-02 |

L'export CSV de la page Rapports inclut la période, les analyses par catégorie/vendeur/mode de paiement, la marge brute et le stock mort. Il utilise `;`, UTF-8 avec BOM pour Excel et un nom de fichier contenant les bornes de période. L'action est désactivée avant le chargement du rapport et réservée au Propriétaire.

Dans Paramètres, **Réinitialiser l'application** ouvre une confirmation modale demandant le mot de passe du Propriétaire. Après vérification, l'application crée et contrôle une sauvegarde SQLite dans `%ProgramData%\U-tech\data\Backups\PreReset_[date].bak`; si la sauvegarde échoue, aucune donnée n'est supprimée. Elle recrée ensuite le schéma et les référentiels seedés depuis les migrations, supprime les images locales de produits et redémarre vers l'assistant de première configuration. Tous les comptes, y compris le Propriétaire, sont supprimés; les données de sauvegarde sont conservées.

## 2.1 Écrans d'authentification — wireframes

`AuthCard` est centré horizontalement et verticalement, d'une largeur de 420 px (réduite si nécessaire, minimum 320 px), avec une marge de 24 px. Les champs remplissent la carte; le nom U-tech reste visible en haut, suivi du nom de la boutique après la première configuration. Toutes les chaînes sont dans `Strings.resx` et les surfaces/texte utilisent les brosses du thème.

**Connexion** :

```text
┌──────────────────────────────────────────┐
│                 U-tech                   │
│              Boutique U                  │
│                                          │
│ Connexion                                │
│ Nom d'utilisateur                       │
│ [____________________________________]   │
│ Mot de passe                             │
│ [••••••••••••••••••••••••] [œil]        │
│ Verr. Maj activé                         │
│ [             Se connecter             ] │
│ ┌ message d'erreur (zone réservée) ─────┐│
│ └───────────────────────────────────────┘│
└──────────────────────────────────────────┘
```

Le focus initial est sur Nom d'utilisateur; Entrée déclenche « Se connecter » et Tab suit l'ordre des champs, du bouton œil puis de l'action principale. Le bouton œil occupe sa propre colonne, sans recouvrir le texte. Les erreurs restent sous le bouton dans une zone réservée : identifiants invalides (« Identifiant ou mot de passe incorrect. »), verrouillage avec durée, ou message neutre pour un compte désactivé. L'avertissement Verr. Maj n'est visible que lorsque la touche est active.

**Première configuration — étape 1 sur 2** :

```text
┌──────────────────────────────────────────┐
│                 U-tech                   │
│                                          │
│ Étape 1 sur 2                            │
│ Première configuration                  │
│ Bienvenue. Ces informations apparaîtront │
│ sur vos tickets et factures. Vous pourrez│
│ les modifier plus tard dans Paramètres.  │
│ La boutique                              │
│ Nom de la boutique *                     │
│ [____________________________________]   │
│ Adresse                                  │
│ [____________________________________]   │
│ Téléphone                                │
│ [____________________________________]   │
│ NIF (facultatif)                         │
│ [____________________________________]   │
│ Imprimés si renseignés.                  │
│ STAT (facultatif)                        │
│ [____________________________________]   │
│ Imprimés si renseignés.                  │
│ * champ obligatoire                      │
│ [                 Suivant              ] │
└──────────────────────────────────────────┘
```

Le texte d'aide sous NIF et STAT précise qu'ils ne sont imprimés que lorsqu'ils sont renseignés. Le focus initial va sur Nom de la boutique; Entrée passe à l'étape 2 lorsque la boutique est valide. Une erreur de validation apparaît sous son champ et près du bouton. La carte doit tenir sans défilement à 1366 × 768, à 100 % et 125 %; ce critère reste à vérifier visuellement.

**Première configuration — étape 2 sur 2** :

```text
┌──────────────────────────────────────────┐
│                 U-tech                   │
│                                          │
│ Étape 2 sur 2                            │
│ Votre compte Propriétaire                │
│ Identifiant *                            │
│ [____________________________________]   │
│ Sert à vous connecter, ex. G-01,         │
│ sans espaces.                            │
│ Nom affiché *                            │
│ [____________________________________]   │
│ Mot de passe *                           │
│ [____________________________________]   │
│ □ 8 caractères minimum                   │
│ Confirmer le mot de passe *              │
│ [____________________________________]   │
│ ✓ Les mots de passe sont identiques      │
│ * champ obligatoire                      │
│ raison de validation près des boutons    │
│ [Précédent] [Créer le compte Propriétaire]│
└──────────────────────────────────────────┘
```

La règle des 8 caractères est visible avant la saisie et sa coche suit la validation; la confirmation signale en direct si les deux mots de passe sont identiques. « Créer le compte Propriétaire » reste désactivé tant que le formulaire est invalide. Les erreurs apparaissent sous les champs concernés et une raison près des actions. Précédent conserve les valeurs non secrètes et les mots de passe saisis; après une erreur serveur, seuls les mots de passe sont vidés. Entrée déclenche Créer quand le formulaire est valide.

**Recette manuelle à effectuer — non exécutée** : sur une base de développement vierge, parcourir l'assistant avec Entrée et Tab, vérifier les erreurs et la conservation des valeurs avec Précédent, puis créer le Propriétaire et se connecter. Sur une base configurée, contrôler l'affichage/masquage du mot de passe, Verr. Maj, les messages d'identifiants invalides, de compte désactivé et de verrouillage. Répéter Connexion et les deux étapes de configuration en modes clair/sombre à 100 % et 125 % sur un écran 1366 × 768; confirmer centrage, focus, contraste, ordre clavier et absence de défilement. À la demande du Propriétaire, la revue visuelle globale est regroupée en fin de M5-UX; le 9 novembre 2026, il a explicitement autorisé M5-03 avant cette revue, sans que cela valide visuellement M5-UX.

**Tableau de bord (M5-02)** : le Propriétaire voit le CA, le CA de la période précédente de même durée, l'écart en Ariary et en pourcentage, ainsi que le panier moyen. Les périodes jour/semaine/mois/année utilisent une date de référence; « Personnalisée » demande deux dates inclusives. Les mesures ne comptent que les ventes validées. Sans vente, l'écran affiche un message explicite; si le CA précédent est nul, le pourcentage indique « Non comparable ».

**Produits les plus vendus (M5-03)** : le tableau de bord classe les produits par quantité vendue (puis CA) ou par CA (puis quantité), avec filtres période, catégorie et genre, et une option de détail par couleur/taille. Le CA du classement utilise le total net des lignes de vente; seules les ventes validées de la période métier sont retenues.

**Recette manuelle M5-03 (non exécutée)** : sur Windows, ouvrir le Tableau de bord en Propriétaire, changer la période puis comparer les tris quantité/CA; appliquer successivement une catégorie et un genre, puis activer le détail par couleur/taille. Vérifier la période métier, les résultats vides, l'ordre de classement et les montants formatés en Ariary. Répéter en modes clair/sombre et aux échelles 100 %/125 %; la recette et le peaufinage visuels restent à effectuer avant la clôture de M5-UX.

**Rapports d'analyse (M5-04)** : page Propriétaire distincte, avec les mêmes choix de période que le tableau de bord. Les onglets regroupent le CA net et les quantités par catégorie et vendeur, les montants et le nombre de paiements enregistrés par mode, puis la marge brute et les variantes encore en stock sans vente depuis 60 jours (seuil réglable). La marge utilise le coût figé à la vente; les lignes sans coût sont exclues de la marge et leurs nombres/unités sont affichés séparément. Comme la remise globale n'est pas persistée par ligne, elle est répartie au prorata des montants nets de lignes, arrondie à l'Ariary inférieur, puis le reliquat est affecté aux plus grands restes fractionnaires (égalité départagée par l'identifiant de ligne), afin que les catégories totalisent le CA net réel. Les variantes sans vente historique sont également signalées.

**Recette manuelle M5-04 (non exécutée)** : en Propriétaire, comparer période personnalisée et période métier aux ventes validées de référence; vérifier les ventes annulées exclues, les répartitions de remise globale totalisant le CA, les paiements fractionnés comptés comme paiements, la marge avec/sans coût et les bornes du stock mort (60 jours inclus, 59 exclus, jamais vendu). Confirmer que le Vendeur ne voit pas la navigation Rapports. Répéter modes clair/sombre et échelles 100 %/125 %; la recette et le peaufinage visuels restent à réaliser dans la revue finale M5-UX.

## 3. Écran Caisse — wireframe validé

```text
┌────────────────────────────────────────────────────────────────────────────────┐
│ Connecté : Rivo (Vendeur)  Caisse ouverte depuis 08:02 · fond 20 000 Ar  [🔒] │
├──────────────────────────────────────┬─────────────────────────────────────────┤
│ CATALOGUE                            │ PANIER                                  │
│ [Scanner ou rechercher              ]│ T-shirt · Noir · M                     │
│  (nom, SKU, code-barres)  [F2]       │  [−] 2 [+] 25 000 Ar · détail [Retirer]│
│ [Catégorie v] [Genre v] [Couleur v]  │ Jean · Bleu · 42                        │
│                                      │  [−] 1 [+] 65 000 Ar · détail [Retirer]│
│ ┌────────────┐ ┌────────────┐        │ ─────────────────────────────────────── │
│ │ Image      │ │ Image      │        │ Sous-total                    115 000 Ar│
│ │ Nom        │ │ Nom        │        │ [Gros] si le seuil produit est atteint │
│ │ Prix détail│ │ Prix détail│        │ Remise (%) [          ] (Propriétaire)  │
│ │ ● Stock 12 │ │ ● Stock bas│        │ Remise (Ar) [        ] (Propriétaire)  │
│ └────────────┘ └────────────┘        │ [Remise F3] (Vendeur)                   │
│                                      │ TOTAL                       115 000 Ar│
│ (catalogue visible par défaut)       │ [Vider le panier] [Mettre en attente F4]│
│                                      │                      [ENCAISSER F12]    │
├──────────────────────────────────────┴─────────────────────────────────────────┤
│ Raccourcis : F2 Rechercher · F3 Remise · F4 Mettre en attente (5 max) ·       │
│ F6 Journal du jour · F9 Mouvement de caisse · F12 Encaisser ·                 │
│ Ctrl+P Réimprimer le dernier ticket · Ctrl+L Verrouiller                       │
└────────────────────────────────────────────────────────────────────────────────┘
```

Le contenu reste sur un seul écran sans défilement de page à 1366 × 768, à 100 % et à 125 % d'échelle; seuls les cadres catalogue et panier peuvent faire défiler leur liste. Les colonnes restent côte à côte. Le champ « Scanner ou rechercher (nom, SKU, code-barres) » garde le focus après chaque ajout et F2 le refocalise. À l'ouverture, le catalogue est affiché; « Aucun produit » n'apparaît qu'après une recherche sans résultat. La pastille de stock combine couleur issue du thème et libellé explicite (disponible, stock bas ou épuisé).

Un clic sur une tuile ouvre un sélecteur couleur × taille indiquant le stock de chaque variante; les cases à stock nul sont grisées et non sélectionnables. Le panier affiche la quantité modifiable par −/+, le prix unitaire appliqué et la suppression de ligne. Le badge « Gros » apparaît dès que le total des unités du même produit atteint 3, toutes ses variantes (couleurs et tailles) incluses. Le Vendeur voit un bouton « Remise » ouvrant l'autorisation du Propriétaire; le Propriétaire voit les champs « Remise (%) » et « Remise (Ar) ». La remise reste une réduction de prix, sans autre unité visible. F4 permet de mettre en attente ou reprendre un panier, avec cinq paniers maximum.

Quand la caisse est fermée, le statut devient « Caisse fermée »; la vente et les commandes de panier sont bloquées par un message explicite et le bouton « Ouvrir la caisse » est présenté. La barre du haut affiche autrement « Caisse ouverte depuis <heure> · fond <montant> Ar ». Les textes et états utilisent `Strings.resx` et les brosses du thème, sans couleurs codées en dur.

**Réalisation M5-UX — étape Caisse** : `CashierView` est désormais l'écran unique affiché pour la Caisse; la vue monolithique ne contient plus ses anciens blocs de vente et de paniers suspendus. Les opérations existantes restent réutilisées, y compris le paiement modal, les mouvements, les paniers en attente et la clôture en trois étapes. Le Propriétaire a confirmé la recette Windows en modes clair/sombre et aux échelles 100 %/125 % avant la migration de Produits.

**Fenêtre modale Encaisser (F12)** :

```text
┌───────────────────────────────────────────────┐
│ ENCAISSEMENT                                  │
│ TOTAL : 115 000 Ar                            │
│ Mode de paiement [Espèces v] [Montant      ]  │
│ Espèces reçues    [             ]             │
│ Rendu monnaie     5 000 Ar                    │
│ [5 000] [10 000] [20 000] [50 000]            │
│ Référence mobile money [                    ] │
│ [ ] Facture A4                                │
│                    [Annuler] [Valider vente]  │
└───────────────────────────────────────────────┘
```

Le total et la monnaie à rendre sont affichés en grand, la monnaie étant la valeur la plus visible après le total. La fenêtre présente les modes actifs et autorise le paiement mixte; les coupures rapides ne s'affichent que pour les espèces. Une référence est demandée pour les modes qui l'exigent, notamment le mobile money. La case « Facture A4 » permet de saisir les coordonnées client avant validation. La validation enregistre la vente et son ticket de façon atomique; l'impression suit l'enregistrement et peut être relancée avec le bouton prévu.

## 4. Écran Produits — wireframe validé

**Liste des produits** (le Vendeur dispose d'une vue en lecture seule) :

```text
┌────────────────────────────────────────────────────────────────────────────────┐
│ PRODUITS                                  [Nouveau produit]                    │
│ [Rechercher nom ou code] [Catégorie v] [Genre v] [ ] Stock bas                 │
├────────┬──────────┬────────────┬────────────┬────────────┬───────────┬─────────┤
│ Image  │ Code     │ Nom        │ Catégorie  │ Prix détail│ Prix gros │Stock total│
├────────┼──────────┼────────────┼────────────┼────────────┼───────────┼─────────┤
│ [img]  │ TS-001   │ T-shirt    │ Hauts      │ 25 000 Ar  │ 20 000 Ar │ 12      │
│ [img]  │ JE-002   │ Jean       │ Pantalons  │ 65 000 Ar  │ —         │ 4       │
├────────────────────────────────────────────────────────────────────────────────┤
│                                  [Précédent]  1 / 4  [Suivant]                 │
└────────────────────────────────────────────────────────────────────────────────┘
```

La liste filtre par recherche, catégorie, genre, couleur, taille et stock bas; la pagination reste en bas de la liste. Le Vendeur voit les détails et variantes en lecture seule, sans prix d'achat ni commandes de modification. « Nouveau produit », réservé au Propriétaire, ouvre une page dédiée avec une seule étape visible à la fois :

```text
┌────────────────────────────────────────────────────────────────────────────────┐
│ Nouveau produit — étape 2/4 : Prix                                             │
│ [1 Identité] ───────── [2 Prix] ───────── [3 Image] ───────── [4 Variantes]    │
├───────────────────────────────────┬──────────────────────────────────────────┤
│ Prix de détail *                  │ [                   ] Ar                  │
│ Prix de gros (facultatif)         │ [                   ] Ar                  │
│ Coût d'achat (facultatif)         │ [                   ] Ar                  │
│                                   │ Message français si gros ≥ détail          │
├───────────────────────────────────┴──────────────────────────────────────────┤
│                                      [Précédent] [Continuer]                   │
└────────────────────────────────────────────────────────────────────────────────┘
```

À l'étape Variantes, le Propriétaire choisit les couleurs et les tailles disponibles pour la catégorie. Le produit est décliné selon les combinaisons sélectionnées (couleur × taille) :

```text
[x] Noir   [ ] Bleu
[x] S      [x] M      [ ] L      [ ] XL

Stock initial de chaque variante : 0
```

La saisie ne modifie pas le stock : toute nouvelle variante commence à zéro, et les quantités évoluent ensuite uniquement via les mouvements de stock. Le code produit, les SKU et les codes-barres sont attribués par le cas d'usage pendant la transaction; ils ne sont donc pas prédits avant confirmation. Après succès, l'écran affiche ces références en lecture seule et propose « Créer un autre produit » ou « Voir la liste ».

Le parcours contient **Identité** (nom, description, catégorie, genre), **Prix** (détail, gros, achat), **Image** (choisir/retirer et aperçu), puis **Variantes**. Les champs numériques sont limités à 150–300 px; les formulaires utilisent deux colonnes et les commandes Précédent/Suivant sont alignées à droite. Les textes viennent de `Strings.resx`; couleurs et états proviennent du thème. La contrainte métier du §5 sur le prix de gros est désormais appliquée par `Product.Create` via `CreateProductHandler` (voir Q-21 dans [[11-Decisions-Risques-Questions]]). « Versement » désigne l'argent remis au Propriétaire; « remise » désigne uniquement une réduction de prix.

**Réalisation M5-UX — étape Produits** : la liste et la création sont maintenant une page dédiée; les filtres, pagination, détails/variantes et désactivation réutilisent `ProductListViewModel`, et la création réutilise `CatalogProductViewModel` et `CreateProductHandler`. Le parcours de création présente une étape à la fois. Les nouvelles variantes gardent un stock initial nul; les références générées sont affichées seulement après confirmation. La recette visuelle à 1366 × 768, à 100 %/125 % et en modes clair/sombre reste à effectuer par le Propriétaire avant une autre migration d'écran.

**Recette manuelle M5-UX Produits (non exécutée)** : sur Windows, ouvrir Produits en modes clair et sombre à 1366 × 768, à 100 % puis 125 %. Comme Propriétaire, vérifier les filtres, la pagination, les variantes, les commandes de désactivation et l'ouverture/annulation du parcours; parcourir Identité → Prix → Image → Variantes dans les deux sens, confirmer le retrait d'image et le stock initial nul, puis créer un produit de test. Vérifier que les références générées apparaissent après succès, que « Créer un autre produit » réinitialise le formulaire et que « Voir la liste » rafraîchit le catalogue. En Vendeur, confirmer que la liste et les détails restent consultables sans prix d'achat ni commandes de création/désactivation. La recette visuelle fait partie de la revue globale M5-UX regroupée en fin de phase; M5-03 peut être implémenté par décision explicite du Propriétaire avant cette recette, qui reste requise pour clôturer M5-UX.

**Réalisation M5-UX — étape Stock** : l'inventaire et son historique sont maintenant dans `StockView`, une page distincte mappée par le shell. Elle réutilise `InventoryViewModel`, ses filtres, paginations, mouvements et protections Application; aucun calcul ni enregistrement métier n'a été ajouté. Le Stock est réservé au Propriétaire conformément à `ManageInventory` et à la règle §6; le Vendeur ne voit pas la navigation Stock.

**Correctif chargement M5-UX** : `DashboardView`, `ReportsView` et `CashSessionsView` étaient instanciées par leurs `DataTemplate`, mais restaient visuellement vides parce que leurs fichiers XAML n'avaient pas de constructeur appelant `InitializeComponent()`. Chaque vue possède maintenant son code-behind d'initialisation. `PageRenderingTests.Bug_M5UX_EmptyViews_RendersDashboardReportsAndCashSessions` vérifie le contenu visible, son `DataContext` et le hit-test sur une étiquette réelle. La vérification visuelle manuelle Windows reste requise à 1366 × 768, en modes clair/sombre et échelles 100 %/125 %.

**Recette manuelle M5-UX Stock (non exécutée)** : sur Windows à 1366 × 768, vérifier Stock comme Propriétaire en modes clair/sombre et à 100 %/125 %. Filtrer le stock bas, sélectionner une variante, recevoir une quantité positive avec coût/motif, puis vérifier solde et historique; faire un ajustement signé avec motif et vérifier le résultat. Confirmer les paginations de l'inventaire et de l'historique, les erreurs de saisie et la mise à jour des messages. En Vendeur, vérifier que l'entrée Stock n'est pas proposée et que l'accès direct est refusé. La revue visuelle détaillée est regroupée en fin de M5-UX.

**Historique des ventes (Propriétaire)** : filtres documentés par numéro de ticket, bornes de date métier et vendeur ; pagination ; détail des lignes et paiements à partir des instantanés conservés. Le Vendeur ne voit ni l'écran ni les commandes correspondantes ; la protection est aussi appliquée dans les handlers.

**Paniers en attente** : conservés en mémoire pour la session utilisateur uniquement, sans réservation du stock ; la reprise vérifie à nouveau l'état actif des références et le stock. Ils sont supprimés au verrouillage/déconnexion.

**Clôture de caisse (M3-05)** : dans l'écran Caisse, saisir le nombre de billets pour chaque coupure (20 000, 10 000, 5 000, 2 000, 1 000, 500, 200 et 100 Ar), puis le fond laissé. Le total compté, les espèces attendues, l'écart et le montant du versement sont prévisualisés; un écart exige un motif. La confirmation clôture la session avec audit et crée un versement lié; une sauvegarde SQLite est déclenchée après le commit. Le bordereau de versement est présenté à l'écran et peut être imprimé depuis la boîte de dialogue Windows. La confirmation de réception reste M3-06.

### Vérification manuelle de clôture (M3-05)

Connecté comme Vendeur, ouvrir une caisse et réaliser plusieurs ventes. Compter les coupures dans la grille, vérifier le total, puis saisir le fond laissé et actualiser l'aperçu. Vérifier qu'un écart sans motif est refusé, qu'un motif valide permet de clôturer, et que le versement égale les espèces comptées moins le fond laissé. Après clôture, vérifier le bordereau (date, session, vendeur, fond, espèces attendues/comptées, écart, versement, tickets, signatures), lancer son impression Windows, et vérifier qu'une copie `utech-after-close-*.db` contient la session clôturée et son versement. Cette recette manuelle n'a pas été exécutée.

**Réception des versements (M3-06)** : sur l'écran principal après connexion comme Propriétaire, le badge affiche le nombre de versements non confirmés et chaque ligne donne session, date et montant. Le bouton « Confirmer la réception » enlève le versement de la liste après enregistrement de l'horodatage, de l'identifiant du Propriétaire et de l'audit. Le Vendeur ne voit ni badge ni lignes.

### Vérification manuelle de réception (M3-06)

Clôturer une session avec un versement, puis se connecter comme Propriétaire : vérifier que le badge apparaît avec le bon nombre et que la ligne affiche le montant attendu. Confirmer la réception, vérifier que le badge/l'entrée disparaît et que l'identité, l'heure UTC et l'audit sont enregistrés. Se connecter comme Vendeur et confirmer que ces informations ne sont pas visibles. Cette recette manuelle n'a pas été exécutée.

**Registre propriétaire des caisses (M3-07)** : le Propriétaire consulte les sessions ouvertes et clôturées, triées par date métier décroissante, avec filtres par dates et utilisateur d'ouverture et pagination de 25 lignes. Chaque ligne affiche le vendeur, l'état, le fond d'ouverture, les espèces attendues/comptées, l'écart et son motif, le fond laissé, le versement et son état de réception; un versement reçu indique aussi la date UTC et le Propriétaire confirmateur. Sans vendeur sélectionné, le filtre inclut tous les utilisateurs. L'écran et le cas d'usage exigent `ViewSalesHistory`; le Vendeur ne voit pas le panneau et est aussi refusé avant lecture du store.

### Vérification manuelle du registre M3-07

Connecté comme Propriétaire, ouvrir « Caisses et versements » et vérifier que les sessions ouvertes et clôturées apparaissent par date décroissante. Filtrer par dates et vendeur, parcourir les pages, puis comparer une session avec écart à son bordereau. Vérifier qu'un versement non confirmé est marqué « En attente » et qu'un versement reçu indique la date UTC et le nom du Propriétaire. Se connecter comme Vendeur et confirmer que le registre n'est pas affiché. Cette recette manuelle Windows n'a pas été exécutée.

**Annulation** : action Owner seulement, motif obligatoire et confirmation ; une vente déjà annulée est refusée. La remise en stock est journalisée ; un remboursement espèces écrit un mouvement négatif sur la session ouverte du jour.

**Journal de caisse** : dans la page Journal dédiée, le Vendeur consulte uniquement le journal de la session ouverte pour la date métier courante; il ne dispose d'aucun sélecteur de date ou d'accès aux sessions précédentes. Chaque ticket affiche son total, son statut, les espèces conservées et le cumul espèces; les paiements non-espèces sont détaillés par mode. Le résumé affiche les ventes validées/annulées, le fond d'ouverture, les totaux par mode, les mouvements signés et les espèces attendues. Le journal est actualisé après validation d'une vente et après annulation. Le journal propriétaire multi-sessions est prévu en M3-07.

**Réalisation M5-UX — étape Journal** : le journal courant est extrait de `MainWindow` dans `CashJournalView` et affiché via `ContentControl` quand la page Journal est active. Il conserve les actions d'ouverture/clôture, les totaux, la liste des tickets, l'émission de facture et l'impression du récapitulatif en réutilisant `SalesOperationsViewModel`. La liste des tickets est le seul panneau défilant de cette page.

Le journal courant propose « Imprimer le récapitulatif du jour » sur le ticket thermique; après clôture, le bordereau de versement peut être imprimé depuis le même écran. Les deux utilisent les réglages ESC/POS et conservent un aperçu texte si l'imprimante n'est pas configurée; le Propriétaire peut alors ouvrir Paramètres imprimante.

**Recette manuelle M5-UX Journal (non exécutée)** : sur Windows à 1366 × 768, vérifier le Journal en modes clair/sombre et à 100 %/125 %. Comme Vendeur, ouvrir une caisse, effectuer une vente en espèces puis une vente mixte/non-espèces, annuler une vente selon les droits et comparer les totaux, espèces cumulées, modes et états au journal; vérifier le récapitulatif imprimé ou l'aperçu si l'imprimante n'est pas configurée. Vérifier l'émission de facture depuis une vente et les commandes d'ouverture/clôture selon l'état de la session. En Propriétaire, confirmer l'accès au journal de caisse courant, sans confusion avec l'historique multi-sessions. La revue visuelle globale est regroupée en fin de M5-UX.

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

**Paramètres imprimante, logo et sauvegarde (M4-03/M4-05/M6-01)** : le panneau Paramètres est visible uniquement au Propriétaire. Il permet de choisir une file Windows installée, la largeur du ticket, l'encodage mono-octet et l'index `ESC t n` propre au modèle; l'index ESC/POS n'est pas universel. « Imprimer la page de test » envoie des accents français, un EAN-13 et une commande de coupe. Le même panneau permet de choisir ou retirer le logo PNG/JPEG de facture (2 Mo maximum). Les fichiers sont décodés avant persistance; seule une copie est conservée en BLOB dans la base, et chaque nouvelle facture capture le logo courant sans changer les précédentes. La section Sauvegarde propose une création manuelle et une restauration guidée; elle affiche le chemin et l'heure locale du fichier, les copies USB réussies et les éventuels avertissements. La restauration vérifie l'intégrité, crée une sauvegarde de sécurité de l'état courant, remplace la base et redémarre. La sauvegarde automatique quotidienne est vérifiée au démarrage et le même service est déclenché après clôture. Les fichiers SQLite utilisent l'API en ligne, sont stockés sous `ProgramData\U-tech\data\backups` et copiés dans `U-tech\backups` sur chaque support amovible prêt détecté; la rétention garde les 30 plus récentes et une par mois. Les tests automatisés couvrent ces flux; la recette manuelle de l'action Paramètres et d'une clé USB reste à effectuer.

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
2. **Prix** : prix de détail obligatoire, prix de gros facultatif et strictement inférieur au détail, prix d'achat facultatif et jamais visible du Vendeur. Le prix de gros s'applique dès trois unités du même produit, toutes ses variantes (couleurs et tailles) incluses.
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

## 8. Composants UI réutilisables (à créer **une seule fois**, voir [[CODE-REGISTRY]])

`MoneyTextBox` · `MoneyText` (affichage) · `ProductTile` · `VariantMatrix` · `QuantityStepper` · `PaymentLine` · `StockBadge` · `ConfirmDialog` · `ReasonDialog` (motif obligatoire) · `EmptyState` · `Toast` · `PageHeader` · `BanknoteCounter` (décompte des billets).

Les styles/couleurs sont centralisés dans `Resources/Styles` ; **aucune** couleur ni taille de police en dur dans les vues.

### Passe de finition visuelle M5-UX

La coque réunit le titre de page dans `PageHeader`, l'identité de l'utilisateur et un `StatusPill` de caisse cliquable vers la Caisse. La navigation est regroupée par sections localisées; « Verrouiller » conserve l'identifiant pour la prochaine connexion, tandis que « Se déconnecter » l'efface. L'ouverture et la clôture restent dans la page Caisse et le Journal.

`StockBadge` communique la quantité et l'état disponible/faible/épuisé par un libellé et une couleur du thème. `EmptyState` est partagé par la Caisse, l'historique des ventes, le tableau de bord et les analyses. `ToastHost` présente les retours de succès avec l'action de réimpression déjà disponible. Les cartes d'indicateurs du tableau de bord et la typographie réutilisent les styles de `Theme.xaml`; aucun calcul de vente ni aucune règle métier n'est ajouté par ces contrôles.

**Recette manuelle à effectuer avant clôture** : suivre la checklist de `RECETTES.md` sous Windows à 1366 × 768, en clair/sombre et à 100 %/125 %. Cette vérification visuelle n'a pas été exécutée par les tests automatisés et reste à confirmer par le Propriétaire.
