# ValCraft 0.12 — candidat URP

**Statut : modification des sources terminée, vérification statique uniquement.**
Ce projet n'a pas été importé, compilé, construit ou exécuté dans Unity. Aucun résultat de test graphique ou de performances n'est revendiqué. La version d'origine reste intacte.

## Ouvrir le candidat

1. Décompresser l'archive dans un dossier indépendant, par exemple `D:\Unity\ValCraft-URP`. Ne pas remplacer le projet original.
2. Dans Unity Hub, choisir Ajouter > Ajouter un projet depuis le disque, puis sélectionner le dossier contenant `Assets`, `Packages` et `ProjectSettings`.
3. Ouvrir avec **Unity 6000.6.3f1**, la version d'origine. Le Package Manager résoudra URP 17.6.0 (version du package de la branche Unity 6000.6) et mettra à jour `packages-lock.json`. Une connexion peut être nécessaire au premier import.
4. Attendre la fin de l'import. Un script Editor configure automatiquement le pipeline et crée `Assets/ValcraftRendering/ValcraftURP.asset` et `ValcraftRenderer.asset`. Il utilise la fabrique native Unity plutôt que des références YAML non validées. La configuration initiale peut déclencher une nouvelle importation. Si nécessaire, lancer **Valcraft > Configurer URP** manuellement.
5. Vérifier la Console, le message `Valcraft URP configured` et Project Settings > Graphics : `ValcraftURP` doit être le pipeline par défaut. Dans le Renderer, la feature `Valcraft interface` doit être active. Aucun override Quality incompatible ne doit être présent.
6. Ouvrir `Assets/Valcraft.unity` et lancer Play. Ne pas charger une sauvegarde importante sans copie de sécurité : le nom de produit, le dossier de données et le format des sauvegardes sont inchangés.

## Travaux effectués

- Dépendance `com.unity.render-pipelines.universal` 17.6.0. Pas de changement de version de l'éditeur, de mode d'entrée, d'espace colorimétrique (Gamma), de nom de produit ni de format de données.
- Migration des six shaders personnalisés `Valley`, `Creature`, `Dawn`, `Lake`, `Overlay`, `WorkGuide` vers HLSL et les conventions URP. Ajout du shader `Focus` pour remplacer la dépendance au shader Sprites/Default, et d'un include partagé pour la génération des ombres. Les équations de couleur, de brume, d'éclairage souterrain, d'eau, de ciel et de lueur sont conservées ; les ombres sont maintenant calculées via URP.
- Configuration URP Forward, HDR désactivé, MSAA 2x, distance d'ombres 75 unités, deux cascades et atlas d'ombres 2048. Ombres douces et biais initiaux conservés comme intention ; l'algorithme URP peut produire un rendu différent.
- Remplacement du callback Built-in Camera.onPostRender et de GL.QUADS par une passe raster RenderGraph après les transparences. L'interface conserve ses fonctions de composition, coordonnées, couleurs, TextGenerator, textures, ordre des éléments et gestion des clics. Un mesh dynamique et ses sous-maillages sont réutilisés ; l'atlas dynamique des caractères est pris en compte.
- Remplacement des 19 appels `eye.Render()` par une demande de rendu URP synchrone avec la RenderTexture d'origine. Les assertions fonctionnelles existantes n'ont pas été réduites ni supprimées. Les captures restent dans `Build`.
- Préparation automatique des assets via un script Editor et contrôle avant construction. Menu Windows d'origine conservé.
- Les sources et métadonnées existantes, le README, les paramètres de projet et le branding sont inclus. Les dossiers générés (`Library`, `Build`, `Logs`, `UserSettings`, projets IDE) sont volontairement exclus : ils seraient obsolètes et doivent être reconstruits. Les anciennes captures et anciens exécutables restent dans l'archive d'origine.

## Recette sur Windows

Avant la recette, faire une copie des sauvegardes dans `%USERPROFILE%\AppData\LocalLow\Valcraft\Valcraft` et fermer toute instance de ValCraft. Le test d'origine utilise `check.json` et plusieurs mondes de test ; il n'est pas un substitut à une sauvegarde de sécurité.

1. Tester en Play le menu principal : textes, logos, hover, boutons, passage créatif/aventure et création d'un monde de test.
2. Vérifier le terrain (feuillages, découpe alpha, ombres), le ciel de jour et de nuit, l'eau, la mine et les lanternes, les créatures et les contours de sélection.
3. Tester la navigation, la carte, l'inventaire, les outils, l'agriculture et les dragons ; vérifier notamment le rendu de l'interface en 1280x720 et dans la résolution ultrawide habituelle. Les risques prioritaires sont l'orientation verticale du HUD et des captures, les glyphes, la transparence et les ombres.
4. Construire via **Valcraft > Construire pour Windows**. Depuis PowerShell dans le projet, exécuter `powershell -NoProfile -File .\TEST-URP.ps1` si votre politique d'exécution l'autorise, ou utiliser directement :

```powershell
New-Item -ItemType Directory -Path .\Logs -Force | Out-Null
$log = Join-Path (Get-Location) 'Logs\URP-check.log'
$p = Start-Process -FilePath .\Build\Valcraft.exe -ArgumentList "-valcraftCheck -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile `"$log`"" -PassThru -Wait
$p.ExitCode
Select-String -Path $log -Pattern 'VALCRAFT CHECK PASSED','Error','Exception'
```

5. Comparer les captures produites à celles de la version Built-in avec le même monde et le même point de vue. Comparer FPS et temps de rendu CPU/GPU dans le Profiler. Aucun seuil de luminosité du test existant n'a été relâché.
6. En cas d'échec, transmettre les premières erreurs complètes de la Console ou le journal de build / test. Ne pas considérer le candidat comme validé avant l'import, la compilation, les tests et la comparaison visuelle.

## Références techniques utilisées

- Package URP Unity 6000.6 : https://github.com/Unity-Technologies/Graphics/blob/6000.6/staging/Packages/com.unity.render-pipelines.universal/package.json
- Fabrique et options URP : https://github.com/Unity-Technologies/Graphics/blob/6000.6/staging/Packages/com.unity.render-pipelines.universal/Runtime/Data/UniversalRenderPipelineAsset.cs
- API de rendu synchrone : https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/rendering/renderpipeline/submitrenderrequest

## Vérification statique effectuée

- 15 fichiers originaux modifiés ; 101 fichiers originaux des dossiers Assets, Packages, ProjectSettings et Branding conservés octet pour octet ; aucun fichier de ces dossiers supprimé.
- Métadonnées d’origine et version de l’éditeur inchangées.
- 19 appels explicites au rendu de la caméra remplacés par 19 appels à RenderPreview ; assertions Require des fichiers de test modifiés inchangées.
- Présence des métadonnées des nouveaux scripts/shaders, absence des anciennes API de rendu recherchées et contrôle élémentaire des délimiteurs C#/HLSL.
- Intégrité ZIP vérifiée. Ces contrôles ne constituent pas une compilation.

## Limites

Unity et son compilateur de shaders ne sont pas disponibles dans l'environnement de préparation. La résolution effective du package, la génération des assets Editor, la compilation C#/HLSL, l'orientation de l'interface et les performances GPU doivent être vérifiées sur le poste Windows. Il s'agit d'un candidat de migration, pas d'un build exécutable ni d'une livraison qualifiée.
