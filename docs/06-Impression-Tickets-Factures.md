---
title: 06 — Impression : tickets, factures, bordereaux
tags: [u-tech, impression, escpos, thermique, pdf]
status: draft-v1
---

# 06 — Impression : tickets, factures, bordereaux

Retour : [[00-INDEX]] · Architecture : [[02-Architecture]] · Règles : [[04-Regles-Metier]]

> [!info] Situation
> L'imprimante thermique **n'est pas encore achetée**. Tout le développement se fait **sans matériel** grâce à un modèle de document indépendant du périphérique + une imprimante « mémoire » + des *golden files*. Le jour de l'achat, il reste à tester le transport et la page de codes ([[09-Guides-Installation]] §9).

## 1. Principe : un document, plusieurs rendus

```mermaid
flowchart LR
  S[Sale / CashSession] --> B[ReceiptDocumentBuilder - Application]
  B --> D[ReceiptDocument : lignes typées]
  D --> R1[EscPosRenderer → octets]
  D --> R2[TextPreviewRenderer → texte monospace]
  D --> R3[QuestPDF/PDFsharp → PDF A4 facture]
  R1 --> T1[RawSpoolerTransport → imprimante Windows]
  R1 --> T2[MemoryReceiptPrinter → tests]
  R2 --> UI[Aperçu à l'écran]
```

- `ReceiptDocument` (Application) = liste de blocs : `Text(align, style)`, `Columns(left,right)`, `Separator`, `Barcode(EAN13)`, `Qr?`, `Image(logo)`, `Feed(n)`, `Cut`. **Aucun octet ESC/POS dans la logique métier.**
- Un **même** `ReceiptDocument` alimente l'aperçu, le test golden et l'impression : ce qu'on teste est ce qui sort du papier.
- Largeur en colonnes **configurable** (`ReceiptColumns`, défaut **42**).

## 2. Le papier 80 mm : chiffres à connaître

| Donnée | Valeur |
|---|---|
| Largeur papier | 80 mm (79,5 ± 0,5) |
| Zone imprimable | **72 mm = 576 points** (203 dpi) |
| Police A (12×24) | **48 colonnes** (ou 42 en mode « 42 colonnes » selon modèle) |
| Police B (9×17) | 64 colonnes |
| Choix de conception | **42 colonnes par défaut** : tient sur les deux variantes courantes ; réglable dans Paramètres |

> [!warning] Texte en double largeur
> Le double largeur divise le nombre de colonnes par deux : ne l'utiliser que pour le **TOTAL** et le **nom de la boutique**, jamais dans une ligne d'articles.

## 3. Modèle de ticket de caisse (42 colonnes)

```text
             BOUTIQUE EXEMPLE
      Lot 12 Analakely, Antananarivo
           Tel : 034 00 000 00
  NIF : 0000000000 | STAT : 00000000000
------------------------------------------
Ticket : T-2026-000123
02/11/2026 14:35            Vendeur : Rivo
------------------------------------------
T-shirt coton - Noir - M
  2 x 25 000                        50 000
Jean slim - Bleu - 42
  1 x 65 000                        65 000
------------------------------------------
Sous-total                      115 000 Ar
Remise 5 %                       -5 750 Ar
TOTAL                           109 250 Ar
------------------------------------------
Especes                         110 000 Ar
Rendu                               750 Ar
------------------------------------------
         Merci de votre visite !
     Echange sous 7 jours avec ticket
```

Règles de mise en page :
- Articles sur **deux lignes** (désignation pleine largeur, puis `qté x prix` à gauche et total à droite) → jamais de troncature illisible.
- Désignation longue : coupée proprement sur un espace, maximum 2 lignes.
- Montants alignés à droite, séparateur de milliers = espace (jamais de point/virgule ambigus), suffixe « Ar » sur les totaux.
- Mobile money : ligne « MVola   25 000 Ar » + « Réf : XXXX » ; ticket annulé réimprimé : bandeau **« *** ANNULE *** »**.
- Pied de page et politique d'échange = paramètres boutique (`TicketFooter`).
- Code-barres/QR du numéro de ticket (V2, utile pour retrouver une vente par scan).

## 4. Page de codes et accents

Les imprimantes ESC/POS n'impriment pas l'UTF-8 par défaut : elles utilisent une **page de codes** (souvent PC850, **PC858** — inclut le symbole €, PC437, WPC1252, selon modèle). Le français a besoin de `é è ê à ù ç ô î œ`.

À faire dans `EscPosRenderer` :
1. Commande de sélection de page de codes (`ESC t n`) **paramétrable** (`CodePage` dans les paramètres imprimante).
2. Encodage du texte via `Encoding.RegisterProvider(CodePagesEncodingProvider.Instance)` puis `Encoding.GetEncoding(858)` (ou 850 / 1252 selon réglage).
3. **Repli** : si un caractère n'existe pas dans la page → remplacement (`é→e` si nécessaire) plutôt qu'un caractère aléatoire. Option « Sans accents » (le modèle ci-dessus est en sans-accents par sécurité).
4. **Page d'auto-test** à l'écran Paramètres : imprime `é è à ç ù ô œ € Ar` + un code-barres EAN-13 + coupe, pour valider imprimante et page de codes en 10 secondes.

## 5. Sécurité : assainissement ESC/POS

Un nom de produit ou de client contenant des octets de contrôle (`0x1B` ESC, `0x1D` GS, `0x00`…) pourrait déclencher des commandes (coupe, ouverture tiroir, bourrage de papier).
→ `ReceiptTextSanitizer` (**un seul endroit**) : supprime tout caractère < `0x20` sauf `\n`, normalise les espaces, tronque, remplace hors page de codes. **Tests obligatoires** avec chaînes hostiles.

## 6. Transport : envoyer les octets à l'imprimante

| Option | Description | Verdict |
|---|---|---|
| **A. RAW via le spooler Windows** (recommandé) | L'imprimante est installée avec son pilote Windows ; on envoie les octets ESC/POS bruts à la file (`OpenPrinter` / `StartDocPrinter` avec type de données `RAW` / `WritePrinter` — P/Invoke `winspool.drv`) | Fonctionne avec presque tous les modèles USB, sans port COM, partage avec d'autres applications possible |
| B. Port COM virtuel + bibliothèque ESC/POS | Nécessite un pilote de port série virtuel du fabricant | Plus fragile sous Windows (ports COM ≤ 8 selon la bibliothèque) |
| C. Réseau (IP:9100) | Imprimante Ethernet/Wi-Fi | Possible plus tard (`NetworkTransport`), non requis |
| D. Impression graphique via pilote (WPF `PrintDialog`) | Rend le ticket en image | Plus lent, rend mal les petites polices ; **secours** uniquement |

**Décision (ADR-008)** : émetteur ESC/POS **maison minimal** (initialisation, alignement, gras, taille, texte, séparateur, code-barres EAN-13, image du logo, coupe, tiroir) + transport A.
La bibliothèque `ESCPOS_NET` n'a plus reçu de mise à jour depuis 2024 ; un fork (`EscPosKit`, .NET 10) existe mais est très récent. Le périmètre nécessaire est petit (~150 lignes) et **entièrement testable par golden files** : on évite une dépendance incertaine. Réévaluer si le besoin grandit.

## 7. Facture A4 (PDF)

- Générée à la demande (`Invoice` liée à la vente) ; rendu **QuestPDF Community** (licence gratuite sous 1 M USD de CA annuel — à revérifier si le contexte change) ou **PDFsharp** (MIT) en solution de repli (ADR-007).
- Contenu : en-tête boutique (logo, nom, adresse, tél, **NIF/STAT**), numéro `F-2026-00045`, date, client, tableau des lignes, remises, **total en chiffres et en lettres** (`AmountToWordsFr`, **un seul** convertisseur testé : « cent neuf mille deux cent cinquante Ariary »), modes de paiement, mention éventuelle « ANNULÉE ».
- Sortie : ouverture dans le visionneur par défaut + « Imprimer » sur une imprimante A4 + « Enregistrer sous… ». Fichier local, aucune étape en ligne.
- Test : on extrait le **texte** du PDF et on compare à un golden file (pas de comparaison binaire fragile).

## 8. Autres documents imprimables

| Document | Support | Contenu |
|---|---|---|
| **Bordereau de remise d'argent** | Ticket 80 mm | Date, session, vendeur, fond, espèces attendues/comptées, écart, **à remettre**, liste des tickets, lignes de signature |
| Récapitulatif de fin de journée | Ticket 80 mm | CA du jour, par mode de paiement, nb tickets, annulations |
| Étiquette code-barres | Rouleau étiquettes (V2) | EAN-13 interne + nom + prix + taille/couleur |

## 9. Tiroir-caisse (option)

Beaucoup d'imprimantes 80 mm pilotent un tiroir via une prise RJ11 : commande ESC/POS `ESC p`. Prévue dans `IReceiptPrinter.OpenCashDrawerAsync`, **désactivée par défaut** (réglage « Ouvrir le tiroir après paiement espèces »).

## 10. Stratégie de test (sans imprimante)

| Test | Méthode |
|---|---|
| Mise en page | `TextPreviewRenderer` comparé à `Golden/ticket-standard.txt` (42 et 48 colonnes) |
| Octets ESC/POS | `EscPosRenderer` → tableau d'octets comparé à `Golden/*.bin` (+ version lisible `.hex.txt`) |
| Accents / page de codes | Chaînes françaises, caractères hors page, chaînes hostiles |
| Transport | `MemoryReceiptPrinter` collecte les octets ; le transport RAW est derrière une interface (non testé sans matériel, **testé à l'achat** : checklist [[09-Guides-Installation]] §9) |
| Échec d'impression | Imprimante factice qui retourne une erreur → la vente reste enregistrée, message + « Réimprimer » |

### M4-01 — modèle et aperçu texte

Le ticket standard est représenté par `ReceiptDocument` et ses blocs typés dans Application. `ReceiptDocumentBuilder` compose l'en-tête boutique, le numéro et l'heure métier, les lignes, la remise, le total, les paiements/références et le pied de page fourni par l'appelant. `TextPreviewRenderer` produit un aperçu monospace sans dépendance à WPF ni à une imprimante. La largeur par défaut est 42 colonnes; les aperçus de référence couvrent 42 et 48 colonnes.

Les montants utilisent `MoneyFormatter`, y compris dans le bordereau de remise existant; les séparateurs de milliers sont des espaces insécables. Les libellés du ticket sont fournis au builder via `ReceiptLabels`, afin que l'appelant Desktop les prenne dans `Strings.resx` lors du raccordement de l'impression. L'assainissement des caractères de contrôle et l'encodage ESC/POS ne sont pas inclus ici : ils relèvent de M4-02. Aucun écran de ticket ni matériel n'est validé par ces golden tests; l'aperçu utilisateur sera vérifié lors de son intégration.

### M4-02 — encodage ESC/POS et assainissement

`EscPosRenderer` initialise le flux, sélectionne l'alignement et le gras des blocs, puis encode le texte en lignes et colonnes. `ReceiptCodePage` reçoit séparément l'index de commande `ESC t n` choisi pour le modèle d'imprimante et le code page .NET (encodage mono-octet); aucun index universel n'est présumé. L'encodage substitue `?` aux caractères non représentables. `ReceiptTextSanitizer` supprime les caractères de contrôle sauf le saut de ligne, réduit les espaces, et limite chaque champ à 4 096 caractères avant le rendu; les lignes sont ensuite ajustées à la largeur du document.

Le test golden `receipt-standard.hex.txt` couvre l'initialisation, la sélection de page, le centrage, l'emphase, les accents PC858 et les colonnes/séparateurs. Les tests de texte hostile vérifient les contrôles ESC/C1 et la limitation de longueur. La page PC858 et son index dans ce golden sont un vecteur de test, pas une configuration universelle. Le spooler Windows, l'écran Paramètres et l'essai sur une imprimante réelle ne font pas partie de M4-02.

### M4-03 — configuration et transport RAW

`ShopSettings` conserve le nom de file, la largeur, l'index ESC/POS choisi pour le modèle et la page de codes .NET. La migration `ConfigureReceiptPrinter` est additive; `EfPrinterSettingsStore` est exercé sur SQLite réel, y compris depuis le schéma précédent. Le panneau Paramètres est chargé uniquement après une connexion Propriétaire; `PrinterSettingsHandler` et `TestReceiptPrinterHandler` vérifient aussi `ManageShopSettings` côté Application. Les encodages sélectionnables sont PC437, PC850, PC858 et WPC1252; les valeurs indexées de commande restent à confirmer selon le manuel du périphérique.

`WindowsPrinterCatalog` énumère les files Windows, `EscPosReceiptPrinter` transforme le document en octets, puis `RawSpoolerTransport` les remet au spooler avec `RAW`. Les appels Winspool sont synchrones : le transport les exécute hors du thread UI et propage les erreurs au printer, qui les transforme en résultat d'impression explicite. Le test mémoire vérifie le passage des octets sans prétendre valider un pilote ou un périphérique physique.

La page de test utilise les accents `é è à ç ù ô œ €`, un EAN-13 de démonstration et la coupe. Pour une validation matérielle, régler l'index ESC/POS d'après le fabricant, imprimer la page, vérifier l'encodage et la coupe, puis tester une file indisponible. Cette recette n'a pas été exécutée car l'imprimante n'est pas encore achetée.

### M4-04 — impression après vente et réimpression

Après le retour réussi de l'enregistrement atomique de la vente, `SalesOperationsViewModel` demande l'impression du ticket à `PrintSaleReceiptHandler`; une vente refusée n'atteint pas ce parcours. L'impression ne participe jamais à la transaction de vente : une erreur du spooler laisse la vente validée et son ticket courant réimprimable, avec un message explicite. Le bouton « Réimprimer le ticket courant » et le raccourci `Ctrl+P` utilisent le même cas d'usage.

`EfReceiptStore` lit uniquement une vente terminée et reconstruit le ticket depuis les instantanés des lignes, les paiements persistés et les données de boutique, puis charge les paramètres d'imprimante. Le Vendeur ne peut lire que ses propres ventes; le Propriétaire peut lire une vente terminée. L'autorisation `ReprintCurrentTicket` est également vérifiée dans Application. Le temps UTC stocké est converti au fuseau métier `Indian/Antananarivo`.

Les tests Application vérifient les permissions, le document et l'échec du printer; les tests ViewModel vérifient que l'impression est appelée après l'enregistrement et que le ticket reste disponible; le test SQLite vérifie les instantanés lus, l'heure métier et la restriction du Vendeur. La recette manuelle à réaliser après achat de l'imprimante : valider une vente, vérifier le ticket et les montants, débrancher l'imprimante puis confirmer que la vente reste dans le journal avec une erreur visible, reconnecter l'imprimante et utiliser le bouton puis `Ctrl+P` pour réimprimer le ticket courant. Aucun essai physique n'a été exécuté.

## 11. Choisir l'imprimante à acheter (critères)

- Thermique **80 mm**, **ESC/POS**, **USB**, **coupeur automatique**, pilote **Windows 11** disponible.
- Port RJ11 si vous voulez un tiroir-caisse plus tard.
- Marques courantes compatibles ESC/POS : Epson TM-T20, Citizen, Star, Xprinter, etc. — vérifier que le **pilote Windows 11** et la **page de codes PC850/858** sont documentés.
- Prévoir **papier thermique 80 mm** de rechange, et un **onduleur** commun PC + imprimante (coupures de courant).
- À l'achat : relancer la page d'auto-test et la checklist matériel.
