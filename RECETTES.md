# Recettes visuelles M5-UX

Ces vérifications manuelles complètent les tests automatisés. Elles doivent être effectuées dans l'application Windows à 1366 × 768, en thème clair et sombre, puis aux échelles 100 % et 125 %. Ne pas considérer M5-UX comme validé avant la confirmation du Propriétaire.

## Coque et navigation

- Se connecter successivement comme Propriétaire puis Vendeur; vérifier que seules les pages autorisées apparaissent et que les groupes sont correctement localisés.
- Naviguer entre les pages et vérifier le titre commun, l'identité et le rôle affichés sans titre dupliqué.
- Vérifier que le statut de caisse est lisible, distinct par icône, libellé et indicateur; cliquer dessus doit ouvrir la Caisse.
- Vérifier que « Verrouiller » conserve l'identifiant à l'écran de connexion et que « Se déconnecter » l'efface.
- Parcourir les commandes au clavier, vérifier les cibles de 44 px et le focus visible.

## Caisse

- Vérifier que catalogue et panier restent côte à côte sans défilement de page; seuls leurs contenus peuvent défiler.
- Avec une caisse ouverte, vérifier le statut, les tuiles produit, les quantités, les filtres et les messages de stock disponible/faible/épuisé.
- Rechercher un terme sans résultat; l'état vide doit être explicite. À l'ouverture de l'écran sans recherche, ne pas afficher cet état.
- Vérifier les commandes de vente, le panneau d'ouverture lorsque la caisse est fermée, la clôture et le retour de succès.
- Après une vente imprimable, vérifier l'action « Réimprimer » dans le retour de succès; confirmer que l'action reste absente quand aucune réimpression n'est possible.

## Ventes, tableau de bord et rapports

- Dans Ventes, vérifier filtres, liste, détails et état vide; confirmer que l'état vide n'empêche pas d'utiliser les filtres.
- Dans le tableau de bord, vérifier les cartes d'indicateurs, l'état sans ventes, les filtres et l'état vide du classement.
- Dans Rapports, parcourir les onglets et vérifier les graphiques, tableaux, états vides et export; confirmer que l'en-tête de page n'est pas répété.
- Comme Vendeur, confirmer que les pages et données réservées au Propriétaire restent inaccessibles.

## Journal d'audit, Paramètres et valorisation

- Dans Journal d'audit, vérifier les filtres date/utilisateur/action, la pagination, l'état vide et l'ordre du plus récent au plus ancien; un Vendeur ne doit pas voir la page.
- Dans Paramètres, modifier le nom, l'adresse, le téléphone, le NIF, le STAT et le pied de ticket, enregistrer, puis rouvrir la session pour confirmer la persistance.
- Vérifier que le pied de ticket enregistré apparaît sur un ticket réimprimé et que la remise max vendeur et le stock négatif sont bien pris en compte.
- Dans Stock, vérifier la valorisation au prix d'achat, le nombre de variantes sans coût et la mise à jour après réception/ajustement.

## Restauration, installateur et performance

- Depuis Paramètres, restaurer une sauvegarde valide : vérifier la confirmation, le contrôle d'intégrité, la création d'une sauvegarde de sécurité, le redémarrage et la présence des données restaurées.
- Restaurer un fichier corrompu : la restauration doit être refusée et la base courante conservée.
- Compiler `U-tech-Setup.exe` avec Inno Setup, l'installer sur un PC vierge sans Internet, vérifier le raccourci Bureau, les droits sur `%ProgramData%\U-tech`, puis désinstaller sans perdre `data\`.
- Mesurer démarrage à froid, vente simple et volume 20 000 variantes / 200 000 lignes de vente; consigner les chiffres et comparer aux cibles de [[01-Vision-et-Perimetre]] §8.

## Critères transverses

- Refaire chaque vérification dans les quatre combinaisons clair/sombre × 100 %/125 %.
- Vérifier le contraste des libellés, des états sélectionnés et désactivés, et s'assurer qu'aucune information de stock ne dépend uniquement de la couleur.
- Vérifier les libellés français, les séparateurs de milliers et l'absence de débordement ou de rognage aux deux échelles.

**Statut** : checklist non exécutée; la recette Windows et la validation du Propriétaire restent requises.
