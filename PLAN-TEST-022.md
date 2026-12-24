# Plan de test ValCraft 0.22 — WORLDGEN-001

Statut : contrôles statiques effectués ; tous les tests Unity/Windows ci-dessous restent à exécuter. Utiliser des mondes 0.22 neufs.

## Installation et automation

1. Extraire dans un nouveau dossier, par exemple D:\Unity\Valcraft 0.22, ouvrir le dossier contenant Assets/Packages/ProjectSettings dans Unity Hub 6000.6.3f1.
2. Attendre la fin de l'import. Valcraft > Configurer URP, si demandé. Console : aucune erreur C# ou shader. Ouvrir Assets/Valcraft.unity, Play.
3. Valcraft > Construire pour Windows. Les scripts attendent Build\Valcraft.exe.
4. Dans PowerShell 5.1, depuis la racine du projet, après avoir contrôlé les scripts fournis, exécuter :

    powershell -NoProfile -ExecutionPolicy Bypass -File .\TEST-WORLDGEN.ps1
    powershell -NoProfile -ExecutionPolicy Bypass -File .\TEST-LAN.ps1
    powershell -NoProfile -ExecutionPolicy Bypass -File .\TEST-ULTRAPLUS.ps1
    powershell -NoProfile -ExecutionPolicy Bypass -File .\TEST-FARM.ps1

Bypass s'applique uniquement au processus enfant : ne change pas la stratégie globale Windows. Si une stratégie de groupe impose la signature, utiliser le Player directement avec les arguments du script ou demander une procédure approuvée. Le script Worldgen attend la sortie 0 et VALCRAFT WORLDGEN CHECK PASSED ; le délai est 1200 s. Logs dans Logs. Les anciens tests sont conservés à titre d'historique ; certains contiennent des coordonnées de la vallée précédente et des hypothèses de migration désormais périmées (notamment le scénario général TEST-URP et les variantes graphiques qui le déclenchent). Ne pas les utiliser comme preuve de qualification 0.22 sans adapter leurs fixtures. Les suites ciblées sont utiles pour déceler des régressions mais non préqualifiées.

## Recette fonctionnelle

| ID | Action | Attendu |
|---|---|---|
| WG01 | Créer A et B sans graine | Deux valeurs différentes, reliefs et repères différents, deux sauvegardes |
| WG02 | Créer C et D avec 42 | Même spawn, relief, rivières, îles, sanctuaires ; blocs ajoutés dans C absents de D |
| WG03 | -42, -2147483648, 2147483647 puis 0 et hors plage | Trois valeurs valides ; erreur explicite pour les deux invalides |
| WG04 | Aventure neuve, marcher et sauter dans la clairière, R | Pas de chute initiale, eau ni obstacle ; retour au départ ; bois disponible |
| WG05 | M, zoom et repère ; traverser x=0, x=192, z=192 | Pas de rupture de terrain ni ancienne ligne centrale ; carte cohérente |
| WG06 | Suivre lac et rivière, nager, sortir de l'eau | Eau seulement dans les colonnes humides, nage et filtre cohérents, plages accessibles |
| WG07 | K → mine, avancer jusqu'aux gemmes | Entrée sèche, sol et dégagement ; quatre minéraux présents |
| WG08 | Prospecter des reliefs éloignés | Grottes naturelles et filons visibles, sans faces manquantes ni chute à travers la roche |
| WG09 | Voler sous et au-dessus de plusieurs îles | Dessous et flancs visibles, séparation du terrain, variété de formes |
| WG10 | J → guide ; atteindre le nid, prendre l'œuf, éclore et monter | Position correcte pour la graine, cycle dragon fonctionnel |
| WG11 | K → chaque sanctuaire ; apporter une gemme | Gardien au bon endroit, pouvoir et progression conservés |
| WG12 | Explorer désert, volcan, neige, forêt et tropiques | Surfaces et ressources cohérentes, carnet/quête mis à jour, voyage sûr |
| WG13 | Ouvrir les trois coffres de quête, vérifier les indices | Découverte comptée une seule fois ; butin récupérable |
| WG14 | Trouver une ruine naturelle, ouvrir et vider son coffre, détruire | Butin déterministe ; coffre stocké protégé ; vide ou détruit après rechargement |
| WG15 | L : suivre, découvrir et collecter les expéditions présentes | Sites référencés, accès, sceaux uniques |
| WG16 | Explorer formations et faune, F8 | Formation supportée, faune visible, activation/désactivation |
| WG17 | Construire à la frontière de secteur, poser mobilier orienté, cultures | Blocs/rotation/cultures corrects et persistants |
| WG18 | Modifier terrain, voler plus de 700 secteurs (ou test auto), revenir | Deltas conservés ; pas de réapparition de blocs démolis |
| WG19 | F5, quitter et relancer, Continuer | Même graine, position, carte, stock, dragons, ferme, quêtes et modifications |
| WG20 | Vérifier les fichiers historiques avant/après | Anciens mondes non listés, non modifiés, non supprimés |
| WG21 | Tester les bords aux coordonnées -928 et 1119, hauteur 159 | Limite correcte, sans index hors tableau |
| WG22 | F3 en Classic/Balanced/Ultra/Ultra+ ; marcher, voler et changer de monde | Mesurer FPS, temps de génération/maillage, RAM, secteurs ; pas de fuite ni trou durable |
| WG23 | Vérifier éclairage intérieur, ombres, reflets, ciel, nuages, météo | Pas de rose shader ni artefacts majeurs ; eau locale compatible URP |
| WG24 | Atelier, outils, plans, ferme, refuge, lien dragon, quêtes | Fonctionnalités cumulatives jouables ; relever chaque régression |
| WG25 | Coop LAN 2 builds 0.22 : pose/casse croisées, avance rapide | Même terrain initial (graine 22021), avatars, modifications autoritaires synchronisées, pas de sauvegarde solo |
| WG26 | Invité version 0.21 / mauvais code | Connexion refusée, aucune modification du monde hôte |

Graines suggérées : 42, 43, 22021, 20261216, -42, 1, -1. Capturer M (carte), départ, grottes, îles, grotte éclairée et F3, avec la graine et le niveau graphique. Les variations de la première clairière seule ne suffisent pas à juger la diversité globale.

## Diagnostics

P0 : erreur compilation, crash, spawn impossible, perte d'édition ou désynchronisation LAN. P1 : grotte invisible, eau incohérente, accès impossible à un repère, génération bloquante ou ralentissement très marqué. P2 : aspect, densité, variété, équilibre. Fournir Player.log / Logs, graine, X/Y/Z, scénario et capture. Aucun seuil FPS fixé avant mesure comparative sur RTX 5070 Ti et Ryzen 5 7500F.

VERIFY-022.py exécute uniquement un audit statique et un modèle numérique indépendant. Il ne remplace ni compilation Unity, ni tests C#, ni rendu, ni connexion réseau réelle.
