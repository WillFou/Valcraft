# ValCraft 0.36.3 · Plan de tests

**Renommage et foulard validés · Reprise au D01**

Vérifie la sauvegarde d’Azur dans ta partie existante. CR01 à CR05 couvrent le catalogue, les outils et le stock illimité en Créatif.

## Parcours

| Groupe | Première fiche | Nombre |
| --- | --- | ---: |
| Reprise avec Azur | 12.13 | 8 |
| Créatif illimité | CR01 | 5 |
| Barre de dix cases | B01 | 8 |
| Les Grandes Vallées | GV01 | 8 |
| Casse par coups | C01 | 15 |
| Interface et mondes | I01 | 8 |
| Lumière et horizon | G01 | 7 |
| Le lac des aurores | N01 | 7 |
| Mer et pêche | 32-P0-03 | 7 |
| Machines et construction | 32-P0-07 | 9 |
| Villages, refuge et vie du monde | V01 | 13 |
| Unity et Windows | URP01 | 5 |
| Coopération LAN | L00 | 15 |

## Où nous en étions

- **1 à 5 · Démarrage et déplacement** — Compilation, menu, monde Créatif et déplacements parcourus en 0.32. La compilation Windows de la 0.36.3 reste à valider.
- **6 à 9 · Blocs, sac et lumière** — Casse trop uniforme, sac peu clair et grottes trop lumineuses sans lanterne. La lanterne éclairait bien. Rejouer les cas C, I et G.
- **10.1 à 10.6 · Carte** — Repère jaune placé puis effacé. Sa position gênait le centre de la vue. Contrôler sa lisibilité en déplacement.
- **11.1 à 11.13 · Biomes et voyages** — Parcours déjà effectué. Comparer les graines, le guidage et les points d’arrivée. La fluidité était bonne, le rendu Ultra et Ultra+ restait décevant.
- **12.1 à 12.11 · Azur** — Dans « Essai 42 », graine 42, en Créatif et Ultra+, Azur était adulte et Champion. Tu avais relevé 40/100 de complicité et 556 m de vol. Dernier essai validé, la caresse en 12.11 avec le message « Azur se blottit contre toi ».
- **12.12 · Foulard rouge** — Le foulard rouge a été confirmé pendant la séance du 19 décembre. Vérifier sa persistance en D01.
- **12.13 · Renommage** — Renommage confirmé en 0.36.1. Garde son nouveau prénom pour contrôler la sauvegarde en D01.
- **V03–V04 · Boisclair** — La Feuille d’or ne se voyait pas parmi les objets du coffre. Vérifier la progression dans Tab après avoir ouvert le coffre nord.
- **V11–V12 · Dragon légendaire** — L’offrande du diamant était grisée. Blizzard restait à entraîner. Vérifier séparément le statut Champion des deux hybrides et la position de leurs nids.
- **B01 et B08 · Barre en mode Compacte** — Sur les captures de la 0.36.1, cinq blocs sont visibles. Équiper le ballon ajoute une sixième icône et déplace les blocs. Refaire le test en 0.36.3.
- **URP01 · Premier import** — L’indication « Intégré » dans le Hub a été signalée en 0.36.1, puis le point a été clos. URP01 reste disponible pour chaque nouvel import.
- **CR01–CR05 · Mode Créatif** — La limite des douze premiers matériaux a été signalée. Vérifier le catalogue complet et les ressources illimitées dans une ancienne partie et dans un nouveau monde.

## Préparation

### Reprendre une partie

Dans ton ancienne partie, appuie sur F5 et attends « Partie sauvegardée ». Ouvre la 0.36.3 avec Unity 6000.6.3f1 sous Windows, puis Assets/Valcraft.unity et Play. Choisis la même sauvegarde dans Mes mondes. Le dossier Mondes-036 est commun à toute la série 0.36.

### Choisir en Créatif

I ouvre un catalogue de 49 objets et 16 outils. Clique pour prendre en main. La molette parcourt les ressources. T change d’outil et X le range. Les cinq poissons sont dans F1.

### Si le Hub indique « Intégré »

Laisse Unity terminer l’import et la compilation. Hors mode Play, ouvre Edit → Project Settings → Graphics. Le champ Default Render Pipeline doit indiquer ValcraftURP. S’il est vide, utilise Valcraft → Configurer URP, puis vérifie la Console et la fiche URP01.

### Retrouver Azur

À pied, ouvre U et sélectionne Aurore. Choisis « Choisir ce dragon » si besoin, puis ouvre J. Si le dragon a déjà reçu un prénom, note-le avant l’essai.

### Si l’œuf manque

Dans une partie Créatif de test, F permet de voler. Utilise J → Me guider vers le nid, approche-toi de l’œuf et fais un clic droit. Laisse passer 20 secondes en jeu, menus fermés. Dès l’éclosion, J permet de renommer le dragon. La graine 42 est facultative.

### Atteindre 20 points de complicité

Pour Azur, trois caresses donnent 21 points en partant de zéro. Attends 18 secondes de jeu entre deux soins. Pour les essais de vol, donne trois repas dans J et laisse passer les 10 secondes de digestion entre les repas. Les trois repas et deux caresses suffisent aussi pour débloquer le foulard.

### Tester la barre

À pied, commence en Compacte sans maintenir Alt. Compte dix cases. Utilise B pour déployer ou ranger le ballon, X pour ranger l’outil et Retour arrière pour changer de profil. La molette vers le bas avance, vers le haut elle recule.

### Choisir un monde de test

Réserve les manipulations de coffres et de nids à un monde d’essai si tu veux garder ta partie principale intacte. Pour les Grandes Vallées, utilise une nouvelle partie Créatif de graine 29. En solo F12 sert à pêcher. En réseau F12 quitte la session.

### Noter un problème

Pour chaque essai, note ce que tu observes, avec le mode, la graine et les coordonnées si elles sont utiles. « À revoir » convient si tu vois mal le résultat. « Bloqué » signale un prérequis manquant. Les tests hors Unity ne donnent pas de verdict en jeu.

## Repères de casse en solo

| Matériau | Main | Outil | Coups avec outil |
| --- | ---: | --- | ---: |
| Terre, prairie, sable, neige | 2 | Pelle | 1 |
| Feuillage, laine, treillis | 2 | Cisailles | 1 |
| Glace et givre | 3 | Pioche | 1 |
| Cèdre, planches, coffre vide | 4 | Scie | 2 |
| Ardoise, briques, pierre solaire | 6 | Pioche | 2 |
| Gemmes et magma | 8 | Pioche | 3 |

Le clic gauche donne un coup sur un bloc. Sur une zone compatible, le clic droit demande un coup supplémentaire avec l’outil adapté.

## Noter chaque résultat

Utilise un seul verdict par fiche. OK pour un résultat vérifié, Échec pour un écart observé, À revoir pour une observation incertaine et Bloqué si un prérequis manque. Indique la version, le monde, le profil vidéo et les coordonnées si nécessaire. Les contrôles P0 sont prioritaires.

## Reprise avec Azur

Solo · Aurore éclos · Utilise ton monde 0.36 si tu as déjà le dragon.

### 12.13 · Renommer Azur (P0)

**À faire**

À pied, ouvre J avec Azur. Note son prénom, son stade de croissance et sa complicité. Clique sur Renommer, saisis « Noroît » ou un autre prénom, puis valide avec Entrée. Ferme et rouvre J.

**Résultat attendu**

Le nouveau prénom apparaît. Le stade de croissance, les repas et les points de complicité restent identiques.

*Conserve ce prénom jusqu’au test de sauvegarde D01. Si un autre dragon est actif, choisis Aurore dans le refuge avec U.*

OK · Renommage d’Azur confirmé. Conserver ce prénom pour D01.

### 12.12 · Distinguer le foulard rouge (P0)

**À faire**

De jour, à pied et avec au moins 20 points de complicité, ouvre J → Complicité. Clique sur Changer jusqu’à « Foulard rouge ». Reviens au carnet puis clique sur Appeler près de moi. Observe son cou de trois quarts. Recommence au même endroit avec « Sans accessoire ».

**Résultat attendu**

Tu distingues le tissu rouge sur le cou du dragon dans le monde. Il disparaît quand tu retires l’accessoire.

*Écarte-toi d’un ou deux pas sur le côté, sans monter. Le rappel dure environ huit secondes. Si l’angle gêne encore, choisis À revoir et garde deux captures.*

OK · Foulard rouge confirmé. Le conserver pour D01.

### D01 · Retrouver le prénom après une relance (P0)

**À faire**

Dans ta partie actuelle, équipe le foulard. Note le prénom, le stade et la complicité. Appuie sur F5, attends « Partie sauvegardée » et quitte. Lance la 0.36.3. Dans Mes mondes, ouvre la même partie et consulte J.

**Résultat attendu**

Le prénom de 12.13, le stade de croissance, la complicité et le choix d’accessoire sont conservés.

*Tu peux maintenant lui rendre son prénom initial. Si tu as gagné des points en préparant 12.12, compare avec les valeurs relevées juste avant F5.*

Verdict et observation — …

### D02 · Descendre avec le suivi coupé (P0)

**À faire**

Avec un adulte, vérifie dans J que le bouton indique « Suivi coupé • Activer ». Ferme J. Monte avec H, atterris et descends avec H. Utilise ensuite Appeler près de moi à pied et reste à proximité.

**Résultat attendu**

Le dragon se repose quand tu descends. Il reste dans le carnet, revient à l’appel puis se retire après environ huit secondes.

*La disparition après la descente avait été signalée. Note séparément si le réglage te paraît compréhensible.*

Verdict et observation — …

### D03 · Descendre avec le suivi actif (P0)

**À faire**

Active le suivi dans J, refais un court vol et descends au sol. Marche une vingtaine de blocs sur terrain dégagé puis regarde à ta gauche, légèrement devant toi.

**Résultat attendu**

Le dragon revient près de toi puis te suit durablement. Il ne disparaît pas après la visite de huit secondes.

*Note l’état du bouton et la distance à laquelle le compagnon disparaît, le cas échéant.*

Verdict et observation — …

### D04 · Contrôler la saisie du prénom (P1)

**À faire**

Dans J → Renommer, tape un prénom et annule avec Échap. Recommence avec des espaces seuls et valide avec Entrée. Enfin, saisis quinze lettres avant de confirmer.

**Résultat attendu**

Annuler et saisir un nom vide conservent le nom valide. La saisie se limite à quatorze caractères.

*Remets ensuite le prénom voulu.*

Verdict et observation — …

### D05 · Vérifier le compteur de soins (P1)

**À faire**

Sur un nouveau dragon Aurore à pied, caresse-le puis ouvre J → Complicité. Essaie immédiatement Jouer, puis attends 18 secondes en jeu et recommence.

**Résultat attendu**

Le premier soin indique « 1 interaction ». Le second est indisponible pendant le délai. Une fois disponible il ajoute une seule interaction et le dragon bat des ailes.

*Si ce dragon a déjà reçu plusieurs soins, réserve le contrôle du singulier au prochain monde.*

Verdict et observation — …

### D06 · Reprendre le vol de Champion (P1)

**À faire**

Avec un adulte, relève les mètres et les pouvoirs dans J → Complicité. Vole avec H, active P en selle, atterris et compare les compteurs.

**Résultat attendu**

L’accélération est temporaire, la distance augmente avec le déplacement et le pouvoir réussi est compté une seule fois. La caméra revient à la première personne après la descente.

*Note aussi si Vent des cimes reste maîtrisable dans un virage.*

Verdict et observation — …

## Créatif illimité

Solo · Dans ta sauvegarde actuelle, hors des menus et à pied. CR05 se termine en Aventure.

### CR01 · Ouvrir le sac sans rien fabriquer (P0)

**À faire**

Appuie sur I. Survole le diamant, le nid de dragon et le corail. Prends le corail. Rouvre I, puis choisis le ballon.

**Résultat attendu**

Tu vois 49 ressources sur sept rangées de sept et 16 outils sur quatre rangées de quatre. Le corail est sélectionnable. Le ballon s’équipe immédiatement et apparaît en haut à droite.

*Le portillon ouvert est un état du portillon. Il ne doit pas occuper une deuxième case.*

Verdict et observation — …

### CR02 · Construire sans épuiser le sac (P0)

**À faire**

Avec I, équipe un nid de dragon. Pose plusieurs nids. Recommence avec des lampes. Choisis un modèle avec O et place-le sur un terrain plat et libre.

**Résultat attendu**

Chaque objet reste disponible. Tous les coûts du plan indiquent « Illimité ». Seuls les contrôles de terrain et les règles de placement peuvent empêcher la construction.

Verdict et observation — …

### CR03 · Utiliser les outils dès le départ (P0)

**À faire**

Dans un nouveau monde Créatif sans récolte, ouvre I. Équipe une truelle et choisis le corail à la molette. Teste le clic droit. Fais défiler les outils avec T, range avec X, puis déploie et range le ballon avec B.

**Résultat attendu**

Le corail se pose sur les cases libres de la zone. T parcourt les 16 outils sans achat. Le ballon fonctionne sans fabrication et les dix cases gardent leur position.

Verdict et observation — …

### CR04 · Déposer des ressources illimitées (P0)

**À faire**

Pose un coffre vide. Ouvre-le et sélectionne Diamant dans la colonne de gauche. Dépose une unité, puis 64. Ferme le coffre, sauvegarde et relance. Retire la pile.

**Résultat attendu**

Le coffre passe de 1 à 65 diamants. Il en contient encore 65 après la relance, puis zéro après le retrait. Le sac reste illimité à chaque étape.

*La limite par type dans le coffre reste de 9 999. Le dernier dépôt s’adapte à la place disponible.*

Verdict et observation — …

### CR05 · Vérifier le troc et la séparation des modes (P0)

**À faire**

En Créatif, avant de pêcher, troque deux fois le même poisson dans F1. Regarde les gemmes dans K. Crée ensuite un monde Aventure de test, ouvre I et essaie de déployer le ballon avec B.

**Résultat attendu**

Les cinq poissons et les gemmes restent disponibles en Créatif. Le déblocage d’un dragon exige toujours ses conditions de progression. En Aventure, le sac commence vide et le ballon doit être fabriqué.

Verdict et observation — …

## Barre de dix cases

0.36.3 · Commence en Compacte dans ta partie Créatif. Garde la même résolution pour comparer. B06 et B07 se jouent en Aventure.

### B01 · Compter les cases avec et sans ballon (P0)

**À faire**

En Compacte, à pied, range ton outil avec X. Repère les deux bords de la barre. Équipe le ballon dans I, déploie-le avec B puis atterris. Range le ballon avec B et l’outil avec X.

**Résultat attendu**

Dix cases numérotées de 1 à 9 puis 0 restent visibles. Ni les bords, ni la sélection, ni les blocs ne bougent. Seule l’icône du ballon en haut à droite apparaît quand tu l’équipes et disparaît quand tu ranges l’outil.

*En 0.36.1, la barre passait de cinq à six icônes. Compare les bords de la barre sur deux captures du même écran.*

Verdict et observation — …

### B02 · Passer du dixième au onzième bloc (P0)

**À faire**

En Créatif, reviens à Prairie à la molette. La barre commence par Prairie et se termine par Terre. Appuie sur 0, puis descends la molette d’un cran.

**Résultat attendu**

Terre cède la sélection à Glace. Ardoise apparaît en case 1 et Glace en case 0. Le trait doré avance. Les bords de la barre restent exactement au même endroit.

*Laisse la barre dans cette position pour B03. En Créatif, les 49 objets sont disponibles immédiatement.*

Verdict et observation — …

### B03 · Choisir les objets affichés avec 1 à 0 (P0)

**À faire**

Avec Ardoise à gauche et Glace à droite après B02, appuie successivement sur 1, 5 et 0. Recommence avec le pavé numérique si tu en as un.

**Résultat attendu**

Tu sélectionnes Ardoise, Sapin puis Glace. La barre garde les mêmes dix objets aux mêmes emplacements pendant ces trois choix.

*Si la fenêtre a changé, retourne à Prairie puis fais 0 et un cran vers le bas. Vérifie le nom affiché juste après chaque sélection.*

Verdict et observation — …

### B04 · Faire le tour du sac dans les deux sens (P0)

**À faire**

Atteins Prairie puis remonte la molette d’un cran. Note le dernier objet disponible. Descends d’un cran, puis parcours le sac dans les deux sens.

**Résultat attendu**

Le passage entre le dernier et le premier fonctionne dans les deux sens. Aucun doublon ni saut d’objet disponible. Le trait revient au début sur Prairie.

*Depuis Prairie, remonte la molette d’un cran. Corail est le dernier objet. Le portillon ouvert ne doit pas créer un doublon.*

Verdict et observation — …

### B05 · Retrouver un objet choisi hors de la barre (P0)

**À faire**

En Créatif, pose de la glace, puis reviens sur Prairie. Vise la glace et clique sur la molette. Dans I, choisis ensuite un nid de dragon.

**Résultat attendu**

Les deux sélections apparaissent immédiatement dans la barre. Le bon objet est encadré. Ni la largeur ni la position des dix cases ne changent.

*Tu peux sélectionner directement les objets, sans ouvrir l’atelier.*

Verdict et observation — …

### B06 · Retirer et reprendre une pile (P0)

**À faire**

En Aventure, avec un coffre ordinaire vide, note les quantités de ta pile de terre dans I. Sélectionne cette pile, ouvre le coffre, utilise Déposer la pile puis ferme-le. Récupère la pile et refais défiler la barre.

**Résultat attendu**

La pile déposée disparaît des objets disponibles. Le jeu sélectionne un autre objet si possible. Après retrait, la pile est accessible une fois avec la bonne quantité. La barre garde dix cases.

*La version Créatif de ce contrôle est CR04.*

Verdict et observation — …

### B07 · Tester un sac vide puis une seule pile (P0)

**À faire**

Crée une partie Aventure de test. Vérifie le sac vide en Compacte et en Complète. Récolte un bloc de prairie, appuie sur 0, tourne la molette puis pose ce dernier bloc.

**Résultat attendu**

À vide, les dix cases restent présentes sans icône ni sélection fantôme. Avec une pile, seule la case 1 est occupée. La touche 0 et la molette conservent le choix. Après la pose, le cadre redevient vide.

*En Aventure, deux clics gauches distincts à main nue suffisent sur la prairie. Ignore le coffre du départ pendant ce test.*

Verdict et observation — …

### B08 · Conserver dix cases en changeant d’interface (P0)

**À faire**

En Créatif, choisis Compacte et maintiens Alt gauche. Fais défiler au-delà du dixième matériau puis relâche Alt. Passe à Discrète, attends deux secondes, maintiens Alt et relâche. Tourne enfin la molette.

**Résultat attendu**

Les dix cases gardent leur place et la même sélection. En Discrète, seuls les numéros s’effacent après deux secondes. Alt et la molette les affichent de nouveau.

*Compare les cases 1 et 0 avant et après le changement de profil. Les touches restent utilisables même sans numéro affiché.*

Verdict et observation — …

## Les Grandes Vallées

Créatif · Graine 29 · M pour la carte, F pour quitter le vol. Les deux autres graines sont indiquées en GV06.

### GV01 · Découvrir la vallée de départ (P0)

**À faire**

Crée « Vallée 29 » en Créatif avec la graine 29. Regarde autour de toi puis ouvre M et vérifie la graine.

**Résultat attendu**

Terrain sec et dégagé. Un massif est présent au nord et un bois à l’est. La visibilité des crêtes dépend de la distance d’affichage et de la météo.

*Observe le relief au sol avant de voler.*

Verdict et observation — …

### GV02 · Gagner la prairie à pied (P0)

**À faire**

Depuis le départ, ouvre M puis appuie sur G. Suis le repère « Grande prairie ». Pars vers l’ouest en longeant la mine par le sud, puis tourne vers le nord-ouest.

**Résultat attendu**

Le trajet reste sec et continu. Le repère arrive au centre de la prairie. Aucune téléportation.

*Le bouton Prairie [G] de la carte remplit la même fonction. En cas de détour, R te ramène au départ.*

Verdict et observation — …

### GV03 · Construire sur 64 × 64 blocs (P0)

**À faire**

Ouvre M au centre de la prairie. Pour la graine 29, le centre se trouve en X −33, Z 110. Pose quatre blocs aux coins, X −65 ou −2 et Z 78 ou 141.

**Résultat attendu**

Les quatre supports sont sur le même niveau. Aucun arbre, trou, coffre, île flottante ou bâtiment ne traverse la surface réservée.

*Le terrain doit être plat à Y 25. Place les blocs de test à Y 26. Les quatre coordonnées délimitent 64 × 64 colonnes, extrémités comprises.*

Verdict et observation — …

### GV04 · Pêcher à portée de marche (P0)

**À faire**

Reviens avec R. Ouvre M, choisis Étang [E] et suis le repère. À la rive nord, arrête-toi face au sud, sans voler. Lance avec F12 et appuie de nouveau quand le poisson mord.

**Résultat attendu**

Le repère reste à sec. La ligne atteint l’eau sans barque et le poisson est ajouté si tu ferres à temps.

*Avec la graine 29, la berge est en X 166, Z −11. F12 est réservé à la sortie en réseau.*

Verdict et observation — …

### GV05 · Explorer le massif et les rivières (P0)

**À faire**

Repars du départ. Prends de la hauteur avec F et Espace. Parcours au moins 600 blocs en suivant une vallée. Fais un essai à pied sur une berge.

**Résultat attendu**

Les plaines et vallées se distinguent des collines. Les cours d’eau possèdent des berges et les grands lacs sont espacés.

*Note les coordonnées de toute marche abrupte, zone trop vide ou rupture de terrain anormale.*

Verdict et observation — …

### GV06 · Comparer deux autres graines (P0)

**À faire**

Crée deux mondes de test séparés, graines 42 et 37. Regarde au-delà du premier village et des premiers 250 blocs. Agrandis M avec Tab après exploration.

**Résultat attendu**

La prairie et la pêche restent accessibles. Le relief et la position des lacs changent.

*Les mondes 42 et 37 étaient le plus sec et le plus humide sur 50 graines mesurées hors Unity. Cette comparaison est indicative. Note surtout ton ressenti, la place pour construire et la fréquence des lacs.*

Verdict et observation — …

### GV07 · Retrouver les étapes du voyage (P0)

**À faire**

Dans la graine 29, vérifie les accès au village et au sanctuaire avec Tab. Utilise F1 pour rejoindre le ponton, puis essaie le départ en barque. Vérifie une arrivée de biome via M.

**Résultat attendu**

La route, les entrées, la zone d’arrivée et le ponton sont secs et dégagés. La barque peut partir.

*Le voyage rapide vers un biome se débloque après sa découverte.*

Verdict et observation — …

### GV08 · Retrouver sa construction (P0)

**À faire**

Dans Vallée 29, ajoute une petite construction près du centre. Sauvegarde avec F5 et rouvre ce monde depuis le menu. Choisis à nouveau Prairie [G] sur la carte.

**Résultat attendu**

La construction est intacte et le repère reste au même endroit. Un second monde utilisant 29 conserve son terrain vierge.

*Pour comparer, crée un autre monde vierge de graine 29. Utilise deux noms distincts pour reconnaître les parties.*

Verdict et observation — …

## Casse par coups

Solo · Créatif · Dans Échap, règle la casse sur « Casse par coups ». X range l’outil. Les décomptes de stock se vérifient en Aventure.

### C01 · Deux clics sur la terre (P0)

**À faire**

Pose un bloc de terre au clic droit.  Vise le bloc à main nue. Clique une fois, relâche, attends cinq secondes sans bouger, puis clique encore.

**Résultat attendu**

Le premier coup remplit un segment sur deux. Les fissures restent visibles. Le deuxième clic casse le bloc et la terre reste illimitée.

*N’ouvre pas le sac entre les deux clics. Le menu interrompt la série.*

Verdict et observation — …

### C02 · Maintenir ne produit qu’un coup (P0)

**À faire**

Place deux ardoises dans l’axe du viseur, l’une derrière l’autre. Sans outil, maintiens le clic gauche dix secondes sur la première, puis relâche.

**Résultat attendu**

Un seul son de frappe, une seule animation, quelques éclats et un segment sur six. Les deux blocs restent en place.

*Garde le viseur sur la même ardoise pour C03.*

Verdict et observation — …

### C03 · Finir sans entamer le bloc suivant (P0)

**À faire**

À partir de 1/6, clique encore cinq fois rapidement. Garde le bouton enfoncé au cinquième clic. Si la série a été interrompue, recommence avec six clics.

**Résultat attendu**

La première ardoise casse au sixième coup. Le bloc arrière reste sans fissure et l’ardoise reste disponible dans la barre.

*Note si les frappes suivent le rythme de tes clics et si le geste, les sons et les éclats te paraissent satisfaisants.*

Verdict et observation — …

### C04 · Comparer la pioche et la pelle (P0)

**À faire**

Avec I, équipe la pioche. Frappe au clic gauche une ardoise puis une terre. Recommence avec la pelle sur des blocs neufs.

**Résultat attendu**

Pioche sur ardoise et terre, 2 et 2 coups. Pelle sur ardoise et terre, 6 et 1. Chaque clic gauche ne touche qu’une cible.

*Les deux outils sont déjà disponibles en Créatif.*

Verdict et observation — …

### C05 · Tester le bois et le feuillage (P1)

**À faire**

Compare deux cèdres, d’abord avec X puis avec la scie. Compare deux blocs de feuillage, d’abord avec X puis avec les cisailles. Utilise uniquement le clic gauche.

**Résultat attendu**

Cèdre en 4 coups à la main et 2 à la scie. Feuillage en 2 coups à la main et 1 aux cisailles.

*Le clic droit agit sur une zone.*

Verdict et observation — …

### C06 · Tester la glace et les filons (P1)

**À faire**

Teste deux blocs de glace puis deux gemmes de même type, à la main puis à la pioche. Tu peux poser les gemmes directement depuis le sac.

**Résultat attendu**

Glace en 3 coups à la main et 1 à la pioche. Rubis, saphir, améthyste ou diamant en 8 coups à la main et 3 à la pioche.

*Vérifie aussi que la glace et la roche ont un son distinct.*

Verdict et observation — …

### C07 · Changer de cible ou d’outil (P0)

**À faire**

Frappe cinq fois une ardoise à la main, vise une autre case, reviens et clique une fois. Puis équipe la pioche et donne un coup sur cette même ardoise.

**Résultat attendu**

Le retour à la cible donne 1/6. Le premier coup de pioche donne 1/2. Le bloc reste intact et aucun objet n’est crédité.

Verdict et observation — …

### C08 · Distinguer le changement d’interface de la pause (P0)

**À faire**

À main nue, frappe une ardoise deux fois. Sans quitter le bloc des yeux, maintiens Alt gauche, relâche, puis utilise Retour arrière. Donne un troisième coup. Ouvre I, ferme le sac et clique sur la même case. Recommence avec Échap puis Reprendre.

**Résultat attendu**

La jauge reste à 2/6 pendant les changements d’interface et passe à 3/6 au clic. Le sac et la pause annulent la série, sans coup à la fermeture. Le clic suivant redémarre à 1/6.

*En mode Discrète, attends que les numéros s’effacent. Les dix cases restent affichées. La jauge de frappe doit rester visible.*

Verdict et observation — …

### C09 · Récolter une zone à la pioche (P0)

**À faire**

Sur un mur isolé de 3 × 3 en ardoise, vise la case centrale. Donne un clic gauche puis un clic droit maintenu. Relâche et donne encore deux clics droits.

**Résultat attendu**

Le premier clic droit repart à 1/3 et le maintien ne change rien. Le deuxième laisse le mur entier. Le troisième retire les neuf blocs et l’ardoise reste disponible.

*Le contour doit annoncer la zone avant validation. Contrôle le journal Y si la quête est disponible.*

Verdict et observation — …

### C10 · Protéger un coffre plein (P0)

**À faire**

Dépose un objet dans un coffre, ferme-le et frappe suffisamment pour le casser. Rouvre-le au clic droit. Vide-le puis casse-le à la main.

**Résultat attendu**

Le coffre plein résiste et garde son contenu. Une fois vide, il casse en quatre coups. Un autre coffre reste disponible.

Verdict et observation — …

### C11 · Démonter un objet en deux parties (P1)

**À faire**

Pose une porte ou un lit. Frappe toujours la même moitié à la main. Observe les deux moitiés.

**Résultat attendu**

Les deux moitiés disparaissent ensemble au quatrième coup. Le meuble reste disponible.

*Recommence en visant l’autre moitié.*

Verdict et observation — …

### C12 · Vérifier la casse instantanée (P0)

**À faire**

En Créatif, passe à Casse instantanée dans Échap. Maintiens le clic gauche sur deux blocs alignés. Relance le jeu et vérifie le réglage.

**Résultat attendu**

Le premier bloc casse dès le clic. Le suivant reste intact tant que tu ne recliques pas. Le réglage est conservé.

*Laisse ce mode actif pour C13.*

Verdict et observation — …

### C13 · Distinguer Aventure et Créatif (P0)

**À faire**

Avec le mode instantané mémorisé en Créatif, ouvre un monde Aventure de test, par exemple « Récif 036 », graine 42. Sans outil, frappe une ardoise.

**Résultat attendu**

En Aventure, il faut toujours six clics. Une seule ardoise rejoint le sac. Le réglage de casse instantanée est absent du menu.

*De retour en Créatif, rétablis Casse par coups pour la suite.*

Verdict et observation — …

### C14 · Préserver un support et le fond du monde (P1)

**À faire**

Sur un monde de test, frappe le support d’un mécanisme installé puis vise une case du fond à Y = 0 si elle est accessible. Essaie aussi la zone avec une pioche sur une surface protégée.

**Résultat attendu**

Aucun bloc protégé ne disparaît et aucune ressource correspondante ne rejoint le sac. Une zone contenant une case protégée reste entière.

*À faire avec les mécanismes. Note séparément chaque protection effectivement vérifiée.*

Verdict et observation — …

### C15 · Juger le rythme en situation réelle (P1)

**À faire**

Creuse un passage en ardoise de deux blocs de haut et cinq de long avec la pioche au clic gauche. Teste aussi une face au sol puis au plafond.

**Résultat attendu**

Les dix ardoises demandent vingt frappes réussies. Les fissures suivent la face visée. Aucun bloc voisin ne casse seul.

*Note les clics perdus et ton ressenti, par exemple trop lent, agréable ou fatigant. Le ressenti peut rester négatif même si le compte est juste.*

Verdict et observation — …

## Interface et mondes

Solo · Vérifie les menus, les repères et les sauvegardes. Les essais B01 à B08 détaillent la barre de dix cases.

### I01 · Comparer les trois affichages (P0)

**À faire**

En Créatif, choisis Compacte dans Échap. Vise la terre. Maintiens Alt gauche puis relâche. Utilise Retour arrière pour passer à Discrète. Attends deux secondes. Passe à Complète, bascule F3 et relance le jeu.

**Résultat attendu**

Les dix cases restent visibles dans les trois modes. Seuls les numéros s’effacent en Discrète après deux secondes. Complète ajoute les aides. Le profil reste mémorisé et F3 reste indépendant.

*Les essais B01 à B08 détaillent les dix cases. Vérifie ici les menus E, O, I, J et L dans les trois modes.*

Verdict et observation — …

### I02 · Choisir un bloc et un outil dans le sac (P0)

**À faire**

En Compacte, fais défiler les objets dans les deux sens, y compris du dernier au premier. Dans I, choisis un bloc puis une pioche. Range-la avec X. Dépose une unité et une pile dans un coffre, puis reprends-les.

**Résultat attendu**

Dix cases sans doublon. Le cadre doré suit la sélection. La pioche est soulignée en vert en haut à droite et disparaît avec X. Chaque transfert change le coffre et laisse le sac illimité.

*CR04 vérifie les quantités dans le coffre. B06 et B07 concernent les piles finies.*

Verdict et observation — …

### I03 · Placer et effacer le repère jaune (P0)

**À faire**

Dans M, clique à gauche sur un point éloigné. Ferme M et tourne sur place. Avance vers la cible. Rouvre M, change d’échelle avec Tab, puis fais un clic droit sur la carte.

**Résultat attendu**

La direction change avec la rotation, la distance diminue en approchant et le guidage reste en haut, sans masquer le viseur. La suppression retire le repère.

Verdict et observation — …

### I04 · Retrouver les cinq biomes (P1)

**À faire**

Dans M → Biomes et voyages, choisis une destination encore inconnue. Place le repère, rejoins-la et essaie ensuite Voyager ici. Répète progressivement pour les cinq destinations.

**Résultat attendu**

Le voyage se débloque après découverte. Les cinq arrivées sont praticables et cohérentes avec le lieu annoncé.

*Note les coordonnées pour désert, volcan, neige, forêt et îles. Le Royaume enneigé sert aussi au cas N01.*

Verdict et observation — …

### 32-P0-02 · Comparer les graines et les sauvegardes (P0)

**À faire**

Crée deux mondes de graine 42, un avec -1 et deux sans graine. Compare M et les coordonnées des épaves dans F1. Pose un bloc témoin sur un seul des deux mondes 42 et ouvre l’autre.

**Résultat attendu**

Les deux 42 ont le même terrain naturel et les mêmes épaves, mais le bloc témoin reste propre au premier monde. Les tirages consécutifs donnent des graines distinctes. Chaque départ est sec et dégagé.

*Utilise un Créatif et un Aventure pour les deux mondes 42. Relève X et Z dans F1 avant d’ouvrir les coffres.*

Verdict et observation — …

### I05 · Vérifier la saisie des graines (P1)

**À faire**

Dans Nouvelle partie, saisis des lettres, 0, puis 2147483648. Vérifie enfin −1 en utilisant le tiret normal du clavier.

**Résultat attendu**

Les lettres sont ignorées. Les valeurs 0 et hors limites sont refusées. La graine -1 est acceptée.

*Un champ vide déclenche un tirage aléatoire.*

Verdict et observation — …

### I06 · Contrôler le menu et la reprise (P1)

**À faire**

Avec des mondes existants, compare Continuer, Nouvelle partie et Mes mondes. Si un profil vierge est déjà disponible, regarde aussi le premier lancement.

**Résultat attendu**

Le menu permet de choisir la bonne partie, sans écrasement. Sans sauvegarde, une seule action de création est proposée.

*Ne supprime aucune sauvegarde pour cet essai. Si le premier lancement est inaccessible, note-le.*

Verdict et observation — …

### 32-P1-09 · Vérifier les menus sur écran large (P1)

**À faire**

Tester 1 280 × 720, 1 920 × 1 080 et 3 440 × 1 440. Examiner F1, le sac, la carte, le menu graphique, les trois modes à pied, en vol et en selle.

**Résultat attendu**

Aucun bouton hors écran, texte lisible, viseur centré à pied et zones cliquables alignées. En selle, les rappels de touches apparaissent avec Alt gauche et s’effacent au relâchement en mode Compacte.

*Commence par le 3 440 × 1 440. Si une résolution est indisponible, indique celle qui manque.*

Verdict et observation — …

## Lumière et horizon

Garde les mêmes position, heure et cadrage pour comparer les profils. F3 affiche les mesures.

### G01 · Évaluer une grotte sans lanterne (P0)

**À faire**

Creuse sous une épaisseur de roche une galerie avec deux virages. Éloigne-toi de l’entrée et des blocs lumineux. Observe l’entrée, le premier coude et le fond sans lanterne.

**Résultat attendu**

Le fond est nettement plus sombre que l’entrée. La transition est progressive. Un arbre en surface ne doit pas plonger le joueur dans la même obscurité.

*Prends une capture du fond. Note si tu pourrais y jouer sans jamais fabriquer de lanterne.*

Verdict et observation — …

### G02 · Isoler l’effet de la lanterne (P0)

**À faire**

Depuis le même point, pose une lanterne solaire au fond, puis retire-la. Compare les trois vues, sans modifier le profil ni l’heure si possible.

**Résultat attendu**

Le mur proche s’éclaire localement, les détails restent visibles, puis la luminosité revient au niveau initial.

*Dans E, une lanterne demande 2 planches et 1 pierre solaire. Conserve les vues avant, pendant et après.*

Verdict et observation — …

### 32-P0-23 · Comparer les rayons en surface et en profondeur (P0)

**À faire**

En Ultra puis Ultra+, observer la lisière avec le soleil devant soi et alterner Rayons volumétriques. Descendre dans la mine et plonger.

**Résultat attendu**

Éclairage dépendant des ombres, transition de grotte, poussières, caustiques et visibilité sous l’eau. Aucune surface rose ni zone noire permanente.

*Prends deux vues identiques avec puis sans rayons. Sépare ton appréciation visuelle du constat technique.*

Verdict et observation — …

### G03 · Survoler la côte en Ultra et Ultra+ (P0)

**À faire**

Après stabilisation des secteurs, survole le même littoral en Ultra puis Ultra+. Fais un demi-tour rapide en vol avec F ou utilise Vent des cimes en selle.

**Résultat attendu**

En Ultra+, l’horizon va plus loin. La vue ne présente ni trou durable, ni paroi manquante, ni voile opaque en altitude. La file de secteurs redescend à l’arrêt.

*L’Ultra vise 8 secteurs de rayon et l’Ultra+ 14. Note les à-coups, le temps de trame et la file de secteurs, sans imposer de seuil de FPS.*

Verdict et observation — …

### G04 · Observer les nuages et la végétation (P1)

**À faire**

Au coucher du soleil, observe le ciel puis les hautes herbes, roseaux et feuillages proches. Compare le vent et les détails activés puis coupés.

**Résultat attendu**

Le relief des nuages, les mouvements des végétaux et leurs ombres restent cohérents. Aucun scintillement persistant ni découpage évident.

*Indique si le gain de qualité est perceptible à distance normale. À la cascade, observe le raccord avec le bassin et vérifie que tu peux nager puis passer sous l’arche.*

Verdict et observation — …

### G05 · Comparer les vagues et les reflets (P1)

**À faire**

Depuis la rive puis en altitude, compare l’eau en Ultra et Ultra+ avec les détails et l’eau avancée. Coupe uniquement les reflets, puis réactive-les.

**Résultat attendu**

Vagues et réfraction restent lisibles. Les reflets des objets visibles à l’écran changent avec l’option en Ultra+. Ils disparaissent naturellement en sortie de champ.

*Reproduis sur une rive fixe, sans changer l’angle entre deux réglages.*

Verdict et observation — …

### 32-P1-10 · Comparer les quatre profils (P1)

**À faire**

Comparer les quatre profils dans le même monde, à heure et météo proches. Désactiver eau, vent, reflets, ambiance puis rayons séparément.

**Résultat attendu**

Les options agissent indépendamment. Classique coupe le volume, Ultra+ utilise la réfraction quand les prérequis sont actifs.

*Relance après avoir choisi Ultra. Vérifie aussi que les options conservées correspondent au dernier réglage.*

Verdict et observation — …

## Le lac des aurores

Nouveautés de la 0.35 • Graine 42 • Royaume enneigé • Enlever le vol et descendre de selle avant la glisse.

### N01 · Rejoindre le lac (P0)

**À faire**

Dans M → Biomes et voyages, sélectionne Royaume enneigé. Rejoins le repère en vol ou utilise le voyage déjà débloqué. Observe la rive sud et les sapins.

**Résultat attendu**

L’arrivée est enneigée et libre. Le lac est accessible à pied et la surface gelée porte le personnage.

*Vérifie aussi le retour après un voyage vers une autre région.*

Verdict et observation — …

### N02 · Mesurer la glisse (P0)

**À faire**

Sur une ligne droite dégagée, marche environ une seconde sans Maj puis relâche. Compare avec la neige et une piste de glace posée à la main.

**Résultat attendu**

Sur la glace, le personnage continue sur environ 3,5 blocs à vitesse de marche. Sur la neige, il s’arrête beaucoup plus vite.

*Repère la distance avec des blocs sur le côté. La valeur de 3,5 est indicative.*

Verdict et observation — …

### N03 · Freiner, sauter et toucher un mur (P0)

**À faire**

Sur la glace, freine avec la direction opposée. Recommence en sautant, puis face à un mur et en rejoignant la neige.

**Résultat attendu**

Le freinage raccourcit la glisse. Le personnage ne traverse pas le mur et ne repart pas seul après l’impact. Le sol normal rend le contrôle habituel.

Verdict et observation — …

### N04 · Explorer la grotte nord (P0)

**À faire**

Depuis le lac, va au nord. Entre sous la voûte, suis la galerie ouest puis rejoins la chambre du coffre. Observe les pointes, les cristaux et les éclairages.

**Résultat attendu**

Le trajet est franchissable. Le coffre s’ouvre et sa réserve permet un transfert. Aucun volume de roche ne bouche la progression.

Verdict et observation — …

### N05 · Vérifier le coffre et le cristal après reprise (P0)

**À faire**

Note la quantité dans le coffre, retire un objet et casse un cristal. Fais F5, quitte, reprends la même partie et reviens au même endroit.

**Résultat attendu**

Le coffre contient une unité de moins. Le cristal retiré ne réapparaît pas. En Créatif, tous deux restent disponibles dans I.

Verdict et observation — …

### N06 · Retirer et replacer une dalle de glace (P1)

**À faire**

En Ultra+, regarde une dalle de biais puis du dessus. Coupe et réactive les reflets. Casse la dalle puis repose-la.

**Résultat attendu**

Les bulles et fissures de glace restent distinctes des fissures de casse. La couche réfléchissante disparaît avec la dalle et revient à la pose.

*Comparer les faces supérieures uniquement.*

Verdict et observation — …

### N07 · Voir les aurores et la neige (P1)

**À faire**

De nuit claire en Ultra+, détails actifs, observe le ciel depuis le lac. Reviens par temps de neige. Inspecte ensuite les crêtes et les îles en vol.

**Résultat attendu**

Deux rideaux d’aurore sont visibles dans les bonnes conditions. Les flocons correspondent au temps neigeux. Les crêtes et les îles restent praticables.

*Si la météo ou la nuit manquent, garde le cas à revoir.*

Verdict et observation — …

## Mer et pêche

Ancien plan 0.32 • Aventure « Récif 036 » • F1 pour le port, F10 pour la barque et F12 pour la canne en solo.

### 32-P0-03 · Embarquer et revenir au ponton (P0)

**À faire**

En Aventure, rejoindre le ponton avec F1. Sur le quai, regarder vers le large puis F10, Z, Maj. Essayer de traverser le quai au retour.

**Résultat attendu**

Embarquement sans fabrication, accélération, sillage si eau avancée, arrêt devant le quai.

Verdict et observation — …

### 32-P0-04 · Rater puis réussir une prise (P0)

**À faire**

Lancer avec F12, ferrer trop tôt, laisser passer une touche puis réussir une prise. Troquer avec F1.

**Résultat attendu**

Les deux échecs ne rapportent rien. Une prise donne une seule contrepartie et le panier est décrémenté.

*Attends le signal « Ça mord ! » avant de ferrer. Compare le panier et le sac avant et après le troc.*

Verdict et observation — …

### 32-P0-05 · Plonger vers le coffre d’une épave (P0)

**À faire**

Choisir une épave dans F1, naviguer au repère. F10, C, clic droit au centre de la coque puis Espace.

**Résultat attendu**

Repère et distance cohérents, poisson animé, coffre à Y = 9 contenant notamment un diamant, remontée libre.

Verdict et observation — …

### 32-P0-06 · Revenir aux trois épaves (P0)

**À faire**

Explorer les trois épaves. Vider un coffre, laisser le second partiellement plein. F5, fermer et reprendre.

**Résultat attendu**

Découvertes conservées. Aucun objet ne réapparaît. Le panier garde ses quantités.

*Note les quantités avant de quitter. Une découverte et un transfert sont deux actions distinctes.*

Verdict et observation — …

### 32-P1-01 · Interrompre la pêche (P1)

**À faire**

Essayer de pêcher loin de l’eau, en vol et en plongée. S’éloigner après le lancer.

**Résultat attendu**

Pas de prise indue. Une nouvelle ligne reste possible.

Verdict et observation — …

### 32-P1-02 · Essayer un ponton occupé (P1)

**À faire**

Encombrer la case du ponton puis choisir le voyage. Tester aussi le départ face à la terre.

**Résultat attendu**

Voyage refusé si la destination est occupée. La barque ne traverse pas la terre.

Verdict et observation — …

### 32-P1-03 · Revenir sur un récif distant (P1)

**À faire**

Observer les bancs et récifs autour de chaque coque, parcourir une longue distance puis revenir.

**Résultat attendu**

Pas de duplication visible des bancs, des coques ou des coffres.

Verdict et observation — …

## Machines et construction

Ancien plan 0.32 • F1 → Mécanismes, clic droit sur le dessus du support, X pour terminer, F2 pour utiliser.

### 32-P0-07 · Alimenter une porte (P0)

**À faire**

En Créatif, F1 → Mécanismes. Poser en ligne levier, engrenage et porte, terminer avec X et activer avec F2.

**Résultat attendu**

Voyant, rotation, ouverture et passage. Après extinction la porte bloque la marche.

*Teste aussi la fermeture pendant que le personnage se trouve dans le passage. La porte doit attendre sa sortie.*

Verdict et observation — …

### 32-P0-08 · Couper un circuit en boucle (P0)

**À faire**

Former une boucle de quatre engrenages et alimenter deux côtés. Couper un levier puis le second, démonter un maillon.

**Résultat attendu**

L’autre levier maintient le courant tant qu’un chemin subsiste. La boucle seule ne reste pas alimentée.

Verdict et observation — …

### 32-P0-09 · Prendre un embranchement en wagonnet (P0)

**À faire**

Poser au moins huit rails, un coude et un embranchement. Monter avec F2, regarder vers la branche, descendre puis essayer une section alimentée.

**Résultat attendu**

Virage continu, choix de voie, accélération locale, arrêt au terminus ou par F2.

Verdict et observation — …

### 32-P0-10 · Monter et redescendre en ascenseur (P0)

**À faire**

Alimenter un ascenseur. Monter avec F2, passer sur un palier à six blocs, revenir puis redescendre. Essayer de bâtir dans la course.

**Résultat attendu**

Le palier est accessible, la plateforme porte le joueur, retour au sol et volume protégé.

Verdict et observation — …

### 32-P0-11 · Payer puis démonter une pièce (P0)

**À faire**

En Aventure, essayer de poser sans ressources, financer une pièce, tenter de superposer une autre puis démonter.

**Résultat attendu**

Une seule dépense sur succès, aucun coût sur refus, une seule restitution.

*Choisis une partie Aventure de test. Vérifie le coût affiché et le stock avant chaque action.*

Verdict et observation — …

### 32-P0-12 · Retrouver le circuit après relance (P0)

**À faire**

Sauvegarder un circuit alimenté et une voie, quitter complètement, rouvrir dans Mes mondes.

**Résultat attendu**

Pièces, alimentation, supports et utilisation rétablis. L’autre monde reste indépendant.

Verdict et observation — …

### 32-P1-04 · Refuser une implantation impossible (P1)

**À faire**

Essaie une porte sur toi, un ascenseur sous plafond et une voie sur un potager. Tente ensuite de casser un support déjà occupé à la main puis à la pioche.

**Résultat attendu**

Implantations invalides refusées. Support préservé tant que la pièce existe.

*Le maillet sert à construire. Utilise le clic gauche pour tenter de retirer le support et le clic droit pour vérifier la protection de la zone.*

Verdict et observation — …

### 32-P1-05 · Atteindre la limite de pièces (P1)

**À faire**

Poser 128 pièces, essayer une 129e, démonter puis réessayer.

**Résultat attendu**

Limite respectée, le démontage libère une place.

Verdict et observation — …

### 32-P1-12 · Alterner navigation et chantier (P1)

**À faire**

Jouer en solo, ouvrir F1 pendant une navigation, poser une voie, changer de monde et revenir plusieurs fois.

**Résultat attendu**

Aucune barque fantôme, pièce dupliquée, ligne bloquée ou interface figée.

Verdict et observation — …

## Villages, refuge et vie du monde

Solo · Tab ouvre la Route des sources. U ouvre le refuge. Prévois des nids libres pour les croisements.

### V01 · Trouver les villages et préparer la livraison (P0)

**À faire**

En Aventure, vérifie le coffre au nord du départ et le cèdre huit blocs à l’est. Dans Tab, pose un repère pour Boisclair. Essaie F2 de loin puis près de Lina, sans le stock requis puis avec trois cèdres.

**Résultat attendu**

Le personnage distant ne réagit pas. Le refus ne coûte rien. La livraison réussie prend trois cèdres, donne cinq pommes et débloque le voyage au sanctuaire une seule fois.

*Au fil du parcours, vérifie les deux habitants de chaque village et les routes qui y mènent.*

Verdict et observation — …

### V02 · Vérifier le troc (P1)

**À faire**

Chez le marchand de chaque village, fais deux trocs. Compare le coût et le gain en Créatif et en Aventure. Essaie avec une quantité insuffisante ou un sac saturé.

**Résultat attendu**

En Créatif, les ressources restent illimitées après les deux échanges. En Aventure, les quantités changent selon le tarif. L’échange est refusé sans débit si le stock est insuffisant ou le sac saturé.

Verdict et observation — …

### V03 · Protéger puis résoudre un sanctuaire (P0)

**À faire**

À Boisclair, appuie sur Tab et repère la colonne Sanctuaire. Rejoins le portail. Avant résolution, essaie de casser une rune, un mur et une grille, puis d’ouvrir le coffre. Active une bonne rune puis une mauvaise. Reprends la suite, sauvegarde au milieu et recharge. Termine les trois runes.

**Résultat attendu**

Les blocs protégés ne rapportent rien. Une erreur remet la série à zéro. La série correcte en cours est conservée. Trois bonnes runes ouvrent le passage nord et celui de l’est.

*Après la dernière rune, Tab doit encore proposer « Ouvre le coffre au nord » si la relique est inédite. Poursuis en V04.*

Verdict et observation — …

### V04 · Vérifier la Feuille d’or dans Tab (P0)

**À faire**

Après les trois runes de Boisclair, note le compteur de Tab. Ouvre d’abord la cache est, puis le coffre nord. Ferme le coffre et regarde Tab. Rouvre le même coffre. Recommence à Rochebrune et Clairval, puis vérifie après F5 et relance.

**Résultat attendu**

La cache est donne « Cache trouvée ». La première ouverture du coffre nord ajoute la Feuille d’or à la ligne Boisclair et augmente le total une seule fois. À 3/3, la Perle de lune et le Soleil de verre sont aussi inscrits. Les passages restent ouverts et les objets retirés restent absents.

*La relique est inscrite dans la Route des sources dès l’ouverture. Aucun objet « Feuille d’or » à déplacer dans I. Rochebrune demande 6 ardoises et Clairval 5 planches.*

Verdict et observation — …

### V05 · Obtenir Sylve et Nacré (P1)

**À faire**

À la cascade puis à la grotte, essaie F2 avant le seuil, avec une seule pomme puis avec deux. Choisis ensuite le compagnon dans U, attends l’éclosion puis nourris-le.

**Résultat attendu**

Sylve exige une relique et Nacré deux. Deux pommes sont débitées une seule fois par œuf. Chaque adulte est montable après trois repas.

*Vérifie les 14 fiches de U. Change ensuite de dragon puis reviens au premier après F5 et relance. Contrôle le prénom, le nid, la crête et l’accessoire de chacun.*

Verdict et observation — …

### V06 · Croiser les gardiens (P1)

**À faire**

Essaie un parent immature ou distant. Avec les trois reliques, installe Sylve et Nacré adultes à 16 blocs maximum du troisième nid libre. Utilise Croiser les parents.

**Résultat attendu**

Un prérequis manquant bloque l’action. Quand ils sont tous remplis, un seul œuf de Zénith apparaît. Les deux parents restent disponibles.

*Zénith dépend des trois reliques et des deux gardiens adultes. Pour l’œuf légendaire avec un diamant, poursuis en V11 et V12.*

Verdict et observation — …

### V07 · Comparer les pouvoirs des gardiens (P1)

**À faire**

Avec P, essaie Sylve près de cultures et d’un œuf, puis hors de portée. Essaie Nacré près d’un vide et Zénith à pied puis en selle. Compare les niveaux de complicité disponibles.

**Résultat attendu**

Sylve fait mûrir les cultures sans toucher à l’œuf. Nacré crée un pont de 9 à 18 blocs. Zénith accélère en selle pendant 12 à 24 secondes selon le niveau.

*Sans culture éligible, Sylve ne doit pas consommer sa recharge.*

Verdict et observation — …

### V11 · Faire passer Blizzard au rang Champion (P0)

**À faire**

Ouvre U et relève l’entraînement de Blizzard et d’Éclipse. Si Blizzard est adulte et sous le seuil, choisis-le, monte avec H et vole jusqu’à atteindre 250 m cumulés. Descends puis rouvre U. Vérifie aussi le second hybride.

**Résultat attendu**

Chaque hybride a son propre compteur. À partir de 250 m de vol, sa fiche indique Champion. L’entraînement de l’un ne remplit pas le compteur de l’autre.

*Le dernier contrôle de Blizzard restait ouvert. Si tu préfères une autre paire, les hybrides éligibles sont Sirocco, Blizzard, Comète, Obsidienne, Éclipse et Boréal.*

Verdict et observation — …

### V12 · Débloquer l’offrande du diamant (P0)

**À faire**

Dans un monde d’essai, installe deux hybrides Champions, par exemple Blizzard et Éclipse, à 16 blocs maximum chacun d’un troisième nid libre. En Aventure, prévois un diamant. Clic droit sur le nid vide, puis sélectionne Légende. Compare avec un seul parent éligible. Si tu veux obtenir l’œuf, réunis les deux parents et confirme une fois.

**Résultat attendu**

Avec un seul parent éligible, le bouton est grisé. Avec les deux Champions et le diamant, « Offrir 1 diamant » est actif. Une confirmation installe un œuf d’Arc-en-ciel. Seule l’Aventure dépense un diamant.

*Sylve et Nacré sont les gardiens de Zénith. Pour valider la dépense, utilise un monde de test sans Arc-en-ciel. Si tu t’arrêtes avant l’offrande, note À revoir.*

Verdict et observation — …

### V08 · Construire puis modifier un plan (P0)

**À faire**

Ouvre O, choisis le belvédère, prévisualise en 3D et tourne avec N. Clic droit pour fixer, clic gauche pour déplacer. Teste un emplacement invalide puis un emplacement libre avec Entrée.

**Résultat attendu**

La prévisualisation annonce les obstacles. Déplacer ne casse aucun bloc. Confirmer construit le plan une seule fois sans dépense lors du refus.

*Vérifie que la première frappe après la sortie du plan demande un nouveau clic.*

Verdict et observation — …

### V09 · Récolter et suivre une quête (P1)

**À faire**

Avec une houe, sélectionne du blé via G, sème sur la terre, arrose puis récolte. Dans Y, suis une quête disponible et réclame sa récompense une fois terminée.

**Résultat attendu**

Une pousse mûre fournit trois unités. L’étoile et la récompense ne peuvent pas être récupérées deux fois.

Verdict et observation — …

### V10 · Explorer avec le carnet L (P1)

**À faire**

Dans L, choisis un site présent, utilise Indice et rejoins le coffre. Observe la carte avant et après ouverture, puis reprends le monde.

**Résultat attendu**

La proximité révèle le lieu. Le coffre donne un sceau, le site terminé devient doré et son état persiste.

*Les expéditions sont distinctes des trois sanctuaires.*

Verdict et observation — …

### 32-P0-24 · Relier quête, construction et refuge (P0)

**À faire**

Refaire une mission de village, une énigme et l’ouverture du coffre, poser un plan et revenir au refuge.

**Résultat attendu**

Les fonctions de la 0.26 restent accessibles en solo. Les touches F1 et F2 ne les détournent pas à distance des machines.

*Profite des essais V01 à V10 pour observer les conflits de raccourcis. Ne rejoue que les étapes non observées.*

Verdict et observation — …

## Unity et Windows

Unity 6000.6.3f1 · Windows 64 bits · URP 17.6.0 · Les essais de cette section nécessitent le moteur ou le Player.

### URP01 · Vérifier URP après l’import (P0)

**À faire**

Ouvre le projet avec Unity 6000.6.3f1 et attends la fin de l’import et de la compilation. Hors mode Play, vérifie Edit → Project Settings → Graphics → Default Render Pipeline, puis le niveau actif dans Quality. Lance Assets/Valcraft.unity et entre dans un monde.

**Résultat attendu**

ValcraftURP est assigné. Aucun réglage de qualité incompatible ne prend la main. Le menu v0.36.3, le terrain et l’eau apparaissent sans matériaux roses ni erreur « URP is not configured ».

*Si le champ est vide, lance Valcraft → Configurer URP hors mode Play. Note si la création a été automatique ou manuelle. Si le menu manque ou si l’erreur persiste, conserve la première erreur rouge de la Console. Le fichier attendu est Assets/ValcraftRendering/ValcraftURP.asset.*

Verdict et observation — …

### 32-P0-01 · Compiler et lancer les cinq suites (P0)

**À faire**

Vérifie v0.36.3 dans le menu. Projet fermé dans Unity, lance BUILD-AND-TEST-036.cmd à la racine. Avec un Player 0.36.3 déjà recompilé, TEST-036.cmd rejoue les cinq suites.

**Résultat attendu**

Le script termine sans erreur. Vérifie VALCRAFT WINDOWS BUILD 036 PASSED après compilation et le message CHECK PASSED pour WORLDGEN, TRAIL, LAN, TIDES et COOP. Chaque suite doit sortir avec le code 0, sans erreur C# ni shader.

*Dans Build, vérifie 0363-Sac.png, 0363-Complete.png, 0363-Compacte.png, 0363-Ballon.png et 0363-Discrete.png. Les lanceurs conservent le suffixe 036.*

Verdict et observation — …

### W01 · Reprendre un monde de la série 0.36 (P0)

**À faire**

Dans Mes mondes, ouvre une partie 0.36, 0.36.1 ou 0.36.2 connue. Relève sa graine, un repère de terrain, un bâtiment et le contenu du sac. Pose un bloc témoin sur un emplacement libre. Utilise F5, relance et rouvre ce monde.

**Résultat attendu**

Tu retrouves la graine, le terrain, la construction, le bloc témoin et les quantités attendues dans la même sauvegarde de Mondes-036.

*Les mondes antérieurs à la 0.36 restent séparés. Si tu n’as aucun monde 0.36, indique « Bloqué » pour la reprise entre versions.*

Verdict et observation — …

### 32-P1-11 · Observer les performances en session longue (P1)

**À faire**

Alterner ponton, épave, mine, forêt et village pendant 20 minutes. Observer F3 et le Profiler.

**Résultat attendu**

Noter les temps de trame, mémoire et secteurs. Examiner toute croissance persistante ou chute répétable.

*En 3 440 × 1 440, relève pour chaque passage le profil, les FPS, le temps de trame, la mémoire si disponible et les secteurs en attente. Restaure les réglages après mesure.*

Verdict et observation — …

### W02 · Comparer sept scènes fixes (P1)

**À faire**

Après chargement, mesure 60 s par vue. Quai au soleil en Ultra sans puis avec rayons, même quai en Ultra+ avec rayons, épave en Ultra+, mine en Ultra, forêt sous la pluie en Équilibré, vol à deux en Ultra.

**Résultat attendu**

Pour chaque scène, relève les FPS moyens, la trame maximale en ms et la mémoire disponible. Une chute reproductible ou une croissance continue est à documenter.

*Compare à réglages constants de synchronisation et de limite d’images. Le vol à deux dépend du LAN. Aucun seuil arbitraire de FPS.*

Verdict et observation — …

## Coopération LAN

Player 0.36.3 · LAN-036.cmd · H/A pour héberger, I/A pour rejoindre. Utilise le même code et la même graine sur les deux postes. F12 quitte la session.

### L00 · Essayer deux fenêtres sur le même PC (P0)

**À faire**

Lance deux fois LAN-036.cmd avec 127.0.0.1. Démarre H puis A dans la première fenêtre et I puis A dans l’autre. Avec Échap, libère la souris pour passer de l’une à l’autre.

**Résultat attendu**

Les deux fenêtres sont connectées avec les bons rôles. Chaque joueur voit le compagnon et les deux sacs.

*Ce test local est séparé du cas à deux PC. Choisis une autre graine pour le test réel.*

Verdict et observation — …

### B09 · Comparer les deux barres en LAN (P0)

**À faire**

Dans les deux fenêtres de L00, active Complète chez l’hôte et Compacte chez l’invité. Récolte deux types de blocs chez l’hôte. Change sa sélection. Passe ensuite en Complète chez l’invité et recommence de son côté.

**Résultat attendu**

Chacun voit dix cases, même si son sac est vide. Chaque joueur garde ses propres objets, ses quantités et sa sélection, quel que soit le profil.

*Vérifie aussi les deux catalogues en Créatif au cas 32-P0-22. F12 ferme une session réseau.*

Verdict et observation — …

### 32-P0-13 · Connecter deux ordinateurs (P0)

**À faire**

Sur deux PC du même réseau privé, lance LAN-036.cmd. L’hôte choisit H/A et l’invité I/A. Saisis la même IPv4 privée de l’hôte, le même code et la même graine sur les deux postes.

**Résultat attendu**

En Compacte, les deux écrans indiquent la connexion et les bons rôles. Chaque joueur peut changer son interface indépendamment. Terrain, avatars et sacs sont cohérents. Renseigne ce cas uniquement après l’essai sur deux machines.

*Réalise 32-P0-14 avec une autre graine vierge afin d’appliquer les changements chez l’hôte avant l’arrivée de l’invité. Compare les dix cases des deux joueurs en Complète. La sélection reste indépendante.*

Verdict et observation — …

### 32-P0-14 · Rejoindre une aventure déjà modifiée (P0)

**À faire**

Avant l’arrivée de l’invité, modifier le terrain, semer et vider un coffre. L’invité rejoint.

**Résultat attendu**

Il reçoit les modifications initiales, la culture et le coffre vide, sans duplication.

*Sur une graine neuve, laisse l’hôte agir avant de lancer l’invité.*

Verdict et observation — …

### 32-P0-15 · Prendre le dernier objet à deux (P0)

**À faire**

Placer un coffre et y déposer un seul objet, les deux joueurs pressent F2 simultanément. Vérifier avec I.

**Résultat attendu**

Une seule unité est récupérée au total. Les deux écrans montrent les mêmes stocks et le même coffre.

*Le stock cumulé des deux sacs et du coffre est la mesure de référence.*

Verdict et observation — …

### 32-P0-16 · Construire puis vider un coffre (P0)

**À faire**

Avec quatre planches, utiliser K puis poser et casser le coffre vide. Tenter la destruction d’un coffre rempli.

**Résultat attendu**

Coût correct, un seul objet récupéré à la destruction, coffre rempli préservé.

Verdict et observation — …

### 32-P0-17 · Partager le potager (P0)

**À faire**

Un joueur sème avec G et F4, l’autre arrose et récolte avec F4. Tenter une récolte anticipée et deux récoltes simultanées.

**Résultat attendu**

Mêmes stades et même sol. Trois produits au total pour une récolte. L’emplacement redevient libre.

Verdict et observation — …

### 32-P0-18 · Élever deux dragons indépendants (P0)

**À faire**

Attendre l’éclosion, donner trois repas avec J à un seul dragon. H, voler, puis échanger les rôles.

**Résultat attendu**

Seul le dragon adulte est montable. Les deux joueurs voient la bonne monture, chacun paie ses repas.

Verdict et observation — …

### 32-P0-19 · Partager la carte et la balise (P0)

**À faire**

Séparer les joueurs, ouvrir M, Tab pour dézoomer. L’invité utilise N, puis F1 et Suppr.

**Résultat attendu**

Carte dévoilée en commun, position distante et même repère. La suppression est commune.

Verdict et observation — …

### 32-P0-20 · Plonger et pêcher en duo (P0)

**À faire**

Rejoindre le port sur les deux postes avec P. Embarquer avec B, pêcher avec V, viser la même épave avec F1, plonger avec B puis C.

**Résultat attendu**

Les joueurs voient les barques, la récompense de pêche rejoint le bon sac. Le même coffre reflète chaque retrait.

Verdict et observation — …

### 32-P0-21 · Reprendre après fermeture de la session (P0)

**À faire**

F5 chez l’hôte puis F12 des deux côtés. Relancer dans les mêmes rôles avec la même graine et un nouveau code.

**Résultat attendu**

Positions, stocks, montures, cultures, terrain, carte et balise restaurés. Aucun fichier de monde solo modifié.

*Avant F5, replace une balise avec N et conserve une culture en cours.*

Verdict et observation — …

### 32-P0-22 · Séparer les sessions Créatif et Aventure (P0)

**À faire**

Démarre H/C et I/C avec LAN-036.cmd sur la même version. Ouvre I de chaque côté. Vole avec F, pose une porte puis un lit et regarde les deux moitiés sur les deux postes. Utilise la truelle sur un support libre. Relance ensuite H/A et I/A.

**Résultat attendu**

Chacun dispose de 49 objets et 16 outils, avec dix cases fixes. Les deux joueurs voient la même construction. La session Créatif reste temporaire et l’Aventure conserve ses réserves.

*Les deux postes doivent être en 0.36.3. Les cultures et les animaux restent hors du Créatif temporaire. Vérifie le refus d’une modification sur un site protégé.*

Verdict et observation — …

### 32-P1-06 · Refuser des paramètres incompatibles (P1)

**À faire**

Invité avec mauvais code, mauvais mode ou mauvaise graine, puis avec les bonnes valeurs.

**Résultat attendu**

Les mauvais paramètres ne donnent pas accès à la partie. Le bon invité rejoint l’hôte en attente.

*Teste les erreurs une par une. Si un ancien Player 0.34 est disponible, vérifie aussi le refus de cette version. Protocole actuel 36001.*

Verdict et observation — …

### 32-P1-07 · Interrompre puis rétablir la connexion (P1)

**À faire**

Couper la connexion pendant une action, poursuivre chez l’hôte, sauvegarder et relancer les deux Players.

**Résultat attendu**

L’invité cesse de modifier le monde. L’état enregistré par l’hôte est repris.

*Utilise une partie de test. L’hôte doit pouvoir poursuivre même après le départ de l’invité.*

Verdict et observation — …

### 32-P1-08 · Empêcher une double ouverture de la sauvegarde (P1)

**À faire**

Ouvrir deux hôtes locaux sur la même graine.

**Résultat attendu**

Le second ne peut pas écraser le fichier du premier. Après fermeture, une relance normale reste possible.

Verdict et observation — …
