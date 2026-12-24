# ValCraft 0.14 — Complicité des dragons

Candidat cumulatif issu de ValCraft 0.13 Expéditions. Unity 6000.6.3f1 / URP 17.6.0 inchangés. Cette version ne requiert pas de créer un monde neuf pour bénéficier de la complicité. Les expéditions restent soumises aux règles de génération de la 0.13.

## En jeu

Ouvrir J après l'éclosion, puis Complicité. Le carnet d'origine, le refuge, le Royaume, les trois repas de croissance, H (monture), P (pouvoir) et les onze races sont conservés. Aucune obligation de soin, aucune jauge de faim, de santé ou de tristesse. Le score ne décroît jamais.

| Tempérament | Races | Bonus |
| --- | --- | --- |
| Câlin | Aurore, Givre, Blizzard | Caresse : +7 au lieu de +5 |
| Joueur | Sirocco, Arc-en-ciel | Jeu : +8 au lieu de +6 |
| Curieux | Astral, Comète, Boréal | Jeu : +8 au lieu de +6 |
| Courageux | Braise, Obsidienne, Éclipse | Pouvoir réussi : +3 au lieu de +2 |

Chaque race a un favori stable (pomme, carotte, tomate ou blé). Une friandise adulte vaut +10 si favorite, +7 sinon. L'interface privilégie l'aliment préféré s'il est dans le sac, puis le choix habituel de l'inventaire. Une friandise consomme exactement un aliment existant : elle ne fait pas grandir le dragon ni ne change ses pouvoirs. Caresser et jouer sont gratuits, également disponibles pour le bébé. Les trois actions ne sont pas possibles en selle et partagent 18 secondes de délai en temps de jeu, indépendamment pour chaque compagnon. Elles rappellent le dragon et déclenchent une pose de réaction de 3,2 secondes, puis le comportement de suivi/repos existant reprend. Le vol monté et son animation restent inchangés.

Un repas de croissance réussi rapporte +3. Le déplacement réel par Explorer.Step en selle rapporte +2 par 100 m cumulés, jusqu'à 5 000 m, même après le dressage initial de 250 m. Une téléportation, un changement de monde ou une rotation de caméra ne compte pas comme un déplacement. Un pouvoir réussi rapporte +2 (+3 pour Courageux). Le score est plafonné à 100. Les pouvoirs, leurs délais de recharge et les conditions du dressage sont conservés.

| Complicité | Titre | Accessoire disponible |
| --- | --- | --- |
| 0–19 | Première rencontre | Aucun |
| 20–49 | Amis | Foulard rouge |
| 50–79 | Compagnons | Médaillon étoilé |
| 80–100 | Inséparables | Couronne d'or |

Le bouton Changer parcourt les accessoires débloqués, puis revient à aucun. Les accessoires sont visibles sur le dragon actif lorsqu'il est présent ; la décoration des modèles du refuge n'est pas ajoutée dans ce candidat. Ils ne sont pas des objets du sac. Les trois défis du carnet (5 interactions, 500 m en vol, 3 pouvoirs) sont des objectifs indicatifs sans récompense additionnelle. Les gestes sont des poses de tête, ailes et queue, sans nouveau moteur de pathfinding.

## Compatibilité et implémentation

- `DragonBond.cs` : règles pures de progression, normalisation des six nouveaux champs, bonus de tempérament, plafonds, déblocages.
- `Game.DragonBond.cs` : écran dédié, actions, accessoires en cubes et réactions.
- `Game.Dragon.cs` / `Game.DragonBook.cs` : intégration additive aux animations, repas et carnet.
- `Explorer.cs` : normalisation individuelle au chargement ; distance réelle après collision, sans modifier la logique de déplacement.
- `Game.Refuge.cs` : délai des compagnons inactifs ; `Game.Kingdom.cs` : bonus après un pouvoir réussi.
- `Game.cs`, `Game.UI.cs` : écran et routage ; numéro visible 0.14.
- `Game.CheckDragonBond.cs`, `Game.Check.cs`, `TEST-DRAGONS.ps1` : nouvelle recette dédiée.

La sauvegarde JSON conserve `version=1`. Les champs `bond`, `bondActions`, `bondPowers`, `bondAccessory`, `bondCooldown`, `bondMeters` sont additionnels sur chaque `Dragon` ; par défaut ils valent zéro pour une sauvegarde ancienne. Les valeurs hors limites sont normalisées. La progression historique, l'identité, les œufs, le dressage et les pouvoirs ne sont pas reconstruits. Ne pas réenregistrer un monde avec une ancienne version : son sérialiseur ne connaît pas les champs de la 0.14. Sauvegarder le répertoire des mondes avant tout essai. Les terrains, coffres, recettes, shaders, paramètres URP et fichiers de génération ne sont pas modifiés dans ce chantier.

## Qualification

1. Ouvrir le projet avec Unity 6000.6.3f1. Compiler, lancer le jeu et ouvrir J puis Complicité.
2. Avec un dragon éclos, caresser et observer le geste ; tester l'interaction suivante après 18 secondes de jeu ; vérifier les favoris et le coût d'une friandise adulte.
3. Voler, utiliser un pouvoir, dépasser les seuils et changer l'accessoire ; changer de compagnon et vérifier l'indépendance des scores.
4. Construire via Valcraft > Construire pour Windows. Exécuter `TEST-DRAGONS.ps1` depuis le projet. Journal dans Logs, captures `Dragons-*.png` dans Build. Résultat attendu `VALCRAFT DRAGONS CHECK PASSED`. La recette utilise des fichiers de test et un monde isolé, jamais les mondes usuels.
5. Relancer aussi `TEST-URP.ps1`, `TEST-GRAPHICS.ps1`, `TEST-WEATHER.ps1`, `TEST-EXPEDITIONS.ps1` pour vérifier la base cumulative.

`python VERIFY-014.py chemin/ValCraft-0.13-expeditions.zip` vérifie le périmètre des sources et des règles sur un modèle Python indépendant. `QA-014.txt` rapporte les résultats réellement exécutés. Aucun compilateur C# ni Unity n'est disponible ici ; les tests C# et la recette visuelle ne sont pas exécutés. Les anciens candidats G1, G2 et 0.13 restent à tester sur le PC de l'utilisateur.
