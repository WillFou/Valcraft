# ValCraft 0.13 — Expéditions

Candidat construit depuis le ZIP G2. Unity 6000.6.3f1 / URP 17.6.0 inchangés.

## Jouer

- Décompresser dans un nouveau dossier, conserver G2 et sauvegarder les mondes.
- Ajouter le projet à Unity Hub, ouvrir `Assets/Valcraft.unity` puis Play.
- Créer un nouveau monde Créatif ou Aventure ; L ouvre le carnet. « Indice » pose un repère approximatif à 16 blocs au sud du coffre. Une découverte se déclenche à 24 blocs en distance 3D. Le coffre doit être ouvert pour gagner le sceau.
- M montre les repères violets (découvert) et or (sceau obtenu). Tous les sceaux du carnet déclenchent un message de félicitations.

## Les lieux

| Lieu | Région | Construction | Sceau |
| --- | --- | --- | --- |
| Tour des voyageurs | Vallée extérieure, est | Ruine et piliers | Voyageur |
| Temple des dunes | Désert | Salle couverte en grès | Solaire |
| Forge oubliée | Volcan | Briques, magma et lanternes | Braise |
| Crypte du givre | Neige | Salle couverte, glace et pierre polaire | Givre |
| Portail des lucioles | Forêt enchantée | Arche, mousse et champignons | Astral |
| Épave des aurores | Tropiques | Coque, mât, voile | Marées |

Ce sont des structures simples de 9 × 9 blocs, avec entrée sud de trois blocs de large. Il ne s'agit pas encore de grands donjons souterrains. Chaque coffre contient huit matériaux adaptés au lieu, trois lanternes et une gemme/pierre solaire. Les sceaux sont des objets virtuels du carnet, sans nouvel identifiant de bloc ni changement des 49 cases du stock. Les coffres sont pillables et démontables une fois vidés, comme les coffres existants.

## Implémentation

`Valley.Expeditions.cs` : recherche déterministe bornée d'un emplacement par type, tenant compte de la graine, du relief, des limites, des biomes, des zones d'arrivée et des éditions déjà générées. Une empreinte incompatible est refusée plutôt que forcée : un monde peut comporter moins de six lieux. La rampe de six blocs raccorde le sol de la ruine au terrain (pas de marche supérieure à un bloc sur cette rampe). Les modifications sont des `Change` ordinaires, jamais des règles nouvelles de génération de secteur.

`Game.Expeditions.cs` : carnet, guidage, découverte et attribution unique à l'ouverture du coffre d'origine. Le repère utilise le système existant, n'autorise aucune téléportation nouvelle. La récompense virtuelle ne peut pas être réattribuée par ouverture répétée ou remplacement du coffre. La découverte depuis le vol nécessite d'être à portée en trois dimensions.

`Progress.expeditions` contient les coordonnées, le type et les états de découverte/collection. `Chest.expedition` est un identifiant 1..6 (0 pour les coffres historiques). Le JSON de version 1 accepte ces champs additifs. L'absence du nouveau tableau est normalisée en tableau vide ; aucun ajout au terrain des sauvegardes existantes. Les nouvelles structures sont créées seulement par `CreateSlot`, avant la première écriture. Une version antérieure qui réenregistre ce monde peut perdre les champs qu'elle ne connaît pas : ne pas rétrograder le même fichier de sauvegarde.

La météo, les dragons, les recettes, les matériaux, le catalogue, les shaders, les dépendances URP et les règles historiques ne sont pas modifiés. Les trois trésors centraux du mode Aventure et les cinq caches de biome sont conservés.

## Qualification

- `VERIFY-013.py <chemin-du-zip-G2>` : comparaisons de sources, métadonnées Unity, conservation des fichiers G2, oracle de géométrie et de progression. Pas une compilation C#.
- Dans Unity : `Valcraft > Construire pour Windows`, puis PowerShell `./TEST-EXPEDITIONS.ps1`. Résultat attendu `VALCRAFT EXPEDITIONS CHECK PASSED`. Ce test utilise des graines de référence et un emplacement temporaire `check-worlds` ; il vérifie les six structures, la conservation des anciens edits et coffres, les rampes et la ligne de visée, le carnet, le guidage, les récompenses uniques, la sauvegarde et l'absence de réapparition. Les captures `Expeditions-*.png` sont produites dans Build.
- Rejouer `TEST-URP.ps1`, `TEST-GRAPHICS.ps1`, `TEST-WEATHER.ps1` et vérifier manuellement les créations Aventure/Créatif, notamment un voyage en dragon, un coffre et le carnet après une découverte.
- Les tests historiques d'Aventure classique conservent leurs assertions de nombre de coffres ; les deux assertions des mondes aléatoires comptent les coffres historiques séparément et vérifient l'addition des expéditions.

**Limites** : pas d'éditeur Unity, de compilateur Unity ni de GPU de rendu dans cet environnement. Les recettes C# ont été écrites, pas exécutées ; la compilation, les six lieux sur les graines Unity réelles, l'aspect visuel, le temps de création et la validation G1/G2 restent à confirmer. Les archives G1/G2 et la version URP validée ne sont pas écrasées. Les œufs supplémentaires, les énigmes, les grands donjons et les pouvoirs de dragon restent des chantiers séparés.
