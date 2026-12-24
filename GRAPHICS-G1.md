# ValCraft 0.12 G1 — candidat graphique

**Base :** ValCraft 0.12 URP, Unity 6000.6.3f1, URP 17.6.0. Les règles du jeu, le format des sauvegardes et la génération des mondes ne changent pas. La version URP précédente reste indépendante.

**Statut :** modifications de sources et vérifications statiques réalisées hors Unity. Compilation, exécution des tests, validation visuelle et mesure des performances non réalisées. Il s'agit d'un candidat, pas d'une livraison qualifiée.

## Installation

1. Décompresser dans un nouveau dossier (par exemple `D:\Unity\ValCraft-G1`). Ne pas écraser le projet URP déjà validé.
2. Sauvegarder le dossier `%USERPROFILE%\AppData\LocalLow\Valcraft\Valcraft` avant les essais. Le jeu garde le même identifiant : les mondes et les préférences Windows sont partagés avec les anciennes versions. Ne pas lancer deux exemplaires du jeu sur les mêmes sauvegardes simultanément.
3. Ajouter le dossier à Unity Hub, ouvrir avec Unity 6000.6.3f1. Attendre la fin de la compilation et de la configuration URP. Au besoin, choisir **Valcraft > Configurer URP**. Les profils et volumes sont générés par l'éditeur natif (pas de YAML URP fabriqué à la main).
4. Ouvrir `Assets/Valcraft.unity` et cliquer sur Play. Choisir **Graphismes** dans le menu principal ou dans le menu Pause. Équilibré est le nouveau profil par défaut ; Classique permet de revenir au rendu de référence.

## Profils

| Paramètre | Classique | Équilibré | Ultra |
| --- | --- | --- | --- |
| MSAA | 2x | 2x | 4x |
| Ombres directionnelles | 2048 / 75 m | 2048 / 90 m | 4096 / 105 m |
| HDR interne et bloom | Non | Modéré | Renforcé |
| Renforcement AO voxel / lumière locale | Non | Léger | Plus marqué |
| Eau avancée et brume par biome | Non | Oui | Oui, détail accru |
| Particules d'ambiance | Non | Réduites | Complètes |

Le HDR désigne ici le tampon de rendu interne d'Unity, pas l'activation d'un écran HDR. Bloom, eau et particules peuvent être désactivés indépendamment dans les profils améliorés. F3 affiche les FPS, le temps moyen par image et le nombre de secteurs actifs. VSync et limite de FPS (60, 120, 165, 240 ou illimitée) sont configurables. Les réglages graphiques sont stockés dans PlayerPrefs, indépendamment du format des mondes. Le profil de référence conserve les effets historiques ; les différences liées au nouveau pipeline commun restent à vérifier visuellement.

## Changements visuels

- Eau : vagues stylisées, reflet analytique du ciel, scintillement solaire et lunaire. Pas de caméra de réflexion, de SSR ni de reflet géométrique des objets.
- Cristaux, minerais, lanternes, magma, champignons magiques, yeux des dragons et étincelles : émission sélective et bloom URP. L'interface est rendue après le post-traitement lorsqu'il est actif afin de ne pas faire luire les textes.
- Grottes : renforcement de l'occlusion ambiante par sommet déjà calculée par le moteur voxel et des couleurs de lumière locale existantes. Ce n'est pas une nouvelle SSAO écran ni un système de lumières dynamiques.
- Ciel : halo solaire et lunaire, horizon teinté progressivement selon les cinq biomes. La distance de brouillard reste inchangée ; pas de color grading global.
- Ambiance : système de particules plafonné à 220 particules (sable, neige, braises, spores, pollen, lucioles). Coupure en intérieur et sous l'eau, remise à zéro lors des téléportations. Les particules n'ont aucun effet sur le gameplay.

## Qualification sur Windows

### Recette manuelle prioritaire

- Vérifier le chargement du menu, l'inventaire et le HUD en Classique, Équilibré et Ultra ; tester les changements de profil en cours de jeu. Vérifier les boutons et la netteté des textes, notamment en ultrawide.
- Comparer la même vue au bord de l'eau au soleil et la nuit ; comparer la mine et un cristal, les yeux des dragons, les ombres et le passage dans plusieurs biomes. Tester les désactivations du bloom, de l'eau et des particules.
- Vérifier la neige et les autres particules à l'extérieur ; aucune émission dans une grotte, en plongée ou sur le menu Pause.
- Mesurer avec F3 au même endroit et à la même résolution, sur les mêmes mondes. Désactiver VSync et choisir FPS illimités pour une comparaison de débit ; relever FPS et ms/image après stabilisation. La cible dépend du PC et de la scène, aucun gain n'est garanti.
- Vérifier les messages de la console Unity. Une vraie comparaison des captures est nécessaire : les scripts ne valident pas la qualité esthétique ni la présence effective des particules.

### Recette automatisée fournie

Dans Unity, lancer **Valcraft > Construire pour Windows**. Dans PowerShell depuis le projet :

```powershell
powershell -NoProfile -File .\TEST-GRAPHICS.ps1
powershell -NoProfile -File .\TEST-GRAPHICS.ps1 -Mode Classic
powershell -NoProfile -File .\TEST-GRAPHICS.ps1 -Mode Balanced
powershell -NoProfile -File .\TEST-GRAPHICS.ps1 -Mode Ultra
```

Compare sélectionne les profils par le menu, vérifie les actifs URP, MSAA, résolution d'ombres, HDR, état du volume et des options, puis écrit des captures `Build/Graphics-check` et un journal `Logs/G1-*.log`. Les trois autres modes exécutent la suite historique dans le profil choisi ; leurs captures historiques peuvent être écrasées entre deux passages. Les tests utilisent les chemins de test existants et n'enregistrent pas les préférences graphiques ; les particules sont désactivées dans les tests pour préserver leur déterminisme. Le script historique `TEST-URP.ps1` reste disponible et utilise Classique. Les recettes doivent être exécutées sur un build Windows, pas uniquement en Play Mode.

## Décisions et limites

Le chantier privilégie les effets locaux et procéduraux, peu coûteux et désactivables. Il ne comprend pas de SSAO URP, de reflets réels, de changement de moteur d'illumination, de réécriture des chunks ni de nouvelles mécaniques de jeu. Ces travaux doivent être décidés après qualification et profilage de G1. Aucun résultat de performance ou de compilation Unity n'est revendiqué. La configuration des profils au premier import et la combinaison HDR/MSAA/post-traitement/RenderGraph sont les premiers points à contrôler.

`MIGRATION-URP.md` documente la version antérieure : la désactivation HDR indiquée dans ce document historique reste vraie pour Classique, pas pour Équilibré ou Ultra avec bloom actif.
