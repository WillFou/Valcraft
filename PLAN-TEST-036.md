# ValCraft 0.36.3 · Créatif illimité

[Plan interactif, 115 essais](ValCraft-0.36.3-Plan-de-tests.html) · [Atlas comparatif](ValCraft-0.36-Atlas.html) · [Vérifications du Créatif](QA-0363.txt)

## Vérifier le Créatif

Ouvre la même sauvegarde et appuie sur **I**. Choisis directement un nid de dragon puis pose-le plusieurs fois. Vérifie que le ballon répond à **B** sans fabrication. Le raccourci **Créatif** mène aux fiches CR01 à CR05.

## Vérifier la barre de dix cases

Ouvre ta sauvegarde de la série 0.36. Dans le profil Compacte, compte les dix cases sans outil, puis équipe le ballon et déploie-le. Les bords de la barre et les blocs restent fixes. L’icône du ballon est en haut à droite. Les fiches du groupe Barre de dix cases couvrent les trois profils, les raccourcis et les deux modes réseau.

## Essai en solo

Le renommage d’Azur (12.13) et le foulard rouge (12.12) ont été validés. Pour D01, note le prénom, le stade et la complicité. Garde le foulard équipé, sauvegarde avec F5 et attends la confirmation. Quitte et rouvre le même monde dans la 0.36.3. Vérifie les quatre éléments avec J et sur le dragon.

**Version et monde**

Extrais le ZIP dans un nouveau dossier et ouvre le projet avec Unity 6000.6.3f1 sous Windows 64 bits. Choisis Assets/Valcraft.unity, puis Play. Vérifie v0.36.3 au menu. Tu peux reprendre directement ta partie. Pour les seuls tests de relief qui le demandent, utilise la graine 29 en Créatif.

**Si Azur est absent**

Si tu veux recommencer le parcours du dragon dans une nouvelle partie, crée « Essai 036 » en Créatif, graine 42. Appuie sur F pour voler, puis J → Me guider vers le nid. Vise l’œuf turquoise de près, clic droit, puis attends 20 secondes en jeu, menus fermés. Le renommage est possible dès l’éclosion.

**Pour les essais suivants**

Pour obtenir un adulte, donne trois repas via J, avec 10 secondes de jeu entre les repas. Dans I, prends la houe. En Créatif, la nourriture est déjà disponible. Avec G, choisis le blé puis sème au clic droit sur une prairie. Une récolte mûre fournit trois portions. Pour le foulard, atteins 20 points avec les soins, les repas ou le vol. Deux caresses espacées de 18 secondes et trois repas suffisent pour Azur.

## Essais de terrain

### GV01 · Découvrir la vallée de départ

Crée « Vallée 29 » en Créatif avec la graine 29. Regarde autour de toi puis ouvre M et vérifie la graine.

Terrain sec et dégagé. Un massif est présent au nord et un bois à l’est. La visibilité des crêtes dépend de la distance d’affichage et de la météo.

Observe le relief au sol avant de voler.

### GV02 · Gagner la prairie à pied

Depuis le départ, ouvre M puis appuie sur G. Suis le repère « Grande prairie ». Pars vers l’ouest en longeant la mine par le sud, puis tourne vers le nord-ouest.

Le trajet reste sec et continu. Le repère arrive au centre de la prairie. Aucune téléportation.

Le bouton Prairie [G] de la carte remplit la même fonction. En cas de détour, R te ramène au départ.

### GV03 · Construire sur 64 × 64 blocs

Ouvre M au centre de la prairie. Pour la graine 29, le centre se trouve en X −33, Z 110. Pose quatre blocs aux coins, X −65 ou −2 et Z 78 ou 141.

Les quatre supports sont sur le même niveau. Aucun arbre, trou, coffre, île flottante ou bâtiment ne traverse la surface réservée.

La prairie reste modifiable. Une touffe décorative ne bloque pas la construction.

### GV04 · Pêcher à portée de marche

Reviens avec R. Ouvre M, choisis Étang [E] et suis le repère. À la rive nord, arrête-toi face au sud, sans voler. Lance avec F12 et appuie de nouveau quand le poisson mord.

Le repère reste à sec. La ligne atteint l’eau sans barque et le poisson est ajouté si tu ferres à temps.

Avec la graine 29, la berge est en X 166, Z −11. F12 est réservé à la sortie en réseau.

### GV05 · Explorer le massif et les rivières

Repars du départ. Prends de la hauteur avec F et Espace. Parcours au moins 600 blocs en suivant une vallée. Fais un essai à pied sur une berge.

Les plaines et vallées se distinguent des collines. Les cours d’eau possèdent des berges et les grands lacs sont espacés.

Note les coordonnées de toute marche abrupte, zone trop vide ou rupture de terrain anormale.

### GV06 · Comparer deux autres graines

Crée deux mondes de test séparés, graines 42 et 37. Regarde au-delà du premier village et des premiers 250 blocs. Agrandis M avec Tab après exploration.

La prairie et la pêche restent accessibles. Le relief et la position des lacs changent. La graine 42 est la plus sèche et la 37 la plus humide des 50 essais hors Unity.

Les proportions de surface varient selon la graine. Compare avec les cartes indicatives de l’atlas 0.36.

### GV07 · Retrouver les étapes du voyage

Dans la graine 29, vérifie les accès au village et au sanctuaire avec Tab. Utilise F1 pour rejoindre le ponton, puis essaie le départ en barque. Vérifie une arrivée de biome via M.

La route, les entrées, la zone d’arrivée et le ponton sont secs et dégagés. La barque peut partir.

Le voyage rapide vers un biome se débloque après sa découverte.

### GV08 · Retrouver sa construction

Dans Vallée 29, ajoute une petite construction près du centre. Sauvegarde avec F5 et rouvre ce monde depuis le menu. Choisis à nouveau Prairie [G] sur la carte.

La construction est intacte et le repère reste au même endroit. Un second monde utilisant 29 conserve son terrain vierge.

Le parcours reprend ensuite le renommage en 12.13, puis le foulard en 12.12. Prépare un nouveau dragon dans la version 0.36.

## Contrôles complémentaires

- Ouvre le [plan interactif](ValCraft-0.36-Plan-de-tests.html) pour les 90 autres essais adaptés à la génération actuelle. Utilise le bilan pour retrouver les essais restants.
- Pour vérifier la coopération, ouvre [LAN-036.md](LAN-036.md). Compare la position des blocs sur la prairie avec la même graine sur les deux postes. Les raccourcis G et E de la carte sont réservés au solo.
- Ferme le projet dans Unity puis lance `BUILD-AND-TEST-036.cmd` depuis la racine pour compiler et exécuter les cinq suites. Si le Player existe déjà, lance `TEST-036.cmd`. Les lignes LOWLANDS du journal WORLDGEN contiennent les mesures du moteur.
- Pour reproduire les calculs .NET, consulte [QA-036.txt](QA-036.txt). Les chiffres hors Unity restent indicatifs.
