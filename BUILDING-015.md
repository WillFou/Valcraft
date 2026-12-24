# ValCraft 0.15 — Construction et décoration

Candidat cumulatif de ValCraft 0.14. Unity 6000.6.3f1 et URP 17.6.0 sont conservés. Le chantier ne modifie ni la génération procédurale, ni les identifiants de blocs, ni les recettes, ni les données des dragons/expéditions, ni les chemins des sauvegardes. Aucun nouveau format de sauvegarde.

## Jouer

- **O** : catalogue de plans, disponible dans tous les mondes, anciens et nouveaux, à pied ou en vol créatif (pas en selle ni en ballon).
- Sélectionner un modèle à gauche. Le panneau de droite indique chaque matériau et le rapport stock/besoin. Les douze blocs de base restent illimités en Créatif. Les meubles, tuiles, pavés et autres matériaux fabriqués restent finis dans les deux modes.
- Cliquer **Prévisualiser en 3D**. Viser le dessus d’un bloc (portée de visée historique : 7 m). Ce repère correspond au centre du bord avant du chantier. Le plan s'étend selon son orientation. **N** : rotation de 90°.
- Vert = position et stock valides ; rouge = refus avec motif affiché. Préparer manuellement un sol plat de la taille indiquée, entièrement libre au-dessus. Reculer si le personnage occupe le volume. Rien n'est automatiquement excavé, aplani ou remplacé.
- **Clic droit** : fixer une position valide. Le plan devient doré. **Clic gauche** : libérer le repère ; un second clic sans repère annule la prévisualisation. **Entrée** : confirmer la pose après une nouvelle validation. **Échap** : annuler. **O** : revenir au catalogue. Pas de pose ou destruction ordinaire pendant le mode de prévisualisation.
- Une fois construit, chaque élément est un bloc ordinaire : utilisable, modifiable et récupérable comme avant. L'ouverture de porte, le sommeil, la lampe, le nid et les outils de jardinage utilisent les mécanismes existants.
- En jeu normal, viser un lit ou une chaise et appuyer sur **N** pour faire défiler rouge, or, vert, bleu et prune. Aucun objet consommé. La rotation et les deux moitiés d’un lit sont préservées. Les meubles eux-mêmes conservent leurs modèles historiques.

### Catalogue et emprise

Dimensions : largeur × profondeur × hauteur en blocs, y compris les espaces de placement. L'emprise au sol est volontairement conservatrice : tout le rectangle doit être soutenu et libre, même dans les coins vides.

| Modèle | Dimensions | Cellules posées | Objets nécessaires |
| --- | --- | ---: | ---: |
| Chalet des aventuriers | 5 × 6 × 6 | 113 | 111 |
| Belvédère du Val | 5 × 5 × 6 | 61 | 61 |
| Jardin des lucioles | 5 × 5 × 2 | 40 | 40 |
| Halle des dragons | 7 × 6 × 6 | 92 | 92 |
| Salon de lecture | 5 × 5 × 5 | 60 | 60 |
| Terrasse du soleil | 5 × 4 × 2 | 28 | 28 |

Le belvédère est la première construction recommandée en Créatif : 40 planches, 12 cèdres, 6 briques, 2 pierres solaires, 1 ardoise, tous illimités dans ce mode. Le jardin comprend six cellules de terre cultivable, sans semis automatique. La halle comporte un nid libre pour le refuge existant. Les autres plans ont des meubles fonctionnels.

## Architecture

- `BuildingPlans.cs` : six modèles déterministes, définition bornée, rotation entière, coûts par objet et validation des meubles appairés. Le nombre d'objets est inférieur au nombre de cellules pour le chalet (lit et porte).
- `Game.Building.cs` : catalogue, état transitoire de prévisualisation, validation du volume et des supports, contrôle du stock, confirmation, placement, changement de tissu. Les contrôles protègent aussi les cultures et les acteurs proches (personnage, animaux, dragons/œufs, gardiens). Le point d'ancrage doit rester à 8,5 m au plus de l’œil à la confirmation. Aucune destruction de bloc dans cette action.
- `Workshop.cs` : vérification agrégée des coûts avant tout prélèvement. Le chemin de fabrication, de collecte et de pose ordinaire reste identique.
- `PlanGuide.shader` : shader URP unlit, alpha et contours ; un seul maillage de prévisualisation contenant les faces externes des cellules, sans ombre ni collision. C'est un aperçu de l'occupation des cellules, pas un rendu photoréaliste des meubles ou des textures.
- `ChunkMesh.Home.cs` : réutilisation des cinq tuiles de tissu existantes de l'atlas (54 à 58) pour chaise et lit. Bits 4 à 6 du style byte historique ; couleur zéro rouge, bits 0 à 3 inchangés. Aucun changement de modèle JSON. Une ancienne version ignore les nouvelles couleurs dans son rendu.
- `Game.cs`, `Game.UI.cs`, `Game.Tools.cs`, `Game.Home.cs` : intégration limitée aux entrées, écrans, prévisualisation et infobulles. Le changement de monde, la pause et l'annulation effacent la prévisualisation. Les blocs sont ensuite enregistrés par le mécanisme historique, après rafraîchissement du terrain.

Un refus normal ne débite rien et ne pose rien. La commande s'exécute de manière synchrone sur le fil principal après validation ; elle n'est pas une transaction de base de données et n'inclut ni annulation de la construction après confirmation, ni garantie de retour arrière sur exception inattendue. Une erreur disque reste signalée par le système de sauvegarde habituel.

## Qualification

### Effectué dans l'environnement de travail

- Comparaison binaire avec le ZIP 0.14 : tous les fichiers historiques présents ; 8 fichiers existants modifiés (7 sources et README), les recettes historiques et les données de sauvegarde non modifiées.
- Interprétation indépendante des six descriptions de plan depuis les méthodes C# : géométrie, dimensions, unicité, coûts, 24 rotations et paires porte/lit.
- 6 000 cas de référence Python de placement et consommation (valides, support absent, occupation, stock insuffisant, acteurs/cultures, eau, limites). Le modèle ne lance pas le code C#.
- 40 combinaisons direction/moitié/couleur, dans la capacité du style byte existant.
- Vérification statique des routes d'entrée, des gardes, du shader et de ses métadonnées. Journal : `QA-015.txt`. Reproduction : `python VERIFY-015.py <chemin-vers-0.14.zip>`.

### À exécuter sur PC avec Unity

1. Décompresser dans un répertoire séparé. Faire une copie du dossier de sauvegardes commun avant tout essai. Ouvrir dans Unity 6000.6.3f1, laisser l'import se terminer. Confirmer l'absence d'erreurs C# et shader.
2. En Créatif, sur un terrain plat, essayer le belvédère : O, modèle, prévisualiser, N, clic droit, Entrée. Tester l'annulation, une obstruction et un emplacement trop proche.
3. En Aventure, vérifier la liste du chalet, un stock insuffisant, les portes et les lits ainsi que la coloration N. Le chalet nécessite notamment 56 planches et 34 tuiles : fabriquer les matériaux via E, ou commencer par la terrasse.
4. Construire Windows via le menu `Valcraft`, lancer `TEST-BUILDING.ps1` et attendre le résultat `VALCRAFT BUILDING CHECK PASSED`. Cette recette qualifie la vraie géométrie des six modèles, les rotations, les refus, la consommation, le menu et l’aperçu, les couleurs des deux moitiés du lit, la reprise des blocs et la récupération du lit. Les captures `Construction-*.png` illustrent les écrans et modèles.
5. Rejouer les recettes historiques si possible. La version 0.15 est cumulative mais G1/G2/0.13/0.14 n'ont pas encore été confirmées par un essai utilisateur dans cette conversation.

**Limite** : l'environnement ne possède ni l'éditeur Unity, ni un compilateur C# avec ses références Unity. Compilation, shader, captures, stabilité de rendu et performances réelles ne sont pas validés. Aucun binaire Windows n'est fourni. Le ZIP contient le projet source complet.
