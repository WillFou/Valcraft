# ValCraft 0.16 — Journal des quêtes

Candidat cumulatif issu du ZIP 0.15 Construction. Unity 6000.6.3f1 et URP 17.6.0 conservés. Aucun changement de terrain, de recettes, de blocs, de pouvoirs, de génération des expéditions, de shaders ou de paramètres graphiques.

## Jouer

Appuyer sur **Y** pendant le jeu, à pied ou à dos de dragon (hors prévisualisation d'un plan). Trois onglets ; Tab passe à l'onglet suivant. Y ou Échap ferme le journal. Le bouton **Suivre** épingle une mission dans le HUD, sous le panneau de performances s'il est affiché ; Masquer la retire. Il n'y a pas de délai, de quête obligatoire, de pénalité ni de récompense perdue parce qu'on a arrêté de jouer.

Quand un objectif est atteint, **Réclamer** donne ses objets dans le sac et une étoile. Le bouton est désactivé si la quantité entière ne tient pas ; l'étoile et la récompense restent alors disponibles. Les étoiles sont calculées à partir des quêtes réclamées, sans seconde monnaie ni compteur redondant. À quatre étoiles, le titre Ami du Val apparaît ; à huit, Légende du Val. Un message spécial s'affiche quand toutes les quêtes disponibles sont réclamées. Les quêtes peuvent être réalisées dans n'importe quel ordre et sans les sélectionner auparavant.

| Catégorie | Quête | Objectif | Récompense |
| --- | --- | --- | --- |
| Exploration | Un trésor du Val | 1 trésor historique (Aventure) | 3 lanternes |
| Exploration | L’appel du grand monde | 2 biomes (graine aléatoire) | 4 pommes |
| Exploration | Aux cinq horizons | 5 biomes (graine aléatoire) | 1 diamant |
| Exploration | Un secret retrouvé | 1 sceau (si au moins 1 lieu généré) | 4 lanternes |
| Exploration | Collectionneur de sceaux | 3 sceaux (si au moins 3 lieux générés) | 2 améthystes |
| Construction | Premiers matériaux | 20 blocs récoltés à la main/outil | 8 pavés |
| Construction | Les mains du bâtisseur | 20 objets posés à la main/outil | 4 fenêtres |
| Construction | Apprenti artisan | 3 actions de fabrication réussies | 4 lanternes |
| Construction | Architecte du Val | 1 plan construit | 2 bibliothèques |
| Dragons | Une nouvelle amitié | 1 dragon éclos | 3 pommes |
| Dragons | Compagnons de cœur | 20 points avec un même dragon | 5 carottes |
| Dragons | Les ailes du Val | 250 m en selle avec un même dragon | 1 saphir |
| Dragons | Un peu de magie | 3 pouvoirs réussis avec un même dragon | 1 rubis |

Un monde aventure récent avec au moins trois lieux a 13 quêtes disponibles. Un monde créatif récent avec au moins trois lieux en a 12 (pas de trésor historique). Un monde classique sans expédition en a 8 en Créatif ou 9 en Aventure. Les objectifs indisponibles sont visibles avec un motif et exclus du dénominateur. Les récompenses utilisent des objets existants, finis même en Créatif. Elles ne sont pas un nouveau mécanisme de création d'objets illimités.

## Règles et compatibilité

- `QuestJournal.cs` : catalogue aux identifiants stables, règles de disponibilité, plafonds, suivi, état de complétion persistant et réclamation unique. Les progrès déjà enregistrés (trésors, biomes, sceaux, dragon éclos, dressage, complicité, pouvoirs) sont reconnus. Pour les dragons, c'est le meilleur résultat individuel, pas la somme de plusieurs compagnons. La distance prend le maximum de l'ancien compteur d'entraînement et de la distance de complicité ; ils ne sont pas additionnés car ils recouvrent des trajets communs.
- Compteurs nouveaux : récolte de bloc réellement ajouté au sac, pose manuelle d'un objet (lit/porte = un objet), cellules récoltées/posées par les outils de chantier, fabrication réussie à l'atelier (une action, même si plusieurs lots), modèle réellement posé. Le pinceau compte la récolte et la pose s'il remplace un bloc avec succès. Une récolte agricole, un transfert de coffre, la réclamation d'une récompense et la pose automatique des cellules d'un plan ne font pas avancer les compteurs manuels. Les refus normaux ne comptent pas. Le mode Créatif compte la pose illimitée, mais pas un bloc détruit lorsque le sac de ce bloc est déjà plein. Les compteurs démarrent à zéro dans les anciens mondes : le jeu n'invente pas d'actions historiques.
- `Game.Quests.cs` : journal, trois onglets, jauges, suivi d'une mission, réclamation et HUD. Les états sont indépendants par monde ; l'onglet est transitoire et revient à Exploration lors d'un changement de monde.
- `Workshop.cs` : ajout groupé de récompense seulement si le sac appartient à ce Progress et si la capacité suffit. Le bit de réclamation et le stock font partie du même objet `Progress` et sont écrits ensemble par le mécanisme historique de fichier temporaire/remplacement. Si l'écriture échoue, l'état en mémoire reste cohérent et sale ; l'utilisateur doit réessayer la sauvegarde. Il n'y a pas de transaction externe ni de garantie contre la restauration volontaire d'une ancienne sauvegarde.
- `Progress.quests` : objet JSON optionnel (compteurs bornés, deux masques, suivi ID+1). Le format reste `version=1`, les anciens fichiers sont lisibles ; les données nouvelles sont perdues si on réenregistre un monde avec une ancienne version. Faire une copie du dossier de sauvegardes partagé avant les essais.

## Qualification

### Hors Unity, effectué ici

`python VERIFY-016.py <chemin-vers-0.15.zip>` : comparaison binaire avec la base, vérification du catalogue lu directement depuis le C#, vérification statique des routes et de la séquence des opérations, simulation indépendante des règles de progression, disponibilité et réclamation. Résultats dans `QA-016.txt`. Ce modèle ne compile ni n'exécute les sources C#.

### Sur le PC, à effectuer

1. Décompresser dans un nouveau dossier. Conserver l'URP validé et sauvegarder le répertoire commun des mondes. Ouvrir Unity 6000.6.3f1 et vérifier la console après import.
2. En jeu, Y, suivre Premiers matériaux, récolter 20 blocs et réclamer 8 pavés. Vérifier le suivi, l'étoile, le stock et le refus d'une seconde réclamation. Tester aussi le mode Créatif et un monde ancien. Les quêtes d'expédition nécessitent des lieux générés à partir de la 0.13.
3. Fabriquer plusieurs objets, construire un plan, consulter les quêtes des dragons et des biomes. Vérifier que les compteurs ne changent pas après un refus.
4. Construire Windows via le menu Valcraft, puis exécuter `TEST-QUESTS.ps1`. La recette C# dédiée vérifie notamment l'import d'anciens champs, les différents cas de disponibilité, les récompenses uniques, le stock plein, les vrais événements de pose/récolte/outils/fabrication/plan, les contrôles du journal rendu, les sauvegardes et l'indépendance des mondes. Résultat attendu `VALCRAFT QUESTS CHECK PASSED`. Les captures `Quetes-*.png` seront dans Build et le journal dans Logs.
5. Rejouer les recettes précédentes. G1, G2, 0.13, 0.14 et 0.15 n'ont pas encore été validées par l'utilisateur dans cette conversation.

**Limites** : aucun éditeur Unity ni compilateur C# avec références Unity n'est disponible ici. Compilation C#, compilation shader, exécution de la recette et rendu du journal non effectués. Pas d'exécutable Windows livré. Le candidat contient les sources complètes.
