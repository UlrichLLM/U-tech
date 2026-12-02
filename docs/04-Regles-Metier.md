---
title: 04 — Règles métier
tags: [u-tech, regles-metier, caisse, vente, rapports]
status: draft-v1
---

# 04 — Règles métier

Retour : [[00-INDEX]] · Données : [[03-Modele-de-donnees]] · Écrans : [[05-Ecrans-et-UX]]

> [!important] Source de vérité
> Toute règle ci-dessous (`BR-xx`) doit avoir **au moins un test** dont le nom ou le commentaire cite son identifiant. En cas de doute : ne pas deviner, ajouter une question dans [[11-Decisions-Risques-Questions]].

### Glossaire d'interface

- **Remise** : réduction du prix de vente, exprimée en pourcentage ou en Ariary.
- **Versement** : argent de la caisse remis au Propriétaire après clôture. L'interface dit « versement », « Caisses et versements », « Versements en attente » et « Bordereau de versement »; les noms techniques `CashRemittance` restent inchangés.

## 1. Vente

| ID | Règle |
|---|---|
| BR-01 | Une vente exige une **caisse ouverte** (`CashSession.Status = Open`). Sinon : « Ouvrez la caisse avant de vendre ». |
| BR-02 | Une ligne = une **variante** (couleur × taille) active, quantité entière ≥ 1, ≤ stock disponible (sauf `AllowNegativeStock`). |
| BR-03 | Prix unitaire = `WholesalePriceAr` du produit dès 3 unités cumulées de ce produit, toutes ses variantes (couleurs et tailles) incluses ; sinon `PriceOverrideAr` de la variante si défini, sinon `SalePriceAr` du produit. Le prix est **figé** dans `SaleLine.UnitPriceAr` (le vendeur ne le modifie pas). |
| BR-04 | Remise : par ligne ou globale, en % (points de base) ou montant. Vendeur : plafonnée par `MaxSellerDiscountBp` (défaut **0** → remise réservée au Propriétaire). Total jamais < 0. |
| BR-05 | `Subtotal = Σ lignes` ; `Total = Subtotal − Remises`. Pas de TVA (`TaxEnabled = 0`). Tous les calculs via `Money` (entiers, arrondi half-up). |
| BR-06 | Paiement : Σ des paiements affectés = `Total` exactement. Plusieurs modes possibles (ex. 20 000 Ar espèces + 10 000 Ar MVola). |
| BR-07 | Espèces : `Tendered ≥ Amount` ; `Change = Tendered − Amount`, rendu en espèces. Le montant **conservé en caisse** = `Amount`, pas `Tendered`. |
| BR-08 | Mobile money : référence de transaction **obligatoire** (`RequiresReference`). Ces paiements **ne sont pas** de l'espèces (voir §5). |
| BR-09 | À la validation, **dans une seule transaction** : numéro de ticket, `Sale`, `SaleLines`, `Payments`, `StockMovement(Sale)` par ligne, `QuantityOnHand`, `AuditLog`. Tout ou rien. |
| BR-10 | **Numéro de ticket** : `T-{année}-{séquence 6 chiffres}`, **sans trou**, continu sur l'année, jamais réutilisé, attribué dans la transaction de BR-09. |
| BR-11 | L'impression suit le `COMMIT`. Échec d'impression → vente conservée, message, bouton « Réimprimer ». |
| BR-12 | Une vente validée est **immuable**. Les seules évolutions : annulation (§3), facture associée (§2). |
| BR-13 | Panier en attente : conservé en mémoire pour la session de caisse seulement ; **ne réserve pas** le stock. Revalidé à la reprise. |
| BR-14 | Le Propriétaire fixe le prix de détail et le prix de gros d'un produit. Dès **3 unités du même produit** dans le panier, toutes ses variantes (couleurs et tailles) incluses, chaque unité de ce produit est facturée au prix de gros. Le prix de gros est enregistré dans la vente. |

## 2. Facture (document A4)

| ID | Règle |
|---|---|
| BR-20 | Toute vente a un **ticket**. Une **facture** est créée à la demande, liée à une vente `Completed`, une seule par vente. |
| BR-21 | Numéro `F-{année}-{séquence 5 chiffres}`, **sans trou**, séquence distincte du ticket. |
| BR-22 | Mentions : identité boutique (nom, adresse, tél, **NIF**, **STAT**), numéro, date, client (nom ; NIF/adresse optionnels), lignes, remises, total en chiffres **et en lettres (français)**, modes de paiement. Pas de TVA tant que `TaxEnabled = 0`. |
| BR-23 | Facture d'une vente annulée : interdite ; si déjà émise, l'annulation de la vente génère la mention **ANNULÉE** à la réimpression. |
| BR-24 | Seul le Propriétaire émet/réimprime une facture hors du jour courant. |

> [!warning] Mentions légales
> Les mentions exactes exigées par la DGI (et la facturation électronique à venir) doivent être **confirmées par le comptable** de la boutique avant la mise en service. Voir [[11-Decisions-Risques-Questions]] R-05.

## 3. Annulation de vente (Propriétaire uniquement)

```mermaid
stateDiagram-v2
  [*] --> Completed: Vente validée
  Completed --> Cancelled: Annulation (Owner + motif)
  Cancelled --> [*]
```

| ID | Règle |
|---|---|
| BR-30 | Seul le rôle `Owner` peut annuler (`Permission.CancelSale`). Le vendeur n'a **ni bouton ni droit**. |
| BR-31 | Motif **obligatoire** (≥ 5 caractères). Une vente ne s'annule qu'**une fois**. |
| BR-32 | L'annulation crée un `SaleCancellation`, passe `Sale.Status = Cancelled`, génère un `StockMovement(SaleCancellation)` **positif** par ligne (remise en stock) dans la même transaction, écrit dans l'audit. |
| BR-33 | Si une facture existe, elle est marquée annulée. Le **numéro de ticket reste** attribué (pas de trou). |
| BR-34 | Remboursement : le Propriétaire choisit le mode (espèces → **mouvement de caisse négatif** sur la session **ouverte**). |
| BR-35 | **Session déjà clôturée** : elle reste **intacte** ; l'effet financier est enregistré dans la session ouverte du jour (`BusinessDate` de l'annulation) avec référence à la vente d'origine. |
| BR-36 | Les rapports comptent la vente annulée **ni en CA ni en stock vendu** (filtre `Status = Completed`), mais l'annulation est visible dans le journal d'audit. |

## 4. Stock

| ID | Règle |
|---|---|
| BR-40 | Le stock ne change **que** par `StockMovement` (append-only). Jamais d'`UPDATE` direct de `QuantityOnHand` hors de ce mécanisme. |
| BR-41 | Types : `Initial`, `Receipt` (entrée), `Sale` (−), `SaleCancellation` (+), `Adjustment` (± avec motif obligatoire), `Return` (V2). |
| BR-42 | Stock négatif interdit par défaut. Paramétrable (`AllowNegativeStock`) ; si autorisé, signalé en rouge dans l'inventaire. |
| BR-43 | Alerte stock bas : `QuantityOnHand ≤ ReorderLevel` (défaut paramétrable). Liste dédiée pour le Propriétaire + badge. |
| BR-44 | Invariant vérifié par test : `QuantityOnHand = Σ QuantityDelta` pour chaque variante. |
| BR-45 | Un produit/variante avec historique ne peut être que **désactivé** ; une variante désactivée n'apparaît plus à la caisse mais reste dans l'historique. |
| BR-46 | Valorisation du stock = `Σ QuantityOnHand × CostPriceAr` (variantes sans prix d'achat : exclues et signalées). |

## 5. Caisse, journal du jour et **argent à remettre au propriétaire**

### 5.1 Cycle de vie d'une session de caisse

```mermaid
stateDiagram-v2
  [*] --> Open: Ouverture (fond de caisse)
  Open --> Open: Ventes / mouvements de caisse
  Open --> Closed: Clôture (comptage espèces)
  Closed --> Remitted: Remise confirmée par le Propriétaire
  Remitted --> [*]
```

| ID | Règle |
|---|---|
| BR-50 | **Une seule session ouverte** à la fois. Ouvrir exige un **fond de caisse** (≥ 0 Ar). |
| BR-51 | La session appartient à l'utilisateur qui l'ouvre ; toutes les ventes y sont rattachées (`CashSessionId`), avec leur `SoldByUserId`. |
| BR-52 | **Journal du jour** (vendeur) : ventes de la **session ouverte du jour** (`BusinessDate = aujourd'hui`) ; aucune autre date accessible. Propriétaire : toutes dates/sessions/vendeurs. |
| BR-53 | Une session non clôturée la veille est **signalée au démarrage** : clôture obligatoire avant d'ouvrir celle du jour. |

### 5.2 Formules (à implémenter dans `CashDueCalculator`, Domain — **un seul endroit**)

Pour chaque vente :

```text
EspècesConservées(vente) = Σ Payment.AmountAr  (paiements dont PaymentMethod.IsCash = vrai)
AutresEncaissements(vente) = Σ Payment.AmountAr (IsCash = faux, par mode)
Le rendu de monnaie est déjà exclu car on utilise AmountAr (affecté), pas TenderedAr.
```

Pour la session :

```text
EspècesAttendues = FondDeCaisse
                 + Σ EspècesConservées(ventes Completed de la session)
                 + Σ EspècesEncaissées(ventes Cancelled de la session, avant remboursement)
                 − Σ Remboursements espèces (annulations)
                 − Σ CashMovement sorties (dépenses, retraits)
                 + Σ CashMovement entrées (Deposit)

Les espèces d'une vente annulée dans la même session sont comptées puis neutralisées
par le mouvement de remboursement : le net est nul. Une annulation d'une vente d'une
session antérieure ne compte que le remboursement (négatif) dans la session courante.


Écart            = EspècesComptées − EspècesAttendues        (négatif = manque)

ÀRemettre        = EspècesComptées − FondLaissé              (FondLaissé = fond conservé pour demain, défaut = fond d'ouverture)
```

> [!example] Exemple chiffré (test de référence `CashDueCalculatorTests`)
> Fond 20 000 Ar. Ventes : #1 espèces 50 000 ; #2 espèces 30 000 (remis 40 000, rendu 10 000) ; #3 MVola 25 000 ; #4 mixte 15 000 espèces + 10 000 Orange Money. Sortie de caisse (transport) 3 000.
> EspècesConservées = 50 000 + 30 000 + 15 000 = **95 000**. Autres encaissements = 25 000 (MVola) + 10 000 (Orange) = **35 000** (non remis en espèces).
> EspècesAttendues = 20 000 + 95 000 − 3 000 = **112 000**. Si comptées = 111 000 → Écart = **−1 000**. FondLaissé = 20 000 → **À remettre = 91 000 Ar**.

### 5.3 « Montant à remettre pour chaque vente »

Le journal affiche, **ligne par ligne**, le montant espèces conservé de chaque vente (colonne « À remettre ») et le **cumul courant**, ainsi que les paiements non-espèces dans une colonne séparée « Mobile money / autre ». En pied de journal : total espèces, total par mode, total ventes, nombre de tickets, annulations.

### 5.4 Clôture et remise

| ID | Règle |
|---|---|
| BR-54 | Clôturer = saisir le **comptage des espèces** (aide : décompte par coupures/billets Ar), saisir le **fond laissé**, voir l'écart, confirmer. |
| BR-55 | Écart ≠ 0 : **motif obligatoire** ; l'écart est tracé dans l'audit et visible du Propriétaire. |
| BR-56 | La clôture fige la session (**immuable**), crée une `CashRemittance(AmountAr = ÀRemettre)`, imprime le **bordereau de versement** (liste récapitulative, signature vendeur/propriétaire) et déclenche une **sauvegarde**. |
| BR-57 | Le Propriétaire **confirme la réception** (`ConfirmedByUserId`, `ConfirmedAtUtc`) ; les deux valeurs sont enregistrées ensemble avec un audit. Tant que non confirmé : badge « Versements en attente » sur son tableau de bord. |
| BR-58 | Mouvements de caisse (sortie/retrait/dépôt) : motif obligatoire, montant > 0, espèces seulement ; impossibles sur session fermée. |

## 6. Comptes et sécurité métier

| ID | Règle |
|---|---|
| BR-60 | Au moins **un Propriétaire actif** doit toujours exister : impossible de désactiver/rétrograder le dernier. |
| BR-61 | Mot de passe ≥ 8 caractères ; changement forcé à la première connexion après réinitialisation. |
| BR-62 | 5 échecs consécutifs → verrouillage temporaire croissant (1, 5, 15 min) ; événement dans l'audit. |
| BR-63 | Verrouillage d'écran manuel (raccourci) sans fermer la session de caisse. |
| BR-64 | Toute action sensible écrit dans `AuditLogs` (voir [[AGENTS]] §7). |

## 7. Rapports et définitions des indicateurs

Tous filtrent sur `Sale.Status = Completed` et `Sale.BusinessDate`.

| Indicateur | Définition |
|---|---|
| **CA (chiffre d'affaires)** | `Σ Sale.TotalAr` sur la période |
| **Période « jour »** | `BusinessDate = date` |
| **Période « semaine »** | **lundi → dimanche** (ISO) contenant la date |
| **Période « mois »** | du 1ᵉʳ au dernier jour du mois civil |
| **Période « année »** | 1ᵉʳ janvier → 31 décembre |
| Nombre de ventes | `COUNT(Sale)` |
| Panier moyen | `CA / Nombre de ventes` (arrondi half-up) |
| **Produit le plus vendu** | Classement des **produits** (modèles) par **quantité vendue** puis par **CA** ; bascule d'un critère à l'autre ; filtres : période, catégorie, genre ; option « par variante » (couleur/taille) |
| Ventes par catégorie / vendeur / mode de paiement | Regroupements simples sur les mêmes bases |
| **Marge brute** | `Σ (UnitPriceAr − UnitCostSnapshotAr) × Quantity − remises` ; lignes sans coût exclues et comptées à part |
| Stock mort | Variantes en stock sans vente depuis N jours (défaut 60) |
| Comparaison | Période vs période précédente de même durée (en % et en Ar) |

Règles d'affichage : montants « 1 250 000 Ar », variations ▲▼ avec couleur **et** symbole, données vides → message explicite (jamais un graphique vide). Export CSV : séparateur `;`, encodage UTF-8 avec BOM (ouverture directe dans Excel).

Pour les indicateurs M5-02, le panier moyen est arrondi à l'Ariary le plus proche, les demi-Ariary vers le haut. La comparaison en Ariary est `CA période − CA période précédente`; le pourcentage est `(écart / CA période précédente) × 100`, arrondi à deux décimales. Si le CA précédent vaut zéro, l'écart en Ariary reste affiché et le pourcentage est indiqué comme non comparable. La période précédente est la plage immédiatement antérieure ayant le même nombre de jours inclusifs; seules les ventes `Completed` sont agrégées.

## 8. Cas limites à tester obligatoirement

1. Deux ventes quasi simultanées sur la dernière pièce en stock (la 2ᵉ doit échouer proprement).
2. Coupure simulée **pendant** la validation (exception injectée avant COMMIT) : aucune ligne partielle, numéro non consommé de façon définitive (pas de trou visible).
3. Remise 33,33 % sur 3 lignes : somme des arrondis = total affiché.
4. Paiement mixte exact, trop élevé (monnaie), trop faible (refus).
5. Annulation après clôture de la session d'origine (BR-35).
6. Changement de date à minuit pendant une session ouverte (le `BusinessDate` de la vente suit l'heure réelle, la session garde le sien).
7. Désactivation d'un produit présent dans un panier en attente.
8. Réinstallation / migration avec base existante : aucune donnée perdue.
