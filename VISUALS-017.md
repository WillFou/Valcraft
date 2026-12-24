# ValCraft 0.17 — Graphismes avancés

**Base :** archive `ValCraft-0.16-quetes.zip`, Unity 6000.6.3f1, URP 17.6.0. Candidat cumulatif, sans modification de la génération du monde, des blocs, des règles, de l'inventaire, des recettes, du format de sauvegarde ou de la progression. Les versions antérieures et leurs recettes restent dans le projet.

**État :** implémentation dans les sources, contrôles statiques et modèles mathématiques indépendants réalisés. Aucun éditeur Unity, compilateur Unity/HLSL ni GPU de jeu disponible dans cet environnement. Compilation, exécution de la recette Windows, qualité visuelle et coût GPU non validés.

## Installation

1. Décompresser dans un nouveau dossier, par exemple `D:\Unity\ValCraft-0.17`. Garder la version URP que tu as déjà validée.
2. Fermer le jeu et copier `%USERPROFILE%\AppData\LocalLow\Valcraft\Valcraft` avant les essais. Même identifiant d'application : les mondes et les préférences graphiques restent partagés entre les versions. La 0.17 n'ajoute pas de champ de sauvegarde de monde, mais conserve les champs des versions 0.13 à 0.16.
3. Ajouter le projet à Unity Hub, ouvrir avec Unity 6000.6.3f1. Attendre la compilation et la configuration URP native. Au besoin, lancer **Valcraft > Configurer URP**.
4. Ouvrir `Assets/Valcraft.unity` et cliquer sur Play. Choisir **Graphismes > Ultra**, puis vérifier que **Détails 0.17**, **Vent végétal** et **Eau avancée** sont activés. F3 affiche les mesures disponibles.

## Contenu

| Effet | Classique | Équilibré | Ultra |
| --- | --- | --- | --- |
| Atlas terrain d'origine | 16 × 16 par tuile | 16 × 16 + détail 32 × 32 à proximité | Détail 32 × 32 à proximité |
| Intensité de détail | 0 | 65 % | 100 % |
| Vent des herbes et fleurs (amplitude maximale X) | 0 | 0,065 bloc | 0,11 bloc |
| Écume et eau peu profonde | Non | Oui, si eau et détails activés | Oui, si eau et détails activés |
| Motifs d'écailles et reflet stylisé des dragons | Non | Modérés | Renforcés |
| Nuages d'altitude et aurores | Non | Modérés | Renforcés |

- **Textures.** Un second atlas de 256 × 256 pixels est généré à partir de l'atlas d'origine de 128 × 128. Chaque ancien texel est subdivisé en quatre sous-pixels, avec une modulation déterministe adaptée à la pierre, au sable, au bois, au tissu et aux surfaces naturelles. Alpha identique, aucune modification de l'UV des maillages ni des icônes de l'inventaire. Les textures émissives et les silhouettes délicates sont protégées. Le shader réduit progressivement le détail entre 18 et 36 blocs pour éviter le scintillement. Ce sont des textures pixel art procédurales, pas des textures photographiques ni des normal maps. Mémoire brute supplémentaire de l'atlas : 256 Kio en RGBA32, hors copie CPU et surcoûts du moteur.
- **Végétation.** Seules les herbes, pâquerettes et coquelicots décoratifs bougent. Racines fixes, déplacement borné, amplitude renforcée par la météo. Même fonction de déplacement dans les passes couleur, ombre et profondeur. Aucun changement de maillage généré sur CPU, de collision ou de récolte. Les arbres et cultures n'ont pas d'animation supplémentaire dans cette version. Les normales de l'herbe restent celles du maillage d'origine.
- **Eau.** La surface lit le tampon de profondeur opaque URP, grâce à une demande de profondeur de la caméra dans les profils concernés et à une copie après les objets opaques. Dégradé de couleur, transparence, écume pixelisée et motifs stylisés de type caustique dans les zones peu profondes. Effet limité à proximité (fondu entre 24 et 48 blocs) et au-dessus de l'eau ; pas de changement dans les mines sèches ni de simulation de vagues physiques. La profondeur est estimée à partir du rayon de vue ; les objets opaques immergés peuvent également produire une bordure d'écume. Les passes DepthOnly du terrain et des créatures respectent le découpage alpha et les distances existantes. L'effet dépend de la disponibilité et de la précision du tampon de profondeur dans URP. Pas de réflexion géométrique ou réfraction réelle.
- **Dragons.** Les grandes pièces de peau du corps, de la tête et de la queue reçoivent un motif d'écailles pixelisées et un léger reflet solaire, avec fondu à distance. Le marquage utilise un MaterialPropertyBlock posé lors de la construction du modèle. Les yeux émissifs et les accessoires restent indépendants. Aucun changement d'animation, de race, de comportement ou d'enregistrement des dragons.
- **Ciel.** Nuages plus hauts et fins, aurores vertes/violettes dans les biomes froid et enchanté, progressivement visibles la nuit et réduites par les nuages et la météo. Aucun flash plein écran.

## Réglages et retour en arrière

Dans le menu Graphismes, **Détails 0.17** commande les textures, les écailles, les nuages, les aurores et la profondeur de l'eau. **Vent végétal** est indépendant. **Eau avancée** coupe l'ancien effet G1 et le nouveau calcul de profondeur en même temps. Bloom, météo, particules, VSync et limite FPS sont conservés. Les deux nouveaux réglages sont dans PlayerPrefs, sans écriture de sauvegarde de monde. En désactivant Détails et Vent, on retrouve les options visuelles G1/G2 sous le même profil ; le retour pixel à pixel reste à vérifier. Classique désactive les effets avancés. Le renderer partagé est configuré pour copier la profondeur après les objets opaques et deux passes DepthOnly ont été ajoutées ; même en Classique, ce changement structurel du pipeline mérite une validation.

## Qualification proposée

- Premier import : vérifier la console Unity (notamment les quatre shaders et les deux nouveaux includes). Construire le jeu Windows avec **Valcraft > Construire pour Windows**.
- Recette existante étendue : `powershell -NoProfile -File .\TEST-GRAPHICS.ps1 -Mode Compare`. Le script conserve le marqueur `VALCRAFT GRAPHICS CHECK PASSED` et détecte aussi les principaux messages d'erreur shader. Il vérifie les profils, les textures réellement générées et liées au matériau, les 65 536 alpha, les couleurs des tuiles protégées, les propriétés des dragons, l'activation des options, la profondeur et le retour classique. Les captures `Build/Graphics-check/Lac-017-effets-off.png` et `Lac-017-effets-on.png` sont prises à la même position. Ce sont des supports de comparaison visuelle, pas une preuve d'identité des images. Lancer également les recettes historiques `-Mode Classic`, `-Mode Ultra`, `TEST-WEATHER.ps1`, `TEST-QUESTS.ps1` si le premier import est correct.
- Visuel : comparer à la même position et résolution avec Détails/Vent désactivés puis activés. Observer pierre, bois, tissus, silhouettes des fleurs et fenêtres ; vérifier que la végétation bouge avec ses ombres sans se détacher du sol. Tester le lac sous plusieurs angles, au bord et au large, depuis dessous, en plein soleil et la nuit. Vérifier la lisibilité du HUD avec et sans bloom et l'absence de mousse dans les zones où le fond est profond. Approcher un dragon puis s'éloigner ; vérifier ses yeux et ses accessoires. Dans un monde avec les biomes, visiter la montagne polaire et la forêt enchantée la nuit et par temps clair. Les aurores ne sont pas présentes dans la vallée de départ ni dans les biomes chauds.
- Performance : F3 à résolution identique, même position et même météo, VSync off et FPS illimités. Comparer Détails/Vent off/on dans Équilibré et Ultra après stabilisation ; le tampon de profondeur peut ajouter un coût de bande passante ou une pré-passe selon le matériel. Aucune promesse de FPS.
- Vérification hors Unity reproductible : `python VERIFY-017.py <chemin-vers-archive-0.16>` ; voir `QA-017.txt`. Vérifications de structure et modèles indépendants, non exécutés en C# ou en HLSL.

## Décisions et limites

La 0.17 privilégie les effets réversibles avec peu de dépendances. Pas de SSAO écran, de SSR, de caméra de réflexion, de post-traitement supplémentaire ou de modification d'URP. Les véritables reflets et l'occlusion ambiante écran nécessiteraient une qualification dédiée des passes et un profilage GPU avant intégration. API URP vérifiées dans la documentation de la série 17.0 (la compilation de 17.6.0 reste à faire) :
- https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.0/api/UnityEngine.Rendering.Universal.UniversalAdditionalCameraData.html
- https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.0/api/UnityEngine.Rendering.Universal.UniversalRendererData.html
- https://docs.unity3d.com/6000.0/Documentation/Manual/urp/writing-shaders-urp-reconstruct-world-position.html
