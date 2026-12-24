# ValCraft 0.12 G2 — météo, immersion et profilage

Base : archive `ValCraft-0.12-G1-graphismes.zip`, sans changement de version Unity (6000.6.3f1) ni URP (17.6.0). La migration URP précédente a été essayée par l'utilisateur ; la validation de G1 n'a pas été confirmée. G2 est une version candidate, pas une livraison compilée. Les sauvegardes, règles de jeu, recettes, dragons et générateur de mondes sont inchangés.

## Essai immédiat

1. Décompresser dans un dossier indépendant, par exemple `D:\Unity\ValCraft-G2`. Ne pas remplacer les dossiers URP/G1. Faire une copie des mondes : le jeu conserve son identifiant et partage les sauvegardes et préférences dans `%USERPROFILE%\AppData\LocalLow\Valcraft\Valcraft` / PlayerPrefs.
2. Ouvrir dans Unity 6000.6.3f1. Attendre la compilation et la configuration des profils URP. En cas de profils absents : **Valcraft > Configurer URP**.
3. Dans `Assets/Valcraft.unity`, lancer Play. Dans Graphismes, sélectionner Équilibré ou Ultra et choisir **Météo : PLUIE** ou **ORAGE**, puis entrer dans le monde. En jeu, F7 parcourt AUTO → NON → PLUIE → ORAGE → NEIGE → SABLE → CENDRES → AUTO. F3 active les mesures.
4. Comparer au bord de l'eau, puis rentrer sous un toit ou dans la mine. Observer les transitions (quelques secondes), le son, les nuages, les gouttes et la brume. La pluie utilise des anneaux stylisés sur l'eau avancée, pas de simulation hydrodynamique.

## Météo

| Région | Événements automatiques |
| --- | --- |
| Vallée / forêt enchantée | Pluie ou orage |
| Désert | Vent de sable |
| Volcan | Cendres |
| Région glacée | Neige |
| Tropiques | Pluie, orages plus fréquents |

Le modèle de climat est déterministe pour la graine, le biome et le temps de jeu de la session. Première fenêtre météo après environ 28 secondes de jeu dans un profil amélioré avec AUTO ; fenêtres de 120 s, temps clair et événements alternés, certains cycles restent clairs. Le temps météo s'arrête hors du jeu et se réinitialise au changement de monde. Aucun nouveau champ de sauvegarde. La préférence météo est enregistrée séparément dans PlayerPrefs, y compris les modes de démonstration ; revenir à AUTO pour le fonctionnement normal.

- Transitions progressives du ciel, de l'éclairage extérieur et du brouillard. Éclairage des cristaux et lanternes conservé. Pas d'accumulation de neige ni de terrain mouillé persistant.
- Pluie et neige procédurales, tempêtes de sable et cendres ; système local plafonné à 450 particules en Équilibré, 800 en Ultra, et à 32 tentatives d'émission par image. Les particules G1 d'ambiance sont suspendues pendant les événements actifs. Le bouton Ambiance dans Graphismes règle les particules G1, indépendamment de Météo.
- La hauteur du bloc supérieur et le chargement du secteur sont vérifiés avant émission ; aucun raycast par goutte. La précipitation locale est coupée sous un toit, en grotte, en plongée, en pause, dans les menus et au changement de monde. Le calcul de trajectoire est une approximation à deux colonnes : ce n'est pas une collision physique complète, et la pluie extérieure n'est pas visible à travers une fenêtre quand la caméra est à l'abri.
- Pluie sonore synthétisée localement, atténuée sous abri. Vent plus fort pendant certains événements, diminution des chants d'oiseaux. L'orage a un grondement doux et une lueur diffuse lointaine peu fréquente, sans flash blanc plein écran, sans éclair géométrique ni dégâts. Le réglage audio **AMBIANCE COUPÉE** coupe également les sons météo.
- Classique ou Météo NON désactive l'effet. Le mode Classique conserve le rendu G1 de référence ; les modifications des shaders partagés et du maillage restent à vérifier visuellement.

## Performances

Le F3 étendu affiche FPS moyens sur 0,5 s, durée moyenne, plus longue image de cette fenêtre, secteurs actifs/en attente, dernière durée et pic de reconstruction de maillage depuis le chargement du monde. Les temps sont mesurés côté CPU en temps réel ; il ne s'agit pas de temps GPU ni de percentiles. Le Profiler Unity peut isoler `Valcraft.Chunks.Stream`, `Valcraft.Chunks.Refresh`, `Valcraft.Chunks.Bake`, `Valcraft.Chunks.BakeLight` en Editor ou Development Build.

Le calcul de lumière locale garde la formule historique, les couleurs, l'ordre des sources et les rayons de 5 / sqrt(18) blocs. Un index réutilisable en bandes de 8 blocs de hauteur évite les paires sommet/source dont l'écart vertical garantit une contribution nulle, lorsqu'il existe plus de 8 sources. Pour 1 à 8 sources, la boucle historique est conservée ; sans source, UV1 est rempli explicitement de zéros. Le chargement des secteurs, leur rayon, les priorités et les collisions ne sont pas modifiés. Le gain réel CPU et le coût de la météo doivent être mesurés dans Unity.

## Qualification

Construire pour Windows via **Valcraft > Construire pour Windows**, puis lancer dans PowerShell :

```powershell
powershell -NoProfile -File .\TEST-WEATHER.ps1
powershell -NoProfile -File .\TEST-GRAPHICS.ps1
powershell -NoProfile -File .\TEST-URP.ps1
```

La nouvelle recette `-valcraftWeatherCheck` contrôle le modèle météo, les réglages, les transitions, le matériau, le nombre de particules, la suppression sous abri, en pause et en Classique, les compteurs de secteurs, ainsi que l'égalité exacte du calcul indexé et de la boucle historique pour 5 000 positions (sources chaudes et froides, limites de bandes). Elle capture les cinq événements dans `Build/Weather-check`, journal dans `Logs/G2-Weather-*.log`. Les suites historiques conservent leurs assertions et désactivent la météo par défaut ; elles peuvent être relancées en Classique, Équilibré ou Ultra. Les tests ne valident pas la qualité esthétique ou audio.

À vérifier manuellement : visibilité des particules, transitions et ambiance sonore, passage sous un toit, vol sur un dragon, pluie sur le lac, passage entre profils, interface ultrawide. Comparer FPS et temps de maillage aux mêmes positions/résolution, limite FPS illimitée et VSync désactivée. Ne pas conclure sur un gain à partir des comparaisons de candidats hors Unity.

## Statut et limites

Les sources et le ZIP ont été contrôlés hors Unity ; `QA-G2.txt` indique les résultats et le périmètre des vérifications. Le script de vérification hors Unity reproduit les algorithmes mathématiques, ce n'est ni une compilation C# ni l'exécution des tests Unity. Aucun exécutable, cache ou package Unity téléchargé n'est inclus. Pas de SSAO écran, de véritables reflets, de multijoueur, ni de nouvelles mécaniques de gameplay dans ce lot. Priorité suivante suggérée : exploration (ruines, coffres et objectifs), après qualification de G1/G2.
