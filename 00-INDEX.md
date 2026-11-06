---
title: U-tech — Hub du projet
tags: [u-tech, hub, wpf, dotnet10, pos, hors-ligne]
status: draft-v1
date: 2026-11-02
---

# U-tech — Gestion de stock & caisse (prêt-à-porter Homme / Femme)

> [!abstract] En une phrase
> Application **desktop Windows 11, 100 % hors ligne**, en **WPF + .NET 10 + SQLite (EF Core 10)**, pour gérer le stock, la caisse et le suivi des ventes d'une boutique de vêtements à Madagascar, avec deux rôles : **Propriétaire** et **Vendeur**.

## Fiche projet

| Élément | Valeur |
|---|---|
| Nom | **U-tech** |
| Cible | 1 boutique, 1 poste de caisse (extensible plus tard) |
| Rôles | Propriétaire, Vendeur |
| Réseau | **Aucun** : zéro appel Internet à l'exécution |
| Monnaie | Ariary (MGA), stockée en **entier** (voir [[03-Modele-de-donnees]]) |
| Langue UI | Français (resx) — malgache possible plus tard |
| TVA | Non (paramètre prévu mais désactivé) |
| Imprimante | Ticket thermique **80 mm** ESC/POS (pas encore achetée → voir [[06-Impression-Tickets-Factures]]) |
| Scanner code-barres | Pas en v1, mais l'architecture le prévoit |
| Stack | WPF · .NET 10 LTS · C# · SQLite · EF Core 10 |

## Carte des notes

| # | Note | Contenu |
|---|---|---|
| 01 | [[01-Vision-et-Perimetre]] | Rôles, permissions, fonctionnalités MVP / V2 |
| 02 | [[02-Architecture]] | Couches, structure de solution, contrats, exigences hors-ligne |
| 03 | [[03-Modele-de-donnees]] | Schéma, référentiel de tailles par catégorie, **SKU & code-barres** |
| 04 | [[04-Regles-Metier]] | Vente, caisse, **argent à remettre**, annulation, rapports |
| 05 | [[05-Ecrans-et-UX]] | Écrans par rôle, maquette de la caisse |
| 06 | [[06-Impression-Tickets-Factures]] | Ticket 80 mm, facture A4, ESC/POS |
| — | [[AGENTS]] | **Règles obligatoires pour l'agent IA** (à copier à la racine du dépôt) |
| 08 | [[08-Strategie-de-Tests]] | Tests unitaires + intégration, seuils, outils |
| 09 | [[09-Guides-Installation]] | Installation réelle des outils (commandes winget) |
| 10 | [[10-Roadmap-et-Backlog]] | Jalons M0 → M6, critères d'acceptation |
| 11 | [[11-Decisions-Risques-Questions]] | ADR, risques, questions ouvertes |
| 12 | [[12-CODE-REGISTRY]] | Registre anti-doublons (modèle) |
| 13 | [[13-Socle-technique-config]] | `global.json`, `Directory.Build.props`, analyseurs, `verify.ps1` |

## Décisions structurantes (écarts avec la demande initiale)

> [!warning] .NET 8 et .NET 9 sont en fin de support le 10 novembre 2026
> Le stack demandé disait « .NET 8 ou 9 » et « EF Core 9 ». Les deux versions sortent du support dans 8 jours. **Décision : .NET 10 (LTS, support jusqu'en novembre 2028) + EF Core 10.** Voir ADR-001.

| Décision | Pourquoi | ADR |
|---|---|---|
| **WPF** plutôt que WinUI 3 | Mature, impression/PDF faciles, très bien connu des agents IA, thème Fluent Windows 11 intégré depuis .NET 9/10, pas de dépendance au Windows App SDK | ADR-002 |
| Argent en **`long` (Ariary entiers)** | SQLite + EF Core ne sait ni `SUM` ni `ORDER BY` sur `decimal` ; l'Ariary n'a pas de centimes d'usage | ADR-003 |
| Dates **UTC** + `BusinessDate` locale | Évite tout bug de fuseau dans « CA du jour » | ADR-004 |
| Tests : **xUnit v3 + Shouldly + NSubstitute** | FluentAssertions ≥ v8 est payant | ADR-006 |
| PDF : **QuestPDF Community** (ou PDFsharp si doute de licence) | Gratuit sous 1 M USD de CA annuel | ADR-007 |
| ESC/POS : émetteur **maison minimal** + spooler Windows (RAW) | ESCPOS_NET n'est plus maintenu ; un fork récent existe mais sans historique | ADR-008 |
| Packaging : **publish self-contained + Inno Setup** | Le PC de la boutique n'a pas Internet : le runtime doit être embarqué | ADR-009 |

## Passer le relais à l'agent IA

1. Créer le dépôt Git, copier ce dossier dans `docs/` du dépôt (le vault Obsidian peut pointer dessus).
2. Copier [[AGENTS]] **à la racine** du dépôt sous le nom `AGENTS.md` (certains outils lisent aussi `CLAUDE.md` : y mettre une seule ligne « Lire `AGENTS.md` »).
3. Suivre [[09-Guides-Installation]] pour installer les outils.
4. Donner à l'agent la consigne : *« Lis `AGENTS.md` puis `docs/10-Roadmap-et-Backlog.md`, exécute le jalon M0 uniquement, en TDD. »*
5. Un jalon = une branche = un passage de `scripts/verify.ps1` au vert ([[13-Socle-technique-config]]).

## Sources vérifiées (02/11/2026)

- Fin de support .NET 8/9 (10/11/2026), .NET 10 LTS : <https://devblogs.microsoft.com/dotnet/dotnet-8-9-end-of-support/>
- Thème Fluent natif WPF (`ThemeMode`) : <https://learn.microsoft.com/dotnet/desktop/wpf/whats-new/net90>
- Limite `decimal` avec EF Core SQLite : <https://github.com/dotnet/efcore/issues/28461>
- xUnit v3 (`dotnet new xunit3`, Microsoft Testing Platform) : <https://xunit.net/docs/getting-started/v3/getting-started>
- Licence FluentAssertions v8 : <https://www.infoq.com/news/2025/01/fluent-assertions-v8-license>
- Licence QuestPDF Community v3.0 : <https://questpdf.com/license/community.html>
- ESC/POS .NET (ESCPOS_NET arrêté en 2024, fork EscPosKit) : <https://www.nuget.org/packages/EscPosKit>
- Codes-barres internes GS1 (RCN, préfixes 02 / 20–29) : <https://www.gs1.org/docs/barcodes/GSCN-23-006-RCN.pdf>
- Structure de SKU vêtements (style · couleur · taille) : <https://www.hyperbots.com/glossary/apparel-sku-structure>
- Imprimante 80 mm : 576 points / 72 mm, 48 colonnes en police A (manuel Epson TM-T20) : <https://www.manualslib.com/manual/820929/Epson-Tm-T20.html?page=23>
- Facturation électronique Madagascar (décret du 2 juillet 2025) : <https://edicomgroup.com/fr/blog/madagascar-avance-mise-facture-electronique-obligatoire>
