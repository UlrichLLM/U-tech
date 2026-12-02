---
title: 11 — Décisions, risques et questions ouvertes
tags: [u-tech, adr, risques, questions]
status: draft-v1
---

# 11 — Décisions (ADR), risques et questions ouvertes

Retour : [[00-INDEX]] · Règle : tout nouveau package, écart d'architecture ou hypothèse métier est consigné **ici** ([[AGENTS]] §9–10).

## 1. Registre des décisions d'architecture (ADR)

| ID | Décision | Statut | Raisons | Conséquences / alternatives rejetées |
|---|---|---|---|---|
| ADR-001 | **.NET 10 (LTS) + EF Core 10** au lieu de .NET 8/9 + EF Core 9 | Acceptée | .NET 8 et 9 : fin de support le 10/11/2026 ; .NET 10 supporté jusqu'en nov. 2028 | Projet neuf : aucun coût de migration. .NET 11 (STS) écarté |
| ADR-002 | **WPF** avec thème Fluent natif | Acceptée | Maturité, impression/PDF, base de connaissances, pas de dépendance au Windows App SDK | WinUI 3 écarté (packaging, peu de gain ici) ; pas de bibliothèque UI tierce au départ |
| ADR-003 | Montants en **`long` (Ariary)** via `Money` | Acceptée | EF Core SQLite ne traduit pas `SUM`/`ORDER BY` sur `decimal` ; pas de centimes d'usage | Si une devise à décimales était nécessaire : stocker en « sous-unité » entière |
| ADR-004 | Dates en **UTC** + `BusinessDate` (`DateOnly`) fuseau `Indian/Antananarivo` | Acceptée | Rapports « jour » fiables, pas de bug de fuseau | `TimeProvider` + `IBusinessClock` partout |
| ADR-005 | Cas d'usage = **classes `Handler` simples**, pas de médiateur | Acceptée | Moins de magie, plus de lisibilité ; évite des dépendances dont la licence a changé | Pas de MediatR/AutoMapper ; mappage explicite |
| ADR-006 | Tests : **xUnit v3 + Shouldly + NSubstitute** | Acceptée | FluentAssertions ≥ 8 payant ; xUnit v3 supporte .NET 8+ et Microsoft Testing Platform | Si Shouldly pose problème : assertions xUnit natives |
| ADR-007 | PDF : **QuestPDF Community**; extraction de texte PDF par **PdfPig** uniquement dans les tests | Acceptée sous condition | Vérification en ligne du 06/11/2026 : QuestPDF 2026.9.1, licence Community gratuite pour les individus/organisations éligibles sous 1 M USD de revenu brut annuel (entités publiques et sociétés cotées exclues), droit de redistribution en composant compilé; période de transition de 90 jours si l'éligibilité cesse. NuGet indique .NET 6+ (compatible net10.0); la bibliothèque fonctionne hors ligne. PdfPig 0.1.16, Apache-2.0, publié le 22/08/2026; dépendance limitée au projet de tests pour extraire le texte. | L'application configure `QuestPDF.Settings.License = LicenseType.Community`; aucune connexion ni police distante à l'exécution, police locale/embarquée seulement. Revérifier la licence si le revenu dépasse le seuil, si l'entité change de statut ou si U-tech est **revendu** à d'autres. Sources : <https://www.questpdf.com/license/community.html>, <https://www.nuget.org/packages/QuestPDF>, <https://www.nuget.org/packages/PdfPig/0.1.16>, <https://github.com/UglyToad/PdfPig/blob/master/LICENSE> |
| ADR-008 | ESC/POS : **émetteur maison minimal + spooler RAW** | Acceptée | ESCPOS_NET sans mise à jour depuis 2024 ; fork récent non éprouvé ; besoin limité | Réévaluer `EscPosKit` si les besoins grandissent |
| ADR-009 | Distribution : **publish self-contained + Inno Setup** | Acceptée | PC boutique sans Internet ; pas de trimming (WPF) | MSIX écarté (signature/complexité) |
| ADR-010 | Clés primaires `long` auto-incrément | Acceptée | Simplicité, rapidité, mono-poste | Si multi-postes/synchronisation un jour : migrer vers `Guid` v7 (coût réel à anticiper) |
| ADR-011 | Graphiques WPF avec LiveCharts2 | Acceptée (10/11/2026) | Comparatif du spike M5-05 : LiveCharts2 fournit des séries XAML data-bound et s'intègre sans logique de rendu dans les ViewModels; version WPF 2.0.5 publiée le 18/06/2026, licence MIT, dépendances WPF compatibles avec .NET 10 ciblant Windows 10.0.19041. ScottPlot.WPF 5.1.59 (22/06/2026) est aussi MIT et compatible .NET 10, mais le contrôle expose principalement une API de tracé impérative; écarté pour l'intégration MVVM/XAML. Vérifications : NuGet, releases GitHub, licences amont et guide d'installation LiveCharts WPF. | `LiveChartsCore.SkiaSharpView.WPF` version centralisée; paquet et dépendances embarqués, aucun accès réseau à l'exécution. Le TFM Desktop/tests WPF cible `net10.0-windows10.0.19041`, conformément à la recommandation SkiaSharp WPF et pour éviter les fallbacks `NU1701` vers .NET Framework. Les valeurs métier restent des Ariary entiers (`long`); la bibliothèque ne remplace pas les tableaux de données. |
| ADR-012 | Données dans `%ProgramData%\U-tech` | Acceptée | Partage entre comptes Windows du poste | Repli `%LOCALAPPDATA%` si droits impossibles ; chemin configurable |
| ADR-013 | SKU = `{CodeProduit}-{Couleur}-{Taille}` ; genre hors SKU | Acceptée | Format lisible 3–5 segments, pratiques du secteur | SKU immuable ; EAN-13 interne `20…` séparé |
| ADR-014 | Mots de passe : PBKDF2 intégré (≥ 600 000 itérations) | Acceptée | Aucune dépendance, hors ligne | Argon2id possible plus tard via ADR dédié |
| ADR-015 | Prix de gros par produit, seuil de 3 unités du même produit (toutes ses variantes (couleurs et tailles) incluses) | Acceptée | Clarification du Propriétaire : prix de détail et de gros fixés uniquement par le Propriétaire ; le seuil s'applique au produit agrégé conformément à BR-14 | Le prix de gros du produit s'applique aux unités de ce produit dès 3 pièces cumulées dans le panier, toutes ses variantes (couleurs et tailles) incluses ; le prix unitaire appliqué est figé dans chaque ligne de vente |

**Décision fonctionnelle M5-04 (Propriétaire)** : la remise globale d'une vente, non stockée sur ses lignes, est ventilée au prorata des montants nets de lignes pour les totaux par catégorie. Chaque part est d'abord arrondie à l'Ariary inférieur, puis le reliquat est distribué selon les plus grands restes fractionnaires, avec `SaleLine.Id` comme départage stable. Cette méthode fait totaliser les catégories au CA net réel; elle ne modifie pas les données persistées ni le calcul métier de la vente.

**Décision de sûreté M6 — réinitialisation usine** : la réinitialisation depuis Paramètres exige une nouvelle vérification du mot de passe propriétaire; une sauvegarde SQLite en ligne `.bak` est créée et contrôlée avant tout effacement. La base est recréée par toutes les migrations, ce qui restaure les données seedées; les images produits locales sont supprimées ensuite. L'hypothèse retenue est que « état usine » supprime également tous les comptes et relance l'assistant de première configuration. Une erreur de sauvegarde interrompt l'opération; une erreur de migration entraîne la restauration du snapshot. Le redémarrage est fait après libération du mutex d'instance.

*Modèle d'une nouvelle ADR :* `ADR-0xx · Titre · Contexte · Décision · Alternatives étudiées · Conséquences · Date · Auteur`.

## 2. Registre des risques

**Décision M6-01** : sauvegarde SQLite en ligne dans `data/backups`, déclenchée manuellement, après clôture et au démarrage lorsqu'aucune sauvegarde applicative ne date de moins de 24 h. Les copies USB vont sur les supports amovibles prêts détectés; la rétention porte sur les fichiers `utech-backup-*.db` (30 plus récents + une par mois) et ne supprime pas les snapshots `utech-before-migration-*`. Une copie locale réussie reste un succès si une copie USB échoue, mais l'interface et le démarrage affichent un avertissement.

| ID | Risque | Proba | Impact | Parade |
|---|---|:---:|:---:|---|
| R-01 | **Coupure de courant** pendant une vente / écriture | Élevée | Élevé | WAL + `synchronous=FULL`, transactions atomiques, test de rollback, **onduleur** recommandé, sauvegardes |
| R-02 | Corruption/perte du fichier de base | Moyenne | Critique | Sauvegardes automatiques (clôture, démarrage, avant migration) + copie USB ; `integrity_check` ; restauration guidée |
| R-03 | **Fin de support .NET 8/9** si le stack initial était gardé | Certaine | Moyen | ADR-001 : .NET 10 |
| R-04 | Écart de caisse non expliqué / fraude interne | Moyenne | Moyen | Audit, annulation réservée au Propriétaire, écart avec motif, ventes immuables, remises plafonnées |
| R-05 | **Conformité fiscale** : mentions de facture, NIF/STAT, **facturation électronique DGI** | Moyenne | Élevé | Faire valider les documents par le comptable ; numérotation continue dès la v1 ; `IFiscalReporter` prévu ; **veille réglementaire** (§4) |
| R-06 | Imprimante inconnue : page de codes / largeur / pilote | Moyenne | Moyen | Largeur et page de codes paramétrables, page de test, golden files, checklist d'achat |
| R-07 | Licences de dépendances qui changent (FluentAssertions, QuestPDF…) | Moyenne | Moyen | ADR + vérification de licence avant ajout ; liste d'interdits |
| R-08 | Dérive de l'agent IA : code dupliqué, tests faibles, code mort | Élevée | Moyen | [[AGENTS]] + registre + analyseurs en erreur + seuils + mutation testing + revue humaine |
| R-09 | Données personnelles (clients) | Faible | Moyen | Collecte minimale (nom sur facture), pas d'export non nécessaire, base protégée par les droits Windows |
| R-10 | Poste partagé : session Windows non verrouillée | Moyenne | Moyen | Verrouillage d'écran applicatif, déconnexion automatique après inactivité (paramètre) |
| R-11 | Perte/vol du PC → base lisible | Faible | Élevé | Recommander le chiffrement du disque (BitLocker si disponible) ; option de chiffrement SQLite (SQLCipher) en V2 si besoin |
| R-12 | WPF en « maintenance » (peu d'évolutions) | Faible | Faible | Architecture en couches : Domain/Application réutilisables si migration UI un jour |
| R-13 | Mauvaise adoption par le personnel | Moyenne | Moyen | Écran caisse simple, raccourcis, formation de 1 h, manuel court |
| R-14 | Propriétaire hors ligne qui oublie son mot de passe : accès à l'application bloqué | Faible | Élevé | À étudier avant mise en production : mécanisme de récupération local, sans réinitialisation distante |
| R-15 | Défauts visuels ou d'accessibilité dans les pages M5-UX extraites non détectés par les tests automatisés | Moyenne | Moyen | Tests WPF de rendu des pages extraites, puis recette Windows finale à 1366 × 768, modes clair/sombre et échelles 100 %/125 %; validation du Propriétaire requise avant la clôture de M5-UX |
| R-16 | Coût absent sur des lignes de vente : la marge brute ne couvre pas tout le CA | Moyenne | Moyen | Exclure explicitement les lignes sans coût figé, afficher leurs lignes/unités séparément et documenter que la marge est partielle |
| R-17 | Mauvaise manipulation de la réinitialisation usine ou perte du disque avant copie du backup local | Faible | Critique | Confirmation explicite et mot de passe propriétaire, snapshot SQLite vérifié avant suppression, arrêt fail-closed si sauvegarde indisponible, message indiquant le chemin à copier; la sauvegarde locale sur le même disque ne protège pas contre sa perte physique |

## 3. Questions ouvertes (hypothèse par défaut → l'agent continue avec elle)

| ID | Question pour le Propriétaire | Hypothèse par défaut retenue |
|---|---|---|
| Q-01 | Régime fiscal : TVA non applicable — **confirmer** et mentions à imprimer (NIF, STAT, RCS, régime) | Pas de TVA ; NIF et STAT imprimés si renseignés |
| Q-02 | Tailles réellement vendues et nomenclature par catégorie | Référentiels de [[03-Modele-de-donnees]] §6 |
| Q-03 | Le Vendeur peut-il accorder une remise ? Jusqu'à combien ? | 0 % (réservé au Propriétaire), paramétrable |
| Q-04 | Arrondir les totaux à 50/100 Ar ? | Non (pas d'arrondi) |
| Q-05 | Modes de paiement acceptés | Espèces, MVola, Orange Money, Airtel Money, Autre |
| Q-06 | Qui vend quand le Propriétaire est présent : mêmes sessions de caisse ? | Oui, une seule session ouverte ; chaque vente garde son `SoldByUserId` |
| Q-07 | Retours/échanges de taille : autorisés au Vendeur ? | **Hors v1** ; en V2, Propriétaire uniquement (cohérent avec l'annulation) |
| Q-08 | Politique d'échange à imprimer sur le ticket | « Échange sous 7 jours avec ticket » (modifiable) |
| Q-09 | Une seule caisse physique ? Plusieurs postes ? | Un poste, une caisse |
| Q-10 | Prix d'achat renseigné produit par produit ? | Optionnel ; marges calculées seulement si présent |
| Q-11 | Année fiscale = année civile ? | Oui |
| Q-12 | Logo et nom commercial de la boutique | Nom commercial saisi à la première configuration; logo PNG/JPEG sélectionnable ensuite dans Paramètres par le Propriétaire |
| Q-13 | Délai d'inactivité avant verrouillage automatique | 10 minutes, désactivable |
| Q-14 | Fond de caisse habituel / laissé le soir | Fond laissé = fond d'ouverture par défaut |
| Q-15 | Position du recadrage des images produit | Recadrage carré centré, sans réglage manuel dans la v1 |
| Q-16 | Quelles coupures physiques doivent être décomptées à la clôture ? | M3-05 propose 20 000, 10 000, 5 000, 2 000, 1 000, 500, 200 et 100 Ar; les pièces ne sont pas décomptées séparément. À confirmer avec le Propriétaire. |
| Q-17 | Le libellé « DUPLICATA » convient-il pour chaque réimpression de ticket ? | Hypothèse à valider par le Propriétaire : imprimer « DUPLICATA » sur toute réimpression. Un ticket annulé porte aussi « *** ANNULE *** »; les lignes enregistrées au tarif de gros portent « (gros) ». |
| Q-18 | Convention d'affichage du pourcentage de comparaison CA ? | M5-02 : période précédente contiguë de même durée inclusive; `(CA courant − CA précédent) / CA précédent × 100`, arrondi à deux décimales; si CA précédent = 0, afficher « Non comparable » et garder l'écart en Ariary. |
| Q-19 | Quel mécanisme de récupération proposer si le Propriétaire oublie son mot de passe hors ligne ? | Étudier un code de récupération généré une seule fois à la fin de la première configuration et à noter sur papier. Non implémenté; validation du Propriétaire requise avant conception. |
| Q-20 | Stock initial et prévisualisation des références à la création d'un produit | Décision du Propriétaire pendant M5-UX : conserver le stock initial à zéro; toute évolution passe par un `StockMovement`. Le code produit, les SKU et les codes-barres sont générés pendant la transaction existante et affichés après succès, sans prédiction côté UI. |
| Q-21 | Le prix de gros documenté comme strictement inférieur au prix de détail est-il à imposer par un changement du cas d'usage catalogue ? | **Résolue** : `Product.Create` rejette désormais tout prix de gros explicitement supérieur ou égal au prix de détail (`Catalog.Product.InvalidWholesalePrice`). Lorsque le prix de gros est omis, le produit conserve le comportement historique (prix de détail par défaut). Tests : `ProductTests.Create_WhenWholesalePriceIsNotStrictlyLowerThanRetail_ReturnsFailure`. |
| Q-22 | Quelles données doivent figurer dans l'export CSV des rapports ? | M5-06 exporte ensemble l'analyse chargée (catégories, vendeurs, paiements, marge brute et stock mort), avec ses bornes de période; les données proviennent des agrégats existants et les montants restent des Ariary entiers. |
| Q-23 | La réinitialisation « état usine » doit-elle supprimer aussi le compte Propriétaire ? | Hypothèse appliquée : oui, tous les comptes sont supprimés et l'assistant de première configuration redemande un nouveau Propriétaire. À confirmer avant utilisation sur des données de boutique à conserver. |

## 4. Veille réglementaire (à suivre pendant le projet)

- **Facturation électronique** : un décret du 2 juillet 2025 prévoit une plateforme centrale de la DGI (obligation progressive : grandes entreprises, puis moyennes, puis petits contribuables et micro-entreprises, jusqu'à deux ans après le lancement de la plateforme). Un protocole d'appui technique avec l'autorité fiscale rwandaise pour une « Electronic Billing Machine » a été signé en mars 2026. **État d'application exact à confirmer** auprès de la DGI/du comptable avant la mise en service.
- Mentions obligatoires de facture à Madagascar (NIF, STAT, numérotation continue, mentions du Code général des impôts) : **à faire valider** par le comptable.
- Action de conception déjà prise : numérotation **continue sans trou**, ventes **immuables**, annulations tracées, extension `IFiscalReporter` — de quoi s'adapter sans refonte.

> [!warning] Cette note n'est pas un avis juridique ni fiscal
> Les points réglementaires sont des signaux de veille tirés de sources publiques ; la conformité doit être confirmée par un professionnel (comptable, DGI).
