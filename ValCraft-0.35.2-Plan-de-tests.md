# ValCraft 0.35.2 · Plan de tests

**Reprise au test 12.13 · Renommer Azur**

Dans le carnet J, choisis Renommer, saisis un autre prénom, valide avec Entrée et rouvre J. Le prénom doit changer sans modifier la croissance ni la complicité. Attends le verdict avant de passer au foulard du 12.12.

## Où nous en étions

Le dernier parcours guidé se déroulait dans « Essai 42 », en Créatif, graine 42, profil Ultra+, sur la 0.32. La dernière validation était la caresse en 12.11. Les observations historiques ne valent pas validation dans la 0.35.2.

| Repère | Sujet | État à la pause |
| --- | --- | --- |
| 1 à 5 | Démarrage et déplacement | Compilation, menu, Créatif, création du monde et déplacements parcourus en 0.32. La compilation de la 0.35.2 reste à valider. |
| 6 à 9 | Blocs, sac et lumière | Casse trop uniforme, sac peu clair et grottes trop lumineuses sans lanterne. La lanterne éclairait bien. Rejouer les cas C, I et G. |
| 10.1 à 10.6 | Carte | Repère jaune placé puis effacé. Sa position gênait le centre de la vue. Contrôler sa lisibilité en déplacement. |
| 11.1 à 11.13 | Biomes et voyages | Parcours déjà effectué. Comparer les graines, le guidage et les points d’arrivée. La fluidité était bonne, le rendu Ultra et Ultra+ restait décevant. |
| 12.1 à 12.11 | Azur | Œuf obtenu, dragon nourri et monté. Adulte, Champion, 40/100 de complicité, 556 m relevés en vol. Vent des cimes rapide. Caresse confirmée par « Azur se blottit contre toi ». |
| 12.12 | Foulard rouge | Observation incomplète à cause de l’angle de caméra. À revoir à pied, après le renommage. |
| 12.13 | Renommage | Point de reprise convenu. Aucun résultat enregistré. Le prénom de test est libre. |

## Préparer la reprise

**Version et monde**  
Dans Unity 6000.6.3f1 sous Windows 64 bits, ouvre Assets/Valcraft.unity, puis Play. Vérifie v0.35.2 au menu. Utilise de préférence un monde de test 0.35 contenant déjà un dragon éclos.

**Si Azur est absent**  
La sauvegarde « Essai 42 » de la 0.32 reste séparée. Si tu as déjà un monde 0.35 à conserver, laisse-le intact. Crée « Essai 352 » en Créatif, graine 42. Appuie sur F pour voler, puis J → Me guider vers le nid. Vise l’œuf turquoise de près, clic droit, puis attends 20 secondes en jeu, menus fermés. Le renommage est possible dès l’éclosion.

**Pour les essais suivants**  
Pour obtenir un adulte, donne trois repas via J, avec 10 secondes de jeu entre les repas. Dans E, fabrique une houe. Avec G, choisis le blé puis sème au clic droit sur une prairie. Une récolte mûre fournit trois portions. Pour le foulard, atteins 20 points avec les soins, les repas ou le vol. Deux caresses espacées de 18 secondes et trois repas suffisent pour Azur.

**Consigner un essai**  
Donne un résultat pour le test courant avant de passer au suivant. Si la vue est insuffisante, choisis « À revoir ». Si un prérequis manque, indique « Bloqué » avec sa cause. Réserve « OK » aux résultats entièrement observés.

**Signaler un problème**  
Note le numéro, la version, le mode, la graine, les coordonnées, le profil vidéo, les gestes et le résultat. Joins si utile une capture ou la première erreur Unity. En LAN, précise le rôle et masque l’adresse et le code.

## Parcours

90 fiches à suivre une par une. Les 36 scénarios du plan 0.32 gardent leur numéro avec le préfixe 32-. Les tests de durée de la 0.33 sont remplacés par des nombres de coups. Le maintien sert uniquement à détecter une répétition indésirable. Les cas P0 sont prioritaires, les P1 approfondissent les limites et le confort.

| Étape | Fiches | Premier cas |
| --- | --- | --- |
| Reprise avec Azur | 8 | 12.13 |
| Casse par coups | 15 | C01 |
| Interface et mondes | 8 | I01 |
| Lumière et horizon | 7 | G01 |
| Le lac des aurores | 7 | N01 |
| Mer et pêche | 7 | 32-P0-03 |
| Machines et construction | 9 | 32-P0-07 |
| Villages, refuge et vie du monde | 11 | V01 |
| Windows et endurance | 4 | 32-P0-01 |
| Coopération LAN | 14 | L00 |

## Repères de casse en solo

| Matériau | Main ou outil inadapté | Outil adapté | Avec cet outil |
| --- | --- | --- | --- |
| Terre, prairie, sable, neige | 2 | Pelle | 1 |
| Feuillage, laine, treillis | 2 | Cisailles | 1 |
| Glace et givre | 3 | Pioche | 1 |
| Cèdre, planches, coffre vide | 4 | Scie | 2 |
| Ardoise, briques, pierre solaire | 6 | Pioche | 2 |
| Gemmes et magma | 8 | Pioche | 3 |

Le clic gauche vise un seul bloc. Sur une zone compatible, le clic droit exige un coup de plus que le bloc seul avec cet outil. Changer de cible, changer d’outil ou ouvrir un menu annule la série. Relâcher ne l’annule pas. Les commandes du LAN restent distinctes.

## 1 · Reprise avec Azur

Solo • Dragon éclos • 12.13 en premier, puis retour au foulard resté en suspens.

### 12.13 · Renommer Azur (P0)

Ouvre J → Renommer. Saisis un prénom différent, par exemple « Noroît ». Appuie sur Entrée, ferme le carnet puis rouvre-le avec J.

**Résultat attendu**  
Le nouveau prénom apparaît dans le carnet. L’âge, les repas et la complicité restent identiques.

Note le prénom avant et après. Tu pourras lui rendre son prénom initial après le contrôle de sauvegarde.

- [ ] Verdict et observation — À tester

### 12.12 · Distinguer le foulard rouge (P0)

À pied et de jour, ouvre J → Complicité. Avec au moins 20 points, utilise Changer pour afficher « Foulard rouge ». Reviens au carnet et clique sur Appeler près de moi. Observe son cou de trois quarts. Compare avec « Sans accessoire » au même endroit.

**Résultat attendu**  
Un tissu rouge se distingue sur le cou du modèle en jeu uniquement quand le foulard est équipé.

Le portrait du carnet ne suffit pas. Si l’angle gêne encore, garde « À revoir » et prends deux captures. Le rappel dure environ huit secondes à proximité.

- [ ] Verdict et observation — À revoir

### D01 · Retrouver le prénom après une relance (P0)

Remets le foulard si disponible. Appuie sur F5, quitte la partie puis relance le jeu. Dans Mes mondes, ouvre la même partie et consulte J.

**Résultat attendu**  
Le prénom choisi en 12.13, la croissance, la complicité et l’accessoire sélectionné sont conservés.

Note le nom de la partie. Tu peux ensuite remettre « Azur ».

- [ ] Verdict et observation — À tester

### D02 · Descendre avec le suivi coupé (P0)

Avec un adulte, vérifie dans J que le bouton indique « Suivi coupé • Activer ». Ferme J. Monte avec H, atterris et descends avec H. Utilise ensuite Appeler près de moi à pied et reste à proximité.

**Résultat attendu**  
Le dragon se repose quand tu descends. Il reste dans le carnet, revient à l’appel puis se retire après environ huit secondes.

La disparition après la descente avait été signalée. Note séparément si le réglage te paraît compréhensible.

- [ ] Verdict et observation — À tester

### D03 · Descendre avec le suivi actif (P0)

Active le suivi dans J, refais un court vol et descends au sol. Marche une vingtaine de blocs sur terrain dégagé, puis regarde derrière toi et à gauche.

**Résultat attendu**  
Le dragon revient près de toi puis te suit durablement. Il ne disparaît pas après la visite de huit secondes.

Note l’état du bouton et la distance à laquelle le compagnon disparaît, le cas échéant.

- [ ] Verdict et observation — À tester

### D04 · Contrôler la saisie du prénom (P1)

Ouvre Renommer. Tape un prénom et annule avec Échap. Recommence avec des espaces seuls, puis avec quinze lettres.

**Résultat attendu**  
Annuler et saisir un nom vide conservent le nom valide. La saisie se limite à quatorze caractères.

Remets ensuite le prénom voulu.

- [ ] Verdict et observation — À tester

### D05 · Vérifier le compteur de soins (P1)

Sur un nouveau dragon Aurore à pied, caresse-le puis ouvre J → Complicité. Essaie immédiatement Jouer, puis attends 18 secondes en jeu et recommence.

**Résultat attendu**  
Le premier soin indique « 1 interaction ». Le second est indisponible pendant le délai. Une fois disponible il ajoute une seule interaction et le dragon bat des ailes.

Si ce dragon a déjà reçu plusieurs soins, réserve le contrôle du singulier au prochain monde.

- [ ] Verdict et observation — À tester

### D06 · Reprendre le vol de Champion (P1)

Avec un adulte, relève les mètres et les pouvoirs dans J → Complicité. Vole avec H, active P en selle, atterris et compare les compteurs.

**Résultat attendu**  
L’accélération est temporaire, la distance augmente avec le déplacement et le pouvoir réussi est compté une seule fois. La caméra revient à la première personne après la descente.

Note aussi si Vent des cimes reste maîtrisable dans un virage.

- [ ] Verdict et observation — À tester

## 2 · Casse par coups

Solo • Créatif • Échap doit afficher « Casse par coups ». X range l’outil. Le stock exact se lit avec I, même pour les blocs illimités.

### C01 · Deux clics sur la terre (P0)

Pose un bloc de terre au clic droit. Note sa quantité dans I puis ferme le sac. Vise le bloc à main nue. Clique une fois, relâche, attends cinq secondes sans bouger, puis clique encore.

**Résultat attendu**  
Au premier coup, une case sur deux s’allume et les fissures restent visibles. Le deuxième clic casse le bloc et ajoute exactement une terre au sac.

N’ouvre pas le sac entre les deux clics. Le menu interrompt la série.

- [ ] Verdict et observation — À tester

### C02 · Maintenir ne produit qu’un coup (P0)

Place deux ardoises dans l’axe du viseur, l’une derrière l’autre. Sans outil, maintiens le clic gauche dix secondes sur la première, puis relâche.

**Résultat attendu**  
Un seul son de frappe, une seule animation, quelques éclats et un segment sur six. Les deux blocs restent en place.

Garde le viseur sur la même ardoise pour C03.

- [ ] Verdict et observation — À tester

### C03 · Finir sans entamer le bloc suivant (P0)

À partir de 1/6, clique encore cinq fois rapidement. Garde le bouton enfoncé au cinquième clic. Si la série a été interrompue, recommence avec six clics.

**Résultat attendu**  
La première ardoise casse au sixième coup. Le bloc arrière reste sans fissure et une seule ardoise rejoint le stock.

Note si les frappes suivent le rythme de tes clics et si le geste, les sons et les éclats te paraissent satisfaisants.

- [ ] Verdict et observation — À tester

### C04 · Comparer la pioche et la pelle (P0)

Dans E → Récolte, fabrique une pioche avec 3 ardoises et 1 cèdre puis une pelle avec 1 ardoise et 2 planches. Avec T ou I, équipe la pioche. Frappe au clic gauche une ardoise puis une terre. Recommence avec la pelle sur des blocs neufs.

**Résultat attendu**  
Pioche sur ardoise et terre, 2 et 2 coups. Pelle sur ardoise et terre, 6 et 1. Chaque clic gauche ne touche qu’une cible.

Si besoin en Créatif, pose les matériaux de départ et récolte-les pour remplir la réserve de fabrication.

- [ ] Verdict et observation — À tester

### C05 · Tester le bois et le feuillage (P1)

Compare deux cèdres, d’abord avec X puis avec la scie. Compare deux blocs de feuillage, d’abord avec X puis avec les cisailles. Utilise uniquement le clic gauche.

**Résultat attendu**  
Cèdre en 4 coups à la main et 2 à la scie. Feuillage en 2 coups à la main et 1 aux cisailles.

Le clic droit agit sur une zone.

- [ ] Verdict et observation — À tester

### C06 · Tester la glace et les filons (P1)

Teste deux blocs de glace puis deux gemmes de même type, à la main puis à la pioche. Pour trouver une gemme, utilise K → Entrer dans la mine.

**Résultat attendu**  
Glace en 3 coups à la main et 1 à la pioche. Rubis, saphir, améthyste ou diamant en 8 coups à la main et 3 à la pioche.

Vérifie aussi que la glace et la roche ont un son distinct.

- [ ] Verdict et observation — À tester

### C07 · Changer de cible ou d’outil (P0)

Frappe cinq fois une ardoise à la main, vise une autre case, reviens et clique une fois. Puis équipe la pioche et donne un coup sur cette même ardoise.

**Résultat attendu**  
Le retour à la cible donne 1/6. Le premier coup de pioche donne 1/2. Le bloc reste intact et aucun objet n’est crédité.

- [ ] Verdict et observation — À tester

### C08 · Distinguer le changement d’interface de la pause (P0)

À main nue, frappe une ardoise deux fois. Sans quitter le bloc des yeux, maintiens Alt gauche, relâche, puis utilise Retour arrière. Donne un troisième coup. Ouvre I, ferme le sac et clique sur la même case. Recommence avec Échap puis Reprendre.

**Résultat attendu**  
La jauge reste à 2/6 pendant les changements d’interface et passe à 3/6 au clic. Le sac et la pause annulent la série, sans coup à la fermeture. Le clic suivant redémarre à 1/6.

En mode Discrète, attends que la barre disparaisse. La jauge de frappe doit rester visible.

- [ ] Verdict et observation — À tester

### C09 · Récolter une zone à la pioche (P0)

Sur un mur isolé de 3 × 3 en ardoise, note le stock initial et vise la case centrale. Donne un clic gauche puis un clic droit maintenu. Relâche et donne encore deux clics droits.

**Résultat attendu**  
Le premier clic droit repart à 1/3 et le maintien ne change rien. Le deuxième laisse le mur entier. Le troisième retire les neuf blocs et le stock augmente de neuf.

Le contour doit annoncer la zone avant validation. Contrôle le journal Y si la quête est disponible.

- [ ] Verdict et observation — À tester

### C10 · Protéger un coffre plein (P0)

Dépose un objet dans un coffre, ferme-le et frappe suffisamment pour le casser. Rouvre-le au clic droit. Vide-le puis casse-le à la main.

**Résultat attendu**  
Le coffre plein résiste et garde son contenu. Une fois vide, il casse en quatre coups et restitue un seul coffre.

- [ ] Verdict et observation — À tester

### C11 · Démonter un objet en deux parties (P1)

Pose une porte ou un lit. Frappe toujours la même moitié à la main. Vérifie l’autre moitié et la quantité en réserve.

**Résultat attendu**  
Les deux moitiés disparaissent ensemble au quatrième coup. Un seul objet est récupéré.

Recommence en visant l’autre moitié.

- [ ] Verdict et observation — À tester

### C12 · Vérifier la casse instantanée (P0)

En Créatif, passe à Casse instantanée dans Échap. Maintiens le clic gauche sur deux blocs alignés. Relance le jeu et vérifie le réglage.

**Résultat attendu**  
Le premier bloc casse dès le clic. Le suivant reste intact tant que tu ne recliques pas. Le réglage est conservé.

Laisse ce mode actif pour C13.

- [ ] Verdict et observation — À tester

### C13 · Distinguer Aventure et Créatif (P0)

Avec le mode instantané mémorisé en Créatif, ouvre un monde Aventure de test, par exemple « Récif 352 », graine 42. Sans outil, frappe une ardoise.

**Résultat attendu**  
En Aventure, il faut toujours six clics. Une seule ardoise rejoint le sac. Le réglage de casse instantanée est absent du menu.

De retour en Créatif, rétablis Casse par coups pour la suite.

- [ ] Verdict et observation — À tester

### C14 · Préserver un support et le fond du monde (P1)

Sur un monde de test, frappe le support d’un mécanisme installé puis vise une case du fond à Y = 0 si elle est accessible. Essaie aussi la zone avec une pioche sur une surface protégée.

**Résultat attendu**  
Aucun bloc protégé ne disparaît et aucune ressource correspondante ne rejoint le sac. Une zone contenant une case protégée reste entière.

À faire avec les mécanismes. Note séparément chaque protection effectivement vérifiée.

- [ ] Verdict et observation — À tester

### C15 · Juger le rythme en situation réelle (P1)

Creuse un passage en ardoise de deux blocs de haut et cinq de long avec la pioche au clic gauche. Teste aussi une face au sol puis au plafond.

**Résultat attendu**  
Les dix ardoises demandent vingt frappes réussies. Les fissures suivent la face visée. Aucun bloc voisin ne casse seul.

Note les clics perdus et ton ressenti, par exemple trop lent, agréable ou fatigant. Le ressenti peut rester négatif même si le compte est juste.

- [ ] Verdict et observation — À tester

## 3 · Interface et mondes

Retours de la 0.32 • Contrôles ciblés après les changements de la 0.33 à la 0.35.2.

### I01 · Comparer les trois affichages (P0)

En Créatif, à pied, sélectionne Compacte dans Échap. Vise la terre. Maintiens Alt gauche, puis relâche. Utilise Retour arrière pour passer à Discrète, tourne la molette et attends deux secondes. Passe à Complète, puis à Compacte. Bascule F3 et relance le jeu.

**Résultat attendu**  
En Compacte, le viseur et cinq blocs restent affichés. Aucun grand objet ni nom de terrain au repos. En Discrète, la barre apparaît au changement de sélection puis s’efface. Alt gauche montre temporairement les mêmes aides que Complète. Le profil est mémorisé et F3 reste indépendant.

Vérifie E, O, I, J et L dans les trois modes. Les icônes de Plans et Carnet doivent être visibles en affichage complet. Note le mode que tu préfères.

- [ ] Verdict et observation — À tester

### I02 · Choisir un bloc et un outil dans le sac (P0)

En Compacte, fais défiler les objets dans les deux sens, y compris du dernier au premier. Dans I, choisis un bloc puis une pioche. Range-la avec X. Dépose une unité et une pile dans un coffre, puis reprends-les.

**Résultat attendu**  
Jusqu’à cinq blocs disponibles, sans doublon. Le trait doré suit la sélection. La pioche porte un trait vert et disparaît avec X. Les quantités limitées correspondent au sac. Le total sac + coffre reste constant.

Essaie aussi un sac vide en Aventure puis un seul bloc. Il ne doit y avoir ni case fantôme ni icône en double.

- [ ] Verdict et observation — À tester

### I03 · Placer et effacer le repère jaune (P0)

Dans M, clique à gauche sur un point éloigné. Ferme M et tourne sur place. Avance vers la cible. Rouvre M, change d’échelle avec Tab, puis fais un clic droit sur la carte.

**Résultat attendu**  
La direction change avec la rotation, la distance diminue en approchant et le guidage reste en haut, sans masquer le viseur. La suppression retire le repère.

- [ ] Verdict et observation — À tester

### I04 · Retrouver les cinq biomes (P1)

Dans M → Biomes et voyages, choisis une destination encore inconnue. Place le repère, rejoins-la et essaie ensuite Voyager ici. Répète progressivement pour les cinq destinations.

**Résultat attendu**  
Le voyage se débloque après découverte. Les cinq arrivées sont praticables et cohérentes avec le lieu annoncé.

Note les coordonnées pour désert, volcan, neige, forêt et îles. Le Royaume enneigé sert aussi au cas N01.

- [ ] Verdict et observation — À tester

### 32-P0-02 · Comparer les graines et les sauvegardes (P0)

Crée deux mondes de graine 42, un avec -1 et deux sans graine. Compare M et les coordonnées des épaves dans F1. Pose un bloc témoin sur un seul des deux mondes 42 et ouvre l’autre.

**Résultat attendu**  
Les deux 42 ont le même terrain naturel et les mêmes épaves, mais le bloc témoin reste propre au premier monde. Les tirages consécutifs donnent des graines distinctes. Chaque départ est sec et dégagé.

Utilise un Créatif et un Aventure pour les deux mondes 42. Relève X et Z dans F1 avant d’ouvrir les coffres.

- [ ] Verdict et observation — À tester

### I05 · Vérifier la saisie des graines (P1)

Dans Nouvelle partie, saisis des lettres, 0, puis 2147483648. Vérifie enfin −1 en utilisant le tiret normal du clavier.

**Résultat attendu**  
Les lettres sont ignorées. Les valeurs 0 et hors limites sont refusées. La graine -1 est acceptée.

Un champ vide déclenche un tirage aléatoire.

- [ ] Verdict et observation — À tester

### I06 · Contrôler le menu et la reprise (P1)

Avec des mondes existants, compare Continuer, Nouvelle partie et Mes mondes. Si un profil vierge est déjà disponible, regarde aussi le premier lancement.

**Résultat attendu**  
Le menu permet de choisir la bonne partie, sans écrasement. Sans sauvegarde, une seule action de création est proposée.

Ne supprime aucune sauvegarde pour cet essai. Si le premier lancement est inaccessible, note-le.

- [ ] Verdict et observation — À tester

### 32-P1-09 · Vérifier les menus sur écran large (P1)

Tester 1 280 × 720, 1 920 × 1 080 et 3 440 × 1 440. Examiner F1, le sac, la carte, le menu graphique, les trois modes à pied, en vol et en selle.

**Résultat attendu**  
Aucun bouton hors écran, texte lisible, viseur centré à pied et zones cliquables alignées. En selle, les rappels de touches apparaissent avec Alt gauche et s’effacent au relâchement en mode Compacte.

Commence par le 3 440 × 1 440. Si une résolution est indisponible, indique celle qui manque.

- [ ] Verdict et observation — À tester

## 4 · Lumière et horizon

Comparaison 0.34 et 0.35 • Même graine 42, même position, cadrage, météo et heure aussi proches que possible. F3 affiche les mesures.

### G01 · Évaluer une grotte sans lanterne (P0)

Creuse sous une épaisseur de roche une galerie avec deux virages. Éloigne-toi de l’entrée et des blocs lumineux. Observe l’entrée, le premier coude et le fond sans lanterne.

**Résultat attendu**  
Le fond est nettement plus sombre que l’entrée. La transition est progressive. Un arbre en surface ne doit pas plonger le joueur dans la même obscurité.

Prends une capture du fond. Note si tu pourrais y jouer sans jamais fabriquer de lanterne.

- [ ] Verdict et observation — À tester

### G02 · Isoler l’effet de la lanterne (P0)

Depuis le même point, pose une lanterne solaire au fond, puis retire-la. Compare les trois vues, sans modifier le profil ni l’heure si possible.

**Résultat attendu**  
Le mur proche s’éclaire localement, les détails restent visibles, puis la luminosité revient au niveau initial.

Dans E, une lanterne demande 2 planches et 1 pierre solaire. Conserve les vues avant, pendant et après.

- [ ] Verdict et observation — À tester

### 32-P0-23 · Comparer les rayons en surface et en profondeur (P0)

En Ultra puis Ultra+, observer la lisière avec le soleil devant soi et alterner Rayons volumétriques. Descendre dans la mine et plonger.

**Résultat attendu**  
Éclairage dépendant des ombres, transition de grotte, poussières, caustiques et visibilité sous l’eau. Aucune surface rose ni zone noire permanente.

Prends deux vues identiques avec puis sans rayons. Sépare ton appréciation visuelle du constat technique.

- [ ] Verdict et observation — À tester

### G03 · Survoler la côte en Ultra et Ultra+ (P0)

Après stabilisation des secteurs, survole le même littoral en Ultra puis Ultra+. Fais un demi-tour rapide en vol avec F ou utilise Vent des cimes en selle.

**Résultat attendu**  
En Ultra+, l’horizon va plus loin. La vue ne présente ni trou durable, ni paroi manquante, ni voile opaque en altitude. La file de secteurs redescend à l’arrêt.

L’Ultra vise 8 secteurs de rayon et l’Ultra+ 14. Note les à-coups, le temps de trame et la file de secteurs, sans imposer de seuil de FPS.

- [ ] Verdict et observation — À tester

### G04 · Observer les nuages et la végétation (P1)

Au coucher du soleil, observe le ciel puis les hautes herbes, roseaux et feuillages proches. Compare le vent et les détails activés puis coupés.

**Résultat attendu**  
Le relief des nuages, les mouvements des végétaux et leurs ombres restent cohérents. Aucun scintillement persistant ni découpage évident.

Indique si le gain de qualité est perceptible à distance normale. À la cascade, observe le raccord avec le bassin et vérifie que tu peux nager puis passer sous l’arche.

- [ ] Verdict et observation — À tester

### G05 · Comparer les vagues et les reflets (P1)

Depuis la rive puis en altitude, compare l’eau en Ultra et Ultra+ avec les détails et l’eau avancée. Coupe uniquement les reflets, puis réactive-les.

**Résultat attendu**  
Vagues et réfraction restent lisibles. Les reflets des objets visibles à l’écran changent avec l’option en Ultra+. Ils disparaissent naturellement en sortie de champ.

Reproduis sur une rive fixe, sans changer l’angle entre deux réglages.

- [ ] Verdict et observation — À tester

### 32-P1-10 · Comparer les quatre profils (P1)

Comparer les quatre profils dans le même monde, à heure et météo proches. Désactiver eau, vent, reflets, ambiance puis rayons séparément.

**Résultat attendu**  
Les options agissent indépendamment. Classique coupe le volume, Ultra+ utilise la réfraction quand les prérequis sont actifs.

Relance après avoir choisi Ultra. Vérifie aussi que les options conservées correspondent au dernier réglage.

- [ ] Verdict et observation — À tester

## 5 · Le lac des aurores

Nouveautés de la 0.35 • Graine 42 • Royaume enneigé • Enlever le vol et descendre de selle avant la glisse.

### N01 · Rejoindre le lac (P0)

Dans M → Biomes et voyages, sélectionne Royaume enneigé. Rejoins le repère en vol ou utilise le voyage déjà débloqué. Observe la rive sud et les sapins.

**Résultat attendu**  
L’arrivée est enneigée et libre. Le lac est accessible à pied et la surface gelée porte le personnage.

Vérifie aussi le retour après un voyage vers une autre région.

- [ ] Verdict et observation — À tester

### N02 · Mesurer la glisse (P0)

Sur une ligne droite dégagée, marche environ une seconde sans Maj puis relâche. Compare avec la neige et une piste de glace posée à la main.

**Résultat attendu**  
Sur la glace, le personnage continue sur environ 3,5 blocs à vitesse de marche. Sur la neige, il s’arrête beaucoup plus vite.

Repère la distance avec des blocs sur le côté. La valeur de 3,5 est indicative.

- [ ] Verdict et observation — À tester

### N03 · Freiner, sauter et toucher un mur (P0)

Sur la glace, freine avec la direction opposée. Recommence en sautant, puis face à un mur et en rejoignant la neige.

**Résultat attendu**  
Le freinage raccourcit la glisse. Le personnage ne traverse pas le mur et ne repart pas seul après l’impact. Le sol normal rend le contrôle habituel.

- [ ] Verdict et observation — À tester

### N04 · Explorer la grotte nord (P0)

Depuis le lac, va au nord. Entre sous la voûte, suis la galerie ouest puis rejoins la chambre du coffre. Observe les pointes, les cristaux et les éclairages.

**Résultat attendu**  
Le trajet est franchissable. Le coffre s’ouvre et sa réserve permet un transfert. Aucun volume de roche ne bouche la progression.

- [ ] Verdict et observation — À tester

### N05 · Vérifier le coffre et le cristal après reprise (P0)

Note le stock, prends un objet du coffre et casse un cristal. Fais F5, quitte, reprends la même partie et reviens au même endroit.

**Résultat attendu**  
L’objet est crédité une seule fois. La réserve diminue d’autant. Le cristal retiré ne réapparaît pas.

- [ ] Verdict et observation — À tester

### N06 · Retirer et replacer une dalle de glace (P1)

En Ultra+, regarde une dalle de biais puis du dessus. Coupe et réactive les reflets. Casse la dalle puis repose-la.

**Résultat attendu**  
Les bulles et fissures de glace restent distinctes des fissures de casse. La couche réfléchissante disparaît avec la dalle et revient à la pose.

Comparer les faces supérieures uniquement.

- [ ] Verdict et observation — À tester

### N07 · Voir les aurores et la neige (P1)

De nuit claire en Ultra+, détails actifs, observe le ciel depuis le lac. Reviens par temps de neige. Inspecte ensuite les crêtes et les îles en vol.

**Résultat attendu**  
Deux rideaux d’aurore sont visibles dans les bonnes conditions. Les flocons correspondent au temps neigeux. Les crêtes et les îles restent praticables.

Si la météo ou la nuit manquent, garde le cas à revoir.

- [ ] Verdict et observation — À tester

## 6 · Mer et pêche

Ancien plan 0.32 • Aventure « Récif 352 » • F1 pour le port, F10 pour la barque et F12 pour la canne en solo.

### 32-P0-03 · Embarquer et revenir au ponton (P0)

En Aventure, rejoindre le ponton avec F1. Sur le quai, regarder vers le large puis F10, Z, Maj. Essayer de traverser le quai au retour.

**Résultat attendu**  
Embarquement sans fabrication, accélération, sillage si eau avancée, arrêt devant le quai.

- [ ] Verdict et observation — À tester

### 32-P0-04 · Rater puis réussir une prise (P0)

Lancer avec F12, ferrer trop tôt, laisser passer une touche puis réussir une prise. Troquer avec F1.

**Résultat attendu**  
Les deux échecs ne rapportent rien. Une prise donne une seule contrepartie et le panier est décrémenté.

Attends le signal « Ça mord ! » avant de ferrer. Compare le panier et le sac avant et après le troc.

- [ ] Verdict et observation — À tester

### 32-P0-05 · Plonger vers le coffre d’une épave (P0)

Choisir une épave dans F1, naviguer au repère. F10, C, clic droit au centre de la coque puis Espace.

**Résultat attendu**  
Repère et distance cohérents, poisson animé, coffre à Y = 9 contenant notamment un diamant, remontée libre.

- [ ] Verdict et observation — À tester

### 32-P0-06 · Revenir aux trois épaves (P0)

Explorer les trois épaves. Vider un coffre, laisser le second partiellement plein. F5, fermer et reprendre.

**Résultat attendu**  
Découvertes conservées. Aucun objet ne réapparaît. Le panier garde ses quantités.

Note les quantités avant de quitter. Une découverte et un transfert sont deux actions distinctes.

- [ ] Verdict et observation — À tester

### 32-P1-01 · Interrompre la pêche (P1)

Essayer de pêcher loin de l’eau, en vol et en plongée. S’éloigner après le lancer.

**Résultat attendu**  
Pas de prise indue. Une nouvelle ligne reste possible.

- [ ] Verdict et observation — À tester

### 32-P1-02 · Essayer un ponton occupé (P1)

Encombrer la case du ponton puis choisir le voyage. Tester aussi le départ face à la terre.

**Résultat attendu**  
Voyage refusé si la destination est occupée. La barque ne traverse pas la terre.

- [ ] Verdict et observation — À tester

### 32-P1-03 · Revenir sur un récif distant (P1)

Observer les bancs et récifs autour de chaque coque, parcourir une longue distance puis revenir.

**Résultat attendu**  
Pas de duplication visible des bancs, des coques ou des coffres.

- [ ] Verdict et observation — À tester

## 7 · Machines et construction

Ancien plan 0.32 • F1 → Mécanismes, clic droit sur le dessus du support, X pour terminer, F2 pour utiliser.

### 32-P0-07 · Alimenter une porte (P0)

En Créatif, F1 → Mécanismes. Poser en ligne levier, engrenage et porte, terminer avec X et activer avec F2.

**Résultat attendu**  
Voyant, rotation, ouverture et passage. Après extinction la porte bloque la marche.

Teste aussi la fermeture pendant que le personnage se trouve dans le passage. La porte doit attendre sa sortie.

- [ ] Verdict et observation — À tester

### 32-P0-08 · Couper un circuit en boucle (P0)

Former une boucle de quatre engrenages et alimenter deux côtés. Couper un levier puis le second, démonter un maillon.

**Résultat attendu**  
L’autre levier maintient le courant tant qu’un chemin subsiste. La boucle seule ne reste pas alimentée.

- [ ] Verdict et observation — À tester

### 32-P0-09 · Prendre un embranchement en wagonnet (P0)

Poser au moins huit rails, un coude et un embranchement. Monter avec F2, regarder vers la branche, descendre puis essayer une section alimentée.

**Résultat attendu**  
Virage continu, choix de voie, accélération locale, arrêt au terminus ou par F2.

- [ ] Verdict et observation — À tester

### 32-P0-10 · Monter et redescendre en ascenseur (P0)

Alimenter un ascenseur. Monter avec F2, passer sur un palier à six blocs, revenir puis redescendre. Essayer de bâtir dans la course.

**Résultat attendu**  
Le palier est accessible, la plateforme porte le joueur, retour au sol et volume protégé.

- [ ] Verdict et observation — À tester

### 32-P0-11 · Payer puis démonter une pièce (P0)

En Aventure, essayer de poser sans ressources, financer une pièce, tenter de superposer une autre puis démonter.

**Résultat attendu**  
Une seule dépense sur succès, aucun coût sur refus, une seule restitution.

Choisis une partie Aventure de test. Vérifie le coût affiché et le stock avant chaque action.

- [ ] Verdict et observation — À tester

### 32-P0-12 · Retrouver le circuit après relance (P0)

Sauvegarder un circuit alimenté et une voie, quitter complètement, rouvrir dans Mes mondes.

**Résultat attendu**  
Pièces, alimentation, supports et utilisation rétablis. L’autre monde reste indépendant.

- [ ] Verdict et observation — À tester

### 32-P1-04 · Refuser une implantation impossible (P1)

Essaie une porte sur toi, un ascenseur sous plafond et une voie sur un potager. Tente ensuite de casser un support déjà occupé à la main puis à la pioche.

**Résultat attendu**  
Implantations invalides refusées. Support préservé tant que la pièce existe.

Le maillet sert à construire. Utilise le clic gauche pour tenter de retirer le support et le clic droit pour vérifier la protection de la zone.

- [ ] Verdict et observation — À tester

### 32-P1-05 · Atteindre la limite de pièces (P1)

Poser 128 pièces, essayer une 129e, démonter puis réessayer.

**Résultat attendu**  
Limite respectée, le démontage libère une place.

- [ ] Verdict et observation — À tester

### 32-P1-12 · Alterner navigation et chantier (P1)

Jouer en solo, ouvrir F1 pendant une navigation, poser une voie, changer de monde et revenir plusieurs fois.

**Résultat attendu**  
Aucune barque fantôme, pièce dupliquée, ligne bloquée ou interface figée.

- [ ] Verdict et observation — À tester

## 8 · Villages, refuge et vie du monde

Reprise du parcours 0.26 inclus dans la 0.32 • Utilise les repères de la partie actuelle, les anciennes coordonnées peuvent avoir changé.

### V01 · Trouver les villages et préparer la livraison (P0)

En Aventure, vérifie le coffre au nord du départ et le cèdre huit blocs à l’est. Dans Tab, pose un repère pour Boisclair. Essaie F2 de loin puis près de Lina, sans le stock requis puis avec trois cèdres.

**Résultat attendu**  
Le personnage distant ne réagit pas. Le refus ne coûte rien. La livraison réussie prend trois cèdres, donne cinq pommes et débloque le voyage au sanctuaire une seule fois.

Au fil du parcours, vérifie les deux habitants de chaque village et les routes qui y mènent.

- [ ] Verdict et observation — À tester

### V02 · Vérifier le troc (P1)

Chez le marchand de chaque village, fais deux trocs. Compare le coût et le gain en Créatif et en Aventure. Essaie avec une quantité insuffisante ou un sac saturé.

**Résultat attendu**  
Les quantités réelles sont utilisées même en Créatif. Aucune dépense si la récompense ne peut pas être reçue.

- [ ] Verdict et observation — À tester

### V03 · Protéger puis résoudre un sanctuaire (P0)

Avant résolution, essaie de casser une rune, un mur et une grille, puis d’ouvrir le coffre. Active une bonne rune puis une mauvaise. Reprends la bonne suite, sauvegarde au milieu et recharge.

**Résultat attendu**  
Les blocs protégés ne rapportent rien. Une erreur remet la série à zéro. La série correcte en cours est conservée. Trois bonnes runes ouvrent le passage nord et celui de l’est.

- [ ] Verdict et observation — À tester

### V04 · Conserver les trois reliques (P1)

Termine Boisclair, Rochebrune et Clairval. Ouvre les coffres nord et les caches est, vide-les puis reviens après rechargement. Essaie aussi les portails sans aide. Pour les runes, lis Boisclair de gauche à droite, Rochebrune de droite à gauche et Clairval dans l’ordre 2, 3, 1.

**Résultat attendu**  
Une relique par sanctuaire. Les six passages restent ouverts et les coffres vidés restent vides. Les reliques ne sont pas attribuées deux fois.

Rochebrune demande 6 ardoises et Clairval 5 planches.

- [ ] Verdict et observation — À tester

### V05 · Obtenir Sylve et Nacré (P1)

À la cascade puis à la grotte, essaie F2 avant le seuil, avec une seule pomme puis avec deux. Choisis ensuite le compagnon dans U, attends l’éclosion puis nourris-le.

**Résultat attendu**  
Sylve exige une relique et Nacré deux. Deux pommes sont débitées une seule fois par œuf. Chaque adulte est montable après trois repas.

Vérifie les 14 fiches de U. Change ensuite de dragon puis reviens au premier après F5 et relance. Contrôle le prénom, le nid, la crête et l’accessoire de chacun.

- [ ] Verdict et observation — À tester

### V06 · Croiser les gardiens (P1)

Essaie un parent immature ou distant. Avec les trois reliques, installe Sylve et Nacré adultes à 16 blocs maximum du troisième nid libre. Utilise Croiser les parents.

**Résultat attendu**  
Un prérequis manquant bloque l’action. Quand ils sont tous remplis, un seul œuf de Zénith apparaît. Les deux parents restent disponibles.

- [ ] Verdict et observation — À tester

### V07 · Comparer les pouvoirs des gardiens (P1)

Avec P, essaie Sylve près de cultures et d’un œuf, puis hors de portée. Essaie Nacré près d’un vide et Zénith à pied puis en selle. Compare les niveaux de complicité disponibles.

**Résultat attendu**  
Sylve fait mûrir les cultures sans toucher à l’œuf. Nacré crée un pont de 9 à 18 blocs. Zénith accélère en selle pendant 12 à 24 secondes selon le niveau.

Sans culture éligible, Sylve ne doit pas consommer sa recharge.

- [ ] Verdict et observation — À tester

### V08 · Construire puis modifier un plan (P0)

Ouvre O, choisis le belvédère, prévisualise en 3D et tourne avec N. Clic droit pour fixer, clic gauche pour déplacer. Teste un emplacement invalide puis un emplacement libre avec Entrée.

**Résultat attendu**  
La prévisualisation annonce les obstacles. Déplacer ne casse aucun bloc. Confirmer construit le plan une seule fois sans dépense lors du refus.

Vérifie que la première frappe après la sortie du plan demande un nouveau clic.

- [ ] Verdict et observation — À tester

### V09 · Récolter et suivre une quête (P1)

Avec une houe, sélectionne du blé via G, sème sur la terre, arrose puis récolte. Dans Y, suis une quête disponible et réclame sa récompense une fois terminée.

**Résultat attendu**  
Une pousse mûre fournit trois unités. L’étoile et la récompense ne peuvent pas être récupérées deux fois.

- [ ] Verdict et observation — À tester

### V10 · Explorer avec le carnet L (P1)

Dans L, choisis un site présent, utilise Indice et rejoins le coffre. Observe la carte avant et après ouverture, puis reprends le monde.

**Résultat attendu**  
La proximité révèle le lieu. Le coffre donne un sceau, le site terminé devient doré et son état persiste.

Les expéditions sont distinctes des trois sanctuaires.

- [ ] Verdict et observation — À tester

### 32-P0-24 · Relier quête, construction et refuge (P0)

Refaire une mission de village, une énigme et l’ouverture du coffre, poser un plan et revenir au refuge.

**Résultat attendu**  
Les fonctions de la 0.26 restent accessibles en solo. Les touches F1 et F2 ne les détournent pas à distance des machines.

Profite des essais V01 à V10 pour observer les conflits de raccourcis. Ne rejoue que les étapes non observées.

- [ ] Verdict et observation — À tester

## 9 · Windows et endurance

Windows 64 bits • Unity 6000.6.3f1 • Les contrôles hors moteur de QA-0352.txt ne valident aucune ligne de cette section.

### 32-P0-01 · Compiler et lancer les cinq suites (P0)

Vérifie v0.35.2 dans la scène. Ferme le projet dans Unity et lance BUILD-AND-TEST-035.cmd à la racine. Avec un Player déjà recompilé, TEST-035.cmd rejoue les suites.

**Résultat attendu**  
Le journal contient VALCRAFT WINDOWS BUILD 035 PASSED. Chaque suite sort avec le code 0 et son marqueur VALCRAFT &lt;SUITE&gt; CHECK PASSED. Aucune erreur C# ou shader. Note séparément WORLDGEN, TRAIL, LAN, TIDES et COOP.

TIDES inclut la récolte à la pioche. Les suites LAN et COOP tournent en boucle locale. Conserve les fichiers de Logs et vérifie aussi les captures 032-Machines.png et 032-Epave.png dans Build. Les noms des lanceurs restent ceux de la branche 035.

- [ ] Verdict et observation — À tester

### W01 · Confirmer la reprise d’une partie 0.35 (P0)

Sur une partie d’essai existante de la 0.35, relève un repère, le stock et un aménagement connu. Reprends-la en 0.35.2 depuis Mes mondes, modifie un bloc, fais F5 et relance.

**Résultat attendu**  
La graine, les anciens aménagements, le repère et les stocks attendus sont conservés. Le changement de bloc est enregistré une seule fois.

Utilise une partie d’essai. Si tu n’as aucun monde 0.35, signale le prérequis manquant. Une partie neuve ne valide pas cette compatibilité.

- [ ] Verdict et observation — À tester

### 32-P1-11 · Observer les performances en session longue (P1)

Alterner ponton, épave, mine, forêt et village pendant 20 minutes. Observer F3 et le Profiler.

**Résultat attendu**  
Noter les temps de trame, mémoire et secteurs. Examiner toute croissance persistante ou chute répétable.

En 3 440 × 1 440, relève pour chaque passage le profil, les FPS, le temps de trame, la mémoire si disponible et les secteurs en attente. Restaure les réglages après mesure.

- [ ] Verdict et observation — À tester

### W02 · Comparer sept scènes fixes (P1)

Après chargement, mesure 60 s par vue. Quai au soleil en Ultra sans puis avec rayons, même quai en Ultra+ avec rayons, épave en Ultra+, mine en Ultra, forêt sous la pluie en Équilibré, vol à deux en Ultra.

**Résultat attendu**  
Pour chaque scène, relève les FPS moyens, la trame maximale en ms et la mémoire disponible. Une chute reproductible ou une croissance continue est à documenter.

Compare à réglages constants de synchronisation et de limite d’images. Le vol à deux dépend du LAN. Aucun seuil arbitraire de FPS.

- [ ] Verdict et observation — À tester

## 10 · Coopération LAN

Même Player 0.35.2 sur les deux postes • LAN-035.cmd • H/A pour héberger, I/A pour rejoindre. Même code et graine d’essai inédite. F12 quitte en réseau.

### L00 · Essayer deux fenêtres sur le même PC (P0)

Lance deux fois LAN-035.cmd avec 127.0.0.1. Démarre H puis A dans la première fenêtre et I puis A dans l’autre. Avec Échap, libère la souris pour passer de l’une à l’autre.

**Résultat attendu**  
Les deux fenêtres sont connectées avec les bons rôles. Chaque joueur voit le compagnon et les deux sacs.

Ce test local est séparé du cas à deux PC. Choisis une autre graine pour le test réel.

- [ ] Verdict et observation — À tester

### 32-P0-13 · Connecter deux ordinateurs (P0)

Sur deux PC du même réseau privé, lance LAN-035.cmd. L’hôte choisit H/A et l’invité I/A. Saisis la même IPv4 privée de l’hôte, le même code et la même graine sur les deux postes.

**Résultat attendu**  
En Compacte, les deux écrans indiquent la connexion et les bons rôles. Chaque joueur peut changer son interface indépendamment. Terrain, avatars et sacs sont cohérents. Renseigne ce cas uniquement après l’essai sur deux machines.

Réalise 32-P0-14 avec une autre graine vierge afin d’appliquer les changements chez l’hôte avant l’arrivée de l’invité.

- [ ] Verdict et observation — À tester

### 32-P0-14 · Rejoindre une aventure déjà modifiée (P0)

Avant l’arrivée de l’invité, modifier le terrain, semer et vider un coffre. L’invité rejoint.

**Résultat attendu**  
Il reçoit les modifications initiales, la culture et le coffre vide, sans duplication.

Sur une graine neuve, laisse l’hôte agir avant de lancer l’invité.

- [ ] Verdict et observation — À tester

### 32-P0-15 · Prendre le dernier objet à deux (P0)

Placer un coffre et y déposer un seul objet, les deux joueurs pressent F2 simultanément. Vérifier avec I.

**Résultat attendu**  
Une seule unité est récupérée au total. Les deux écrans montrent les mêmes stocks et le même coffre.

Le stock cumulé des deux sacs et du coffre est la mesure de référence.

- [ ] Verdict et observation — À tester

### 32-P0-16 · Construire puis vider un coffre (P0)

Avec quatre planches, utiliser K puis poser et casser le coffre vide. Tenter la destruction d’un coffre rempli.

**Résultat attendu**  
Coût correct, un seul objet récupéré à la destruction, coffre rempli préservé.

- [ ] Verdict et observation — À tester

### 32-P0-17 · Partager le potager (P0)

Un joueur sème avec G et F4, l’autre arrose et récolte avec F4. Tenter une récolte anticipée et deux récoltes simultanées.

**Résultat attendu**  
Mêmes stades et même sol. Trois produits au total pour une récolte. L’emplacement redevient libre.

- [ ] Verdict et observation — À tester

### 32-P0-18 · Élever deux dragons indépendants (P0)

Attendre l’éclosion, donner trois repas avec J à un seul dragon. H, voler, puis échanger les rôles.

**Résultat attendu**  
Seul le dragon adulte est montable. Les deux joueurs voient la bonne monture, chacun paie ses repas.

- [ ] Verdict et observation — À tester

### 32-P0-19 · Partager la carte et la balise (P0)

Séparer les joueurs, ouvrir M, Tab pour dézoomer. L’invité utilise N, puis F1 et Suppr.

**Résultat attendu**  
Carte dévoilée en commun, position distante et même repère. La suppression est commune.

- [ ] Verdict et observation — À tester

### 32-P0-20 · Plonger et pêcher en duo (P0)

Rejoindre le port sur les deux postes avec P. Embarquer avec B, pêcher avec V, viser la même épave avec F1, plonger avec B puis C.

**Résultat attendu**  
Les joueurs voient les barques, la récompense de pêche rejoint le bon sac. Le même coffre reflète chaque retrait.

- [ ] Verdict et observation — À tester

### 32-P0-21 · Reprendre après fermeture de la session (P0)

F5 chez l’hôte puis F12 des deux côtés. Relancer dans les mêmes rôles avec la même graine et un nouveau code.

**Résultat attendu**  
Positions, stocks, montures, cultures, terrain, carte et balise restaurés. Aucun fichier de monde solo modifié.

Avant F5, replace une balise avec N et conserve une culture en cours.

- [ ] Verdict et observation — À tester

### 32-P0-22 · Séparer les sessions Créatif et Aventure (P0)

Démarrer H/C et I/C, activer F et modifier le terrain. Revenir ensuite en H/A et I/A.

**Résultat attendu**  
Le LAN créatif est temporaire. L’aventure précédente est intacte.

H/C et I/C utilisent le Créatif temporaire. Vérifie aussi qu’une case protégée refuse la modification sans couper la session.

- [ ] Verdict et observation — À tester

### 32-P1-06 · Refuser des paramètres incompatibles (P1)

Invité avec mauvais code, mauvais mode ou mauvaise graine, puis avec les bonnes valeurs.

**Résultat attendu**  
Les mauvais paramètres ne donnent pas accès à la partie. Le bon invité rejoint l’hôte en attente.

Teste les erreurs une par une. Si un ancien Player 0.34 est disponible, vérifie aussi le refus de cette version. Protocole actuel 35001.

- [ ] Verdict et observation — À tester

### 32-P1-07 · Interrompre puis rétablir la connexion (P1)

Couper la connexion pendant une action, poursuivre chez l’hôte, sauvegarder et relancer les deux Players.

**Résultat attendu**  
L’invité cesse de modifier le monde. L’état enregistré par l’hôte est repris.

Utilise une partie de test. L’hôte doit pouvoir poursuivre même après le départ de l’invité.

- [ ] Verdict et observation — À tester

### 32-P1-08 · Empêcher une double ouverture de la sauvegarde (P1)

Ouvrir deux hôtes locaux sur la même graine.

**Résultat attendu**  
Le second ne peut pas écraser le fichier du premier. Après fermeture, une relance normale reste possible.

- [ ] Verdict et observation — À tester

## Fin de séance

Consigne le dernier cas joué, son verdict, les cas en attente, le monde, le profil vidéo et le prochain identifiant. Un cas bloqué, partiellement observé ou simplement non joué reste ouvert. Pour un échec, conserve les étapes et la preuve avant de recommencer.

Le suivi distingue les essais manuels, les suites du Player Windows et le LAN sur deux PC. Aucune vérification hors Unity ne remplace un de ces essais.

Références du projet — plans 0.26, 0.32, 0.33 et 0.35, README, guide LAN et QA-0352. Les attentes de récolte, de suivi du dragon et de sauvegarde correspondent au code de la 0.35.2.
