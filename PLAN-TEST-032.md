# ValCraft 0.32 · Plan de test Windows et LAN

**Statut initial** — Les scénarios Unity et les tests à deux joueurs sont à exécuter. Le relevé `QA-032.txt` isole les vérifications déjà effectuées hors moteur.

## Préparation

1. Extraire `ValCraft-0.32` dans un dossier neuf, par exemple `D:\Unity\ValCraft-0.32`. Utiliser Unity 6000.6.3f1 avec le module Windows, en 64 bits. Conserver les dossiers des versions précédentes.
2. Ajouter le projet dans Unity Hub, ouvrir `Assets/Valcraft.unity` et attendre la fin de l’import. Si les profils manquent, lancer **Valcraft → Configurer URP** hors Play. Noter toute erreur de console.
3. Fermer ce projet dans l’éditeur. Dans le dossier racine, double-cliquer sur **BUILD-AND-TEST-032.cmd**. Pour un emplacement non standard, passer le chemin complet de l’éditeur comme premier argument. Le script appelle la construction Windows puis les cinq suites. Un build existant se teste avec **TEST-032.cmd**. Les deux utilisent cmd et ne demandent aucun changement de stratégie PowerShell.
4. Pour les essais manuels, lancer `Build\Valcraft.exe`, créer un monde Créatif **Essai 42** et un monde Aventure **Récif 42**, tous deux de graine **42**. Prévoir aussi une graine négative et deux tirages aléatoires. Le LAN utilise une sauvegarde indépendante par graine chez l’hôte. Choisir une graine d’essai inutilisée.
5. Conserver les journaux de `Logs`. Pour toute anomalie, indiquer le scénario, la graine, les coordonnées X/Y/Z, le mode de jeu, le rôle LAN, le profil vidéo, la résolution et les étapes exactes. Retirer les adresses et le code LAN avant de partager un journal.

## Suites exécutables dans le Player

| Suite | Contrôles attendus |
| --- | --- |
| WORLDGEN | Génération, départ, mine, îles, biomes, coffres, cache et réouverture des mondes. |
| TRAIL | Villages, sanctuaires, missions, reliques, dragons et refuge conservés. |
| LAN | Format des paquets, restrictions des cellules et échange TCP créatif sur 127.0.0.1. |
| TIDES | Sept graines, départ du ponton, plongée, pêche, coffre, circuit cyclique, porte, ascenseur, trajet coudé, sérialisation, paramètres des profils et captures du Player. |
| COOP | Hôte et transport invité en boucle locale, arrivée, retrait unique, sac, ferme, deux dragons, exploration, balise, pêche, fichier temporaire, relecture des paquets par le récepteur invité. |

La commande de compilation attend `VALCRAFT WINDOWS BUILD 032 PASSED`. Chaque suite doit sortir avec le code 0 et inscrire `VALCRAFT <SUITE> CHECK PASSED`. Vérifier également tous les journaux du dernier dossier de test. Examiner les captures `032-Machines.png` et `032-Epave.png` dans le dossier Build. Un marqueur de succès ne suffit pas à valider l’image ni une vraie session à deux ordinateurs.

## Scénarios manuels

P0 indique un parcours indispensable. Les P1 couvrent les limites et la qualité. Noter pour chaque ligne **OK**, **Échec**, **Bloqué** ou **Non joué** et joindre la preuve utile.

| ID | Manipulation | Résultat attendu |
| --- | --- | --- |
| P0-01 | Ouvrir la scène, jouer, construire le Player et exécuter les cinq suites. | Aucune erreur C# ou shader, menu v0.32, cinq marqueurs de réussite. |
| P0-02 | Créer les deux mondes 42, une graine négative et deux mondes sans graine. Noter les coordonnées des épaves visibles dans F1. | Les deux 42 ont le même relief et les mêmes épaves, les tirages ont des graines propres. Départ sec et libre. |
| P0-03 | En Aventure, rejoindre le ponton avec F1. Sur le quai, regarder vers le large puis F10, Z, Maj. Essayer de traverser le quai au retour. | Embarquement sans fabrication, accélération, sillage si eau avancée, arrêt devant le quai. |
| P0-04 | Lancer avec F12, ferrer trop tôt, laisser passer une touche puis réussir une prise. Troquer avec F1. | Les deux échecs ne rapportent rien. Une prise donne une seule contrepartie et le panier est décrémenté. |
| P0-05 | Choisir une épave dans F1, naviguer au repère. F10, C, clic droit au centre de la coque puis Espace. | Repère et distance cohérents, poisson animé, coffre à Y = 9 contenant notamment un diamant, remontée libre. |
| P0-06 | Explorer les trois épaves. Vider un coffre, laisser le second partiellement plein. F5, fermer et reprendre. | Découvertes conservées. Aucun objet ne réapparaît. Le panier garde ses quantités. |
| P0-07 | En Créatif, F1 → Mécanismes. Poser en ligne levier, engrenage et porte, terminer avec X et activer avec F2. | Voyant, rotation, ouverture et passage. Après extinction la porte bloque la marche. |
| P0-08 | Former une boucle de quatre engrenages et alimenter deux côtés. Couper un levier puis le second, démonter un maillon. | L’autre levier maintient le courant tant qu’un chemin subsiste. La boucle seule ne reste pas alimentée. |
| P0-09 | Poser au moins huit rails, un coude et un embranchement. Monter avec F2, regarder vers la branche, descendre puis essayer une section alimentée. | Virage continu, choix de voie, accélération locale, arrêt au terminus ou par F2. |
| P0-10 | Alimenter un ascenseur. Monter avec F2, passer sur un palier à six blocs, revenir puis redescendre. Essayer de bâtir dans la course. | Le palier est accessible, la plateforme porte le joueur, retour au sol et volume protégé. |
| P0-11 | En Aventure, essayer de poser sans ressources, financer une pièce, tenter de superposer une autre puis démonter. | Une seule dépense sur succès, aucun coût sur refus, une seule restitution. |
| P0-12 | Sauvegarder un circuit alimenté et une voie, quitter complètement, rouvrir dans Mes mondes. | Pièces, alimentation, supports et utilisation rétablis. L’autre monde reste indépendant. |
| P0-13 | Lancer LAN-032.cmd en H/A puis I/A sur deux fenêtres avec 127.0.0.1. Refaire le test sur deux ordinateurs du LAN. | Même graine, statut connecté, deux avatars, sacs et rôles corrects. |
| P0-14 | Avant l’arrivée de l’invité, modifier le terrain, semer et vider un coffre. L’invité rejoint. | Il reçoit les modifications initiales, la culture et le coffre vide, sans duplication. |
| P0-15 | Placer un coffre et y déposer un seul objet, les deux joueurs pressent F2 simultanément. Vérifier avec I. | Une seule unité est récupérée au total. Les deux écrans montrent les mêmes stocks et le même coffre. |
| P0-16 | K avec quatre planches, construction puis destruction d’un coffre vide. Tenter la destruction d’un coffre rempli. | Coût correct, un seul objet récupéré à la destruction, coffre rempli préservé. |
| P0-17 | Un joueur sème avec G et F4, l’autre arrose et récolte avec F4. Tenter une récolte anticipée et deux récoltes simultanées. | Mêmes stades et même sol. Trois produits au total pour une récolte. L’emplacement redevient libre. |
| P0-18 | Attendre l’éclosion, donner trois repas avec J à un seul dragon. H, voler, puis échanger les rôles. | Seul le dragon adulte est montable. Les deux joueurs voient la bonne monture, chacun paie ses repas. |
| P0-19 | Séparer les joueurs, ouvrir M, Tab pour dézoomer. L’invité utilise N, puis F1 et Suppr. | Carte dévoilée en commun, position distante et même repère. La suppression est commune. |
| P0-20 | P sur les deux postes. Embarquer avec B, pêcher avec V, viser la même épave avec F1, plonger avec B puis C. | Les joueurs voient les barques, la récompense de pêche rejoint le bon sac. Le même coffre reflète chaque retrait. |
| P0-21 | F5 chez l’hôte puis F12 des deux côtés. Relancer dans les mêmes rôles avec la même graine et un nouveau code. | Positions, stocks, montures, cultures, terrain, carte et balise restaurés. Aucun fichier de monde solo modifié. |
| P0-22 | Démarrer H/C et I/C, activer F et modifier le terrain. Revenir ensuite en H/A et I/A. | Le LAN créatif est temporaire. L’aventure précédente est intacte. |
| P0-23 | En Ultra puis Ultra+, observer la lisière avec le soleil devant soi et alterner Rayons volumétriques. Descendre dans la mine et plonger. | Éclairage dépendant des ombres, transition de grotte, poussières, caustiques et visibilité sous l’eau. Ni rose, ni noir permanent. |
| P0-24 | Refaire une mission de village, une énigme et l’ouverture du coffre, poser un plan et revenir au refuge. | Les fonctions de la 0.26 restent accessibles en solo. Les touches F1 et F2 ne les détournent pas à distance des machines. |
| P1-01 | Essayer de pêcher loin de l’eau, en vol et en plongée. S’éloigner après le lancer. | Pas de prise indue. Une nouvelle ligne reste possible. |
| P1-02 | Encombrer la case du ponton puis choisir le voyage. Tester aussi le départ face à la terre. | Voyage refusé si la destination est occupée. La barque ne traverse pas la terre. |
| P1-03 | Observer les bancs et récifs autour de chaque coque, parcourir une longue distance puis revenir. | Pas de duplication visible des bancs, des coques ou des coffres. |
| P1-04 | Poser une porte sur soi, un ascenseur sous plafond et une voie sur un potager. Tenter de casser le support au maillet ou à la main. | Implantations invalides refusées. Support préservé tant que la pièce existe. |
| P1-05 | Poser 128 pièces, essayer une 129e, démonter puis réessayer. | Limite respectée, le démontage libère une place. |
| P1-06 | Invité avec mauvais code, mauvais mode ou mauvaise graine, puis avec les bonnes valeurs. | Les mauvais paramètres ne donnent pas accès à la partie. Le bon invité rejoint l’hôte en attente. |
| P1-07 | Couper la connexion pendant une action, poursuivre chez l’hôte, sauvegarder et relancer les deux Players. | L’invité cesse de modifier le monde. L’état enregistré par l’hôte est repris. |
| P1-08 | Ouvrir deux hôtes locaux sur la même graine. | Le second ne peut pas écraser le fichier du premier. Après fermeture, une relance normale reste possible. |
| P1-09 | Tester 1 280 × 720, 1 920 × 1 080 et 3 440 × 1 440. Examiner F1, le sac, la carte, le menu graphique et le HUD en vol. | Aucun bouton hors écran, texte lisible, viseur centré et zones cliquables alignées. |
| P1-10 | Comparer les quatre profils dans le même monde, à heure et météo proches. Désactiver eau, vent, reflets, ambiance puis rayons séparément. | Les options agissent indépendamment. Classique coupe le volume, Ultra+ utilise la réfraction quand les prérequis sont actifs. |
| P1-11 | Alterner ponton, épave, mine, forêt et village pendant 20 minutes. Observer F3 et le Profiler. | Noter les temps de trame, mémoire et secteurs. Examiner toute croissance persistante ou chute répétable. |
| P1-12 | Jouer en solo, ouvrir F1 pendant une navigation, poser une voie, changer de monde et revenir plusieurs fois. | Aucune barque fantôme, pièce dupliquée, ligne bloquée ou interface figée. |

## Mesures graphiques

Sur le moniteur 3 440 × 1 440, commencer en Ultra. Désactiver VSync et la limite de FPS pour mesurer, puis restaurer les préférences. Attendre la fin du chargement des secteurs. Pour chaque scène, observer 60 secondes sans changer la vue. Utiliser le Profiler si disponible et conserver les captures. Les chiffres ci-dessous restent à mesurer.

| Scène | Profil | Rayons | FPS moyens | Trame maximale en ms | Mémoire | Observation |
| --- | --- | --- | --- | --- | --- | --- |
| Quai, soleil de face | Ultra | Non | | | | |
| Même quai | Ultra | Oui | | | | |
| Même quai | Ultra+ | Oui | | | | |
| Épave, fond et surface | Ultra+ | Oui | | | | |
| Mine puis sortie | Ultra | Oui | | | | |
| Forêt par temps de pluie | Équilibré | Non | | | | |
| Vol en duo | Ultra | Oui | | | | |

## Reproduire les contrôles hors moteur

Depuis la racine du projet, avec Python 3, puis avec g++ ou clang++ pour les deux modèles.

    python VERIFY-032.py
    python CHECK-TIDES-032.py
    python CHECK-MAZES-026.py

En donnant le chemin du ZIP 0.26 en argument de `VERIFY-032.py`, on active deux contrôles supplémentaires de conservation des fichiers, des métadonnées et des packages. Les modèles transposent certaines méthodes en C++17. Le bruit marin utilise des valeurs synthétiques. Le réseau TCP, les API Unity, la physique en jeu et le GPU demandent les essais du Player.
