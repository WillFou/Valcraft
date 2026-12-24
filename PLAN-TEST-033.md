# ValCraft 0.33 · Essais solo

Reprise de la campagne 0.32 en parallèle. Le test du foulard reste à observer et le prochain test du dragon est le renommage 12.13. Le [plan précédent](PLAN-TEST-032.md) reste utile pour les régressions. Utiliser les lanceurs 033.

## 33.1 · Premier essai à la main

Crée un monde Créatif « Essai 33 », graine 42. Pose Terre et Ardoise côte à côte. X range l’outil. Maintiens le clic gauche sur la terre, puis sur l’ardoise. Vérifie le rythme, le mouvement de frappe, les fissures sur la face visée, la jauge sous le viseur, le son et les éclats. Un seul bloc doit rejoindre le stock par bloc détruit.

## 33.2 · Outils

Dans E, onglet Récolte, fabrique une pioche avec 3 ardoises et 1 cèdre, puis une pelle avec 1 ardoise et 2 planches. T change d’outil et X le range. Recommence le test précédent sur chaque matériau. Durées cibles en secondes, hors délai entre deux blocs.

| Matériau | Main | Outil adapté | Durée |
|---|---:|---|---:|
| Terre et prairie | 0,52 | Pelle | 0,16 |
| Sable et neige | 0,36 | Pelle | 0,12 |
| Ardoise et briques | 1,85 | Pioche | 0,32 |
| Minerais | 2,45 | Pioche | 0,48 |
| Glace polaire | 0,72 | Pioche | 0,20 |
| Cèdre et planches | 1,05 | Scie | 0,26 |
| Feuillage | 0,27 | Cisailles | 0,10 |

Une pelle sur la roche et une pioche sur la terre doivent garder le temps à la main. Aucun outil obligatoire.

## 33.3 · Interruptions et protections

Relâche à mi-parcours, change de bloc, change d’outil puis ouvre le menu pendant la frappe. À chaque essai, la progression doit repartir à zéro sans gain. Teste le coffre plein, le coffre vidé, un site protégé et le fond du monde. Contrôle le stock et le journal après chaque essai.

## 33.4 · Zone

Vise une paroi d’ardoise de 3 × 3 à la pioche. Maintiens le clic droit. Une seule zone doit être récoltée, même si tu gardes le bouton enfoncé. Le délai de zone vaut 1,6 fois le délai de la cible équipée. Vérifie que le clic gauche prend toujours un seul bloc à la fois et que le clic droit sans outil pose un bloc.

## 33.5 · Interface

Retour arrière replie la colonne de raccourcis. Échap propose aussi ce réglage et le basculement de la casse en Créatif. Contrôle la mémorisation après relance. En Aventure, la casse reste progressive. Vérifie les touches O et L, le menu d’accueil sans sauvegarde, le singulier de la première interaction du dragon, les coordonnées d’arrivée et le guidage doré en haut de l’écran avec un repère de biome. Le compteur FPS reste indépendant avec F3.

## 33.6 · Régressions

Comparer les profils graphiques en plein jour et sous terre, sur une face verticale, au sol et au plafond. Tester aussi les constructions en plusieurs parties et la récolte répétée. Lancer BUILD-AND-TEST-033.cmd projet fermé pour compiler le Player et exécuter les cinq suites. TIDES vérifie aussi la disponibilité du shader et un changement d’outil. Ces essais Unity restent à faire.
