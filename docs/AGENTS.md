---
title: AGENTS — Règles obligatoires pour l'agent IA
tags: [u-tech, agents, regles, qualite]
status: v1
---

# AGENTS.md — U-tech

> [!important] À copier à la racine du dépôt sous le nom `AGENTS.md`
> Ces règles sont **non négociables**. En cas de conflit entre une demande ponctuelle et ce fichier, **ce fichier gagne** : signale le conflit au lieu de contourner la règle.

## 0. Contexte en 5 lignes

U-tech = application **WPF / .NET 10 / SQLite (EF Core 10)**, **100 % hors ligne**, stock + caisse pour une boutique de vêtements à Madagascar. Deux rôles : Propriétaire, Vendeur. Monnaie : Ariary (entier). Docs de référence dans `docs/` (voir `docs/00-INDEX.md`). Tu ne devines **jamais** une règle métier : tu la lis dans `docs/04-Regles-Metier.md` ou tu la poses dans `docs/11-Decisions-Risques-Questions.md` (§ Questions ouvertes).

---

## 1. Protocole obligatoire pour CHAQUE tâche

```text
1. LIRE      → AGENTS.md, la note docs concernée, docs/CODE-REGISTRY.md
2. CHERCHER  → l'existant (voir §2) AVANT d'écrire quoi que ce soit
3. PLANIFIER → 3-6 lignes : ce que tu crées / réutilises / modifies
4. TEST ROUGE→ écrire le test qui échoue (unitaire, + intégration si DB/impression)
5. CODE VERT → le minimum pour passer le test
6. REFACTOR  → sans changer le comportement, tests toujours verts
7. REGISTRE  → mettre à jour docs/CODE-REGISTRY.md (ajout / modification / suppression)
8. VÉRIFIER  → scripts/verify.ps1 doit afficher VERT (format + build + tests + seuils)
9. RAPPORTER → format du §13
```

Une tâche = **un seul sujet** = un commit (ou une courte série). Pas de « tant que j'y suis ».

---

## 2. Règle anti-redondance (le « code en double »)

**Principe : un concept = un seul endroit dans le code.** Recréer une fonction qui existe déjà crée des divergences et des bugs.

### 2.1 Recherche obligatoire avant toute création

Avant de créer une classe, méthode, extension, converter, constante, style XAML ou requête :

```powershell
rg -n -i "<mot-clé>|<synonyme 1>|<synonyme 2>" src tests          # ripgrep
Get-Content docs/CODE-REGISTRY.md | Select-String "<mot-clé>"       # registre
```

- Cherche **au moins 3 variantes** du nom (ex. `Total`, `Sum`, `Compute`, `Calculate`, `Amount`).
- Cherche aussi dans la **BCL .NET** et les packages déjà référencés (`TimeProvider`, `Rfc2898DeriveBytes`, `Path`, `string.Create`…) avant d'écrire un utilitaire.
- Si l'existant couvre 80 % du besoin → **étends-le** (paramètre, surcharge) ; ne le dupliques pas.
- Si tu crées malgré tout du nouveau, **écris dans le rapport** : « recherché : X, Y, Z → rien d'équivalent ».

### 2.2 Propriétaires uniques (« single source of truth »)

| Concept | Unique propriétaire | Interdit ailleurs |
|---|---|---|
| Argent (arrondi, remise %, formatage « 25 000 Ar ») | `Money` (Domain) + `MoneyFormatter` | Calculs `long`/`double` « à la main », `ToString("N0")` dispersé |
| SKU / code-barres / clé de contrôle EAN-13 | `Sku`, `InternalBarcode` (Domain) | Concaténations de chaînes dans les ViewModels |
| Heure / date du jour / `BusinessDate` | `TimeProvider` + `IBusinessClock` | `DateTime.Now/UtcNow` (bloqué par analyseur) |
| Numéros de ticket / facture | `INumberSequence` | `MAX(Id)+1`, compteurs locaux |
| Droits d'accès | `IAuthorizationService` / `Permissions` | `if (user.Role == ...)` dans le XAML ou les VM |
| Mise en page ticket | `ReceiptDocument` + renderers | Chaînes ESC/POS dans la logique métier |
| Texte affiché | `Resources/Strings.resx` | Chaînes en dur dans XAML/C# |

### 2.3 Interdits de structure

- Pas de classes « fourre-tout » : `Utils`, `Helpers`, `Common`, `Manager`, `Misc`. Nomme par **responsabilité** (`StockLevelCalculator`, pas `StockHelper`).
- Pas de copier-coller de bloc > 5 lignes. À la 3ᵉ occurrence d'un motif → extraire (règle des trois). Avant : tolérer 2 occurrences plutôt qu'une mauvaise abstraction.
- Pas de second modèle pour la même donnée (ex. `ProductDto2`, `ProductVm` identiques à `ProductDto`). Un mapping explicite à la frontière de couche, sinon réutiliser.
- Pas de nouvelle requête EF si une `Specification`/méthode de lecture existante la couvre.

### 2.4 Registre vivant

`docs/CODE-REGISTRY.md` liste **chaque type public** de `Domain`, `Application` et chaque service d'`Infrastructure` (nom, rôle en 1 ligne, projet, tests). **Toute PR qui ajoute / renomme / supprime un symbole public met à jour le registre.** Un symbole absent du registre est considéré comme inexistant : ne pas l'utiliser, le signaler.

---

## 3. Tests : obligatoires, automatisés, déterministes

> [!danger] Pas de test = pas de code. Un bug corrigé sans test de non-régression n'est pas corrigé.

### 3.1 Ce qui est exigé

| Type | Où | Quand | Outil |
|---|---|---|---|
| **Unitaire** | `tests/*.Domain.Tests`, `*.Application.Tests`, `*.Desktop.Tests` (ViewModels) | Toute règle métier, tout calcul, toute validation, tout ViewModel | xUnit v3, Shouldly, NSubstitute |
| **Intégration** | `tests/UTech.Infrastructure.Tests` | Toute requête EF, migration, transaction, sauvegarde, rendu ESC/POS | **SQLite réel** (fichier temporaire), jamais de mock du `DbContext` |
| **Architecture** | `tests/UTech.Architecture.Tests` | Dépendances entre couches, API bannies, conventions de nommage | NetArchTest |
| **Golden files** | `tests/**/Golden/` | Ticket texte + octets ESC/POS, PDF facture (texte extrait) | comparaison fichier |

Détails et seuils : [[08-Strategie-de-Tests]].

### 3.2 Règles

1. **TDD** : le test rouge est écrit et **exécuté** (échec constaté) avant le code.
2. **Un test = un comportement**, nom : `Methode_Scenario_ResultatAttendu`. Données via **builders** (`SaleBuilder`, `ProductBuilder`) — pas de copier-coller d'objets.
3. **Déterminisme** : temps via `FakeTimeProvider`, pas de `Thread.Sleep`, pas d'ordre d'exécution implicite, pas d'aléatoire non « seedé », pas de dépendance à l'imprimante réelle.
4. **Interdit** d'affaiblir un test (supprimer une assertion, élargir une tolérance, `[Skip]`) pour le faire passer. Si le test est faux, explique pourquoi dans le rapport et corrige-le **séparément**.
5. Les scénarios critiques ont **toujours** un test d'intégration : vente atomique (stock + paiement + numéro), clôture de caisse, annulation, migration sur base existante, sauvegarde/restauration.
6. **Couverture minimale** (échec de `verify.ps1` en dessous) : Domain + Application ≥ **90 %** lignes / 80 % branches ; Infrastructure ≥ 80 % ; ViewModels ≥ 70 %.
7. Tout code de prod à 0 % de couverture est du **code mort potentiel** : tester ou supprimer.

### 3.3 Lancer un test ciblé avec xUnit v3 / MTP

`dotnet test --help` confirme que le dépôt utilise Microsoft.Testing.Platform, mais ses options générales ne filtrent pas un test xUnit individuel. Après compilation, transmettre le filtre au binaire de test :

```powershell
dotnet tests\UTech.Application.Tests\bin\Release\net10.0\UTech.Application.Tests.dll -method "UTech.Application.Tests.Namespace.Class.Method"
dotnet tests\UTech.Application.Tests\bin\Release\net10.0\UTech.Application.Tests.dll -class "UTech.Application.Tests.Namespace.Class"
```

Le nom de méthode ou de classe doit être pleinement qualifié. Ne pas utiliser `dotnet test --project ... -method` : les sélecteurs xUnit v3 sont des arguments du runner du module, pas des options générales `dotnet test`.

---

## 4. Zéro code mort

« Code mort » = symbole jamais appelé en production, paramètre inutilisé, branche inatteignable, `using` inutile, ressource/style XAML non référencé, package NuGet non utilisé, fichier orphelin, `TODO` sans ticket.

- Ne crée **que** ce que la tâche en cours utilise (YAGNI). Pas d'« API au cas où », pas d'interfaces à une seule implémentation **sans raison** (testabilité, frontière d'infrastructure, extension prévue dans `docs/02`).
- Les analyseurs (voir [[13-Socle-technique-config]]) sont en **erreur** : `IDE0051` (membre privé inutilisé), `IDE0052`, `IDE0060` (paramètre inutilisé), `IDE0005` (using inutile), `CS8019`.
- Avant de rendre : `dotnet build -warnaserror`, lis le rapport de couverture, supprime ce qui est à 0 %.
- Supprimer vaut mieux que commenter. **Pas de code commenté** dans le dépôt (Git garde l'historique).
- Un `TODO` doit référencer une ligne du backlog : `// TODO(M3-12): …`.

---

## 5. Architecture et dépendances entre couches

```text
Desktop ──► Application ──► Domain
   │             ▲
   └──► Infrastructure ──┘   (Infrastructure implémente les interfaces d'Application)
```

- `Domain` : **0 dépendance** (ni EF, ni WPF). Entités, objets-valeurs, règles pures.
- `Application` : cas d'usage, interfaces (ports), validation, autorisations. Ne référence ni EF Core ni WPF.
- `Infrastructure` : EF Core, SQLite, impression, PDF, sauvegarde, hachage, images.
- `Desktop` : XAML, ViewModels, composition (`Host`/DI). **Aucune logique métier** dans le code-behind ni les ViewModels : ils appellent des cas d'usage.
- Les droits sont vérifiés dans **Application** (cas d'usage), pas seulement masqués dans l'UI.
- Pas de MediatR / AutoMapper / bibliothèques « magiques » : classes de cas d'usage simples injectées (voir ADR-005).

Ces règles sont vérifiées par `UTech.Architecture.Tests`. Un test d'architecture rouge = tâche non terminée.

---

## 6. Données, argent, temps

1. **Argent** : `long` en Ariary via le type `Money`. Jamais `float/double/decimal` pour un montant. Remise en % : calcul entier, arrondi **au plus proche (0,5 vers le haut)**, un seul endroit (`Money.ApplyPercent`).
2. **Temps** : stocker `*AtUtc` (`DateTime` UTC) + `BusinessDate` (`DateOnly`, fuseau `Indian/Antananarivo`, UTC+3). Les rapports « jour/semaine/mois/année » filtrent sur `BusinessDate`. Semaine = lundi→dimanche. Interdit : `DateTime.Now`, `DateTime.UtcNow`.
3. **Numéros** de ticket/facture : séquence **sans trou**, attribuée dans la **même transaction** que la vente. Jamais réutilisée.
4. **Ventes immuables** : jamais `UPDATE`/`DELETE` d'une vente validée, **sauf** le passage contrôlé `Sale.Status = Cancelled` prévu par BR-32 lors d'une annulation. Annulation = enregistrement d'annulation + mouvements de stock inverses.
5. **Stock** : le stock n'est modifié **que** par un `StockMovement` (journal append-only), dans la même transaction que l'opération.
6. **Suppression** : produits/variantes/utilisateurs déjà utilisés → **désactivation**, jamais `DELETE`.
7. **Migrations EF** : ne **jamais** modifier une migration déjà livrée ; en créer une nouvelle. Sauvegarde automatique de la base **avant** toute migration. Test d'intégration « base N-1 → N ».
8. Les `Seeds` (tailles, catégories, modes de paiement) passent par `HasData` avec des Id fixes.

---

## 7. Sécurité et exécution hors ligne

- **Aucun accès réseau** : `HttpClient`, `WebClient`, sockets, télémétrie, polices/CDN distants sont **bannis** (`BannedSymbols.txt`). Tout est embarqué dans l'installateur.
- **Mots de passe** : `Rfc2898DeriveBytes.Pbkdf2` (SHA-256, sel 16 octets aléatoire, **≥ 600 000 itérations**), comparaison en temps constant (`CryptographicOperations.FixedTimeEquals`). Pas de mot de passe par défaut dans le code : l'assistant de 1ʳᵉ exécution crée le Propriétaire.
- Verrouillage après 5 échecs (délai croissant). Journal d'audit pour : connexion, échec, création/modif utilisateur, annulation de vente, ajustement de stock, changement de prix, clôture de caisse, restauration.
- **SQL** : requêtes EF/LINQ ou `FromSql` **interpolé** (paramétré). **Interdit** : concaténer du texte utilisateur dans du SQL, `FromSqlRaw` avec chaîne construite.
- **Validation d'entrée** à la frontière (cas d'usage) : longueurs, plages, formats, montants ≥ 0, quantités > 0.
- **Injection ESC/POS** : tout texte envoyé à l'imprimante (nom de produit, nom de client) est **assaini** (suppression des octets de contrôle < 0x20 sauf `\n`, remplacement des caractères hors page de code). Test obligatoire.
- XSS/CSRF : sans objet (pas de web) — mais appliquer l'échappement dans les rendus PDF/ticket et ne jamais interpréter de saisie comme du code/format.
- Pas de secret dans le dépôt, pas de chemins absolus de développeur, pas de données réelles dans les tests.
- Les journaux (Serilog, fichier local, rotation) **ne contiennent ni mot de passe ni donnée personnelle superflue**.

---

## 8. Conventions de code

- C# récent (`LangVersion latest`), `Nullable` activé, `file-scoped namespace`, `sealed` par défaut, `record` pour objets-valeurs/DTO, `required` pour champs obligatoires.
- `async` de bout en bout, `CancellationToken` sur les cas d'usage et accès DB. **Interdit** : `.Result`, `.Wait()`, `async void` (sauf handlers d'événements UI), `Task.Run` pour masquer du code bloquant.
- Erreurs métier attendues → `Result<T>`/`Error` typés (pas d'exceptions pour le flux normal). Exceptions pour l'inattendu ; jamais de `catch (Exception)` muet.
- Lectures EF : `AsNoTracking()` ; pagination ; jamais `ToList()` avant le filtre.
- MVVM avec **CommunityToolkit.Mvvm** (`[ObservableProperty]`, `[RelayCommand]`). Pas de logique dans le code-behind (hors purement visuel).
- Libellés dans `Strings.resx` (fr). Montants et dates formatés par les services dédiés (culture `fr-FR`, séparateur de milliers espace insécable).
- UI : cibles tactiles ≥ 44 px, navigation clavier complète, contraste suffisant, focus visible. Thème : `ThemeMode="System"` natif.
- Noms en **anglais** dans le code (entités : `Sale`, `StockMovement`), libellés UI en **français**.

---

## 9. Dépendances (NuGet) et licences

- **Aucun nouveau package** sans : (1) recherche d'un équivalent dans la BCL / packages existants, (2) vérification **licence** (usage commercial gratuit ?), **dernière mise à jour**, compatibilité net10.0, (3) **ADR** dans `docs/11-…`.
- Versions centralisées (`Directory.Packages.props`). **Ne jamais inventer un numéro de version** : utiliser `dotnet add package` puis figer la version résolue.
- **Interdits** : FluentAssertions ≥ 8 (licence commerciale) → utiliser **Shouldly**. Méfiance sur les bibliothèques passées en licence commerciale ces dernières années (ex. MediatR, AutoMapper) : vérifier avant tout usage.
- Supprimer un package devenu inutile dans la même tâche.

---

## 10. Honnêteté technique (anti-hallucination)

- N'invente pas d'API, de commande, de paramètre ou de package. Si tu n'es pas sûr : écris un **test d'exploration** (spike) ou lis la doc officielle ; sinon dis-le.
- Ne prétends jamais qu'un test passe sans l'avoir exécuté. Colle la **sortie réelle** (résumé) de `verify.ps1`.
- Impression : l'imprimante **n'est pas encore achetée** ; ne prétends pas avoir testé sur matériel. Utilise `MemoryReceiptPrinter` + golden files.
- Si une exigence est ambiguë : **ne tranche pas en silence**. Prends l'hypothèse par défaut consignée dans `docs/11-…`, documente-la, continue.

---

## 11. Git

- Branche par jalon/tâche : `feat/m2-vente-atomique`, `fix/…`. `main` est **toujours vert**.
- Commits **Conventional Commits** : `feat(sales): …`, `fix(cash): …`, `test(stock): …`, `refactor: …`, `docs: …`, `chore: …`.
- Petits commits, un sujet chacun. Le message dit **pourquoi**. Pas de fichiers générés (`bin/`, `obj/`, `*.db`, logs) ni de secrets.
- Avant commit : `scripts/verify.ps1` vert, registre à jour, aucun `TODO` orphelin.

---

## 12. Définition de « Terminé » (Definition of Done)

- [ ] Recherche anti-doublon faite et mentionnée
- [ ] Tests unitaires **et** (si DB/impression/transaction) d'intégration écrits d'abord, verts
- [ ] Aucune règle d'architecture violée (tests d'architecture verts)
- [ ] Aucun avertissement de build (warnings = erreurs), formatage OK (`dotnet format --verify-no-changes`)
- [ ] Couverture ≥ seuils ; aucun code à 0 % non justifié ; aucun code mort
- [ ] Droits vérifiés côté Application + test « vendeur refusé / propriétaire autorisé »
- [ ] Textes dans `Strings.resx`, aucune chaîne en dur
- [ ] `docs/CODE-REGISTRY.md` et, si besoin, la doc métier à jour
- [ ] Test manuel décrit (écran, étapes, résultat) quand l'UI change
- [ ] Rapport de fin de tâche rédigé (§13)

---

## 13. Format du rapport de fin de tâche

```text
Tâche      : <ID backlog + titre>
Recherché  : <mots-clés> → <existant réutilisé / rien d'équivalent>
Créé       : <fichiers/types>      Modifié : <…>      Supprimé : <…>
Tests      : +<n> unitaires, +<n> intégration (noms des 3 plus importants)
verify.ps1 : <VERT/ROUGE> — couverture Domain/App/Infra/VM = x/x/x/x %
Registre   : à jour (oui/non)
Hypothèses : <décisions prises, renvois docs/11>
Reste à faire / risques : <…>
```

---

## 14. Interdits absolus (liste courte)

`DateTime.Now` · `HttpClient` · `double/decimal` pour l'argent · `UPDATE/DELETE` d'une vente validée · logique métier dans le XAML/code-behind · SQL concaténé · test désactivé pour « faire passer » · package sans ADR · code commenté · classe `Utils/Helper` · mot de passe en dur · modification d'une migration déjà livrée · affirmer un test réussi sans l'avoir lancé.
