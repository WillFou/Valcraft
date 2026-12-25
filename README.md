# ValCraft 0.55.2 · Sélection à la molette

[Carte interactive et guide de Chapard](ValCraft-0.55-Noirecime.html) · [Guide illustré des escortes](ValCraft-0.54-Escortes.html) · [Vérifications de la 0.55.2](QA-0552.md)

## Choisir un objet

En jeu, tourne la **molette vers le bas** pour prendre l’objet suivant ou **vers le haut** pour revenir au précédent. Le cadre doré change de case. Les **dix cases restent fixes**, en solo comme en réseau.

- Après la case **0**, tu retrouves la case **1**. Dans l’autre sens, tu passes de **1** à **0**. La molette saute les cases vides et les objets indisponibles. Un bloc épuisé retrouve sa place dès que tu en récupères.
- Utilise **1 à 9** ou **0** pour prendre directement un bloc ou un outil. Le pavé numérique fonctionne aussi.
- Ouvre le sac avec **I**, sélectionne un objet avec les flèches et appuie sur le chiffre de sa case. **Tab** permet de passer à la barre et **Suppr** de libérer une case.
- En solo, le **clic du milieu** garde sa fonction de sélection du bloc visé. Si tu as en main un objet hors de la barre, la molette repart de la première case disponible vers le bas ou de la dernière vers le haut.
- Dans l’atelier, la molette continue à choisir la recette.

## Reprendre ta partie

Décompresse **ValCraft-0.55.2** dans un nouveau dossier. Dans Unity Hub, ajoute le dossier qui contient **Assets**, **Packages** et **ProjectSettings**. Avec Unity **6000.6.3f1**, ouvre **Assets/Valcraft.unity** puis **Play → Mes mondes**. Sur le même PC et le même compte Windows, choisis directement ton monde 0.55.1, 0.55, 0.54.1 ou 0.54.

Le jeu recherche les parties sous `%USERPROFILE%\AppData\LocalLow\Valcraft\Valcraft`. Il reprend la dernière version disponible de chaque fichier. Si ta partie existe dans **Mondes-054**, la première sauvegarde crée une copie dans **Mondes-055**. Tu peux aussi appuyer sur **F5** en jeu. Les originaux 0.54 et 0.54.1 sont conservés. Les versions 0.55, 0.55.1 et 0.55.2 partagent le dossier **Mondes-055** et le même format de sauvegarde.

## Voir plus loin sans changer de monde

Les nouveautés de Noirecime et de Chapard ainsi que le correctif de Grand envol d’Éternel sont inclus.

Dans **Échap → Graphismes**, choisis **Ultra+**, **Vue Auto** et **Préchargement Auto** pour la plus grande zone détaillée. Le haut du menu indique les distances appliquées. Le réglage est mémorisé sur ce PC.

| Profil en mode Auto | Horizon | Rayon détaillé en 0.55 | Rayon détaillé en 0.55.1 et 0.55.2 |
| --- | ---: | ---: | ---: |
| Classique | 128 | 128 | 128 |
| Équilibré | 256 | 128 | 192 |
| Ultra | 512 | 128 | 288 |
| Ultra+ | 1 024 | 224 | 512 |

Les distances en blocs correspondent à la portée horizontale sur les côtés de la zone carrée une fois le chargement terminé. En vol rectiligne vers l’un des points cardinaux, le jeu prépare jusqu’à 96 blocs de plus devant toi en Ultra+. Le mouvement détermine la direction du préchargement. Regarder derrière soi ne force donc pas une reconstruction du décor.

- **Auto** suit les valeurs du tableau, dans la limite de la distance de vue choisie.
- **Léger** retrouve le rayon détaillé de la 0.55 et désactive la courte attente à l’arrivée. Essaie-le en cas de saccades ou si la mémoire graphique est très sollicitée.
- **Max** prépare jusqu’à 512 blocs, toujours dans la limite de la vue. Avec Ultra et une vue de 512 blocs, ce réglage consacre toute la portée au terrain détaillé.

Les arbres lointains utilisent les mêmes emplacements que les arbres en blocs. Le relief reste aligné sur la même grille et la transition entre les deux représentations est progressive. Au loin, le jeu simplifie encore les formes des arbres, des maisons et des îles.

En solo, au premier affichage du monde ou après une longue téléportation, le jeu peut attendre la préparation des 160 premiers blocs. **Espace** permet de jouer sans attendre. Après quatre secondes au plus de préparation, le jeu reprend et le reste du paysage continue de se charger. Il n’y a aucune pause de ce type pendant un vol continu.

Pour observer le chargement, active **FPS** dans Graphismes. La file indique les secteurs à préparer, y compris les travaux en cours. Le temps de chargement affiché concerne le travail du fil principal sur la dernière image.

## Devenir l’ami de Chapard

En solo, en Créatif ou en Aventure, ouvre la carte avec **M** sur AZERTY, puis appuie sur **R** pendant que la carte est ouverte. Choisis **Voyager vers Noirecime**. Tu peux partir à pied ou à dos de dragon, même au début d’une nouvelle partie. Termine d’abord toute traversée en bateau. Si tu escortes Malo, son chariot attendra ton retour.

1. **La porte sud** — Passe sous la grande porte. Approche-toi de Chapard de l’autre côté et appuie sur **F2**.
2. **Le marché** — Suis l’étoile dorée. Ramasse les trois pommes avec **F2** dans l’ordre de ton choix.
3. **Le pont ouest** — Retrouve Chapard et offre-lui les pommes avec **F2**. Tu gardes toutes les provisions de ton sac.
4. **Le chemin de ronde** — Passe sous chacune des cinq arches éclairées. Tu peux marcher ou voler près du sol.
5. **Le beffroi** — Approche-toi de la cloche indiquée et utilise **F2**. Suis la séquence turquoise, or, violet, or. Tu peux te tromper sans perdre ta progression.
6. **Le nid royal** — Appuie sur **F2** auprès de Chapard et confirme **Adopter Chapard**. L’adoption est gratuite et ne demande aucun combat.

Si tu perds le chemin, utilise **M → R → Regarder vers l’objectif**. Chaque étape est sauvegardée. Tu peux rentrer à tout moment par **M → R → Retour au point de départ**. Avec la carte fermée, **R** conserve sa fonction de retour au foyer.

## Chapard au refuge

Chapard devient le 36ᵉ dragon. Il a sa propre place dans **U → Noirecime** et les Sept restent avec toi. Il est adulte dès l’adoption. Utilise **H** pour le monter, **J** pour prendre soin de lui. Il aime les pommes et l’Observatoire.

Dans le Val, en selle sur Chapard, appuie sur **P** pour utiliser **Flair des cités**. L’étoile te guide pendant trois minutes au maximum vers la capitale inconnue la plus proche. Si tu connais les trois, Chapard choisit la plus proche. Tant que la piste est active, relance le pouvoir après la recharge pour changer de capitale. Ton repère personnel est préservé. Pendant une attaque, la rafale d’escorte garde la priorité.

## Essayer Grand envol

1. Sélectionne Éternel, monte en selle avec **H** et prends un peu de hauteur en terrain dégagé, à l’écart d’une attaque.
2. Maintiens **Z** sans **Maj** et appuie une seule fois sur **P**. La vitesse horizontale passe de **11 à 21 m/s** pendant **30 secondes**. La montée et la descente gardent leur vitesse habituelle.
3. Lis le bandeau en bas de l’écran, visible aussi en mode compact ou discret. À gauche, la barre dorée indique la durée restante du vol rapide. À droite, **P prêt** signifie que tu peux relancer le pouvoir. Avec une recharge de 5 secondes, il reste alors 25 secondes de vol rapide.

Le compte à rebours continue si tu fais du surplace. Pendant une escorte, le suivi automatique au **clic droit** impose l’allure et suspend le décompte. Relâche le bouton pour profiter du temps restant. Si le bandeau indique **P Rafale** pendant une attaque, la touche sert à faire fuir le voleur.

Sélectionner de nouveau Éternel en selle conserve le temps restant. Descendre, changer de dragon ou recharger le monde met fin à l’effet.

Le test `python Tests/test_grand_envol.py` utilise le SDK .NET 8 pour simuler un vol sans obstacle entre 30 et 1 000 images par seconde. Il vérifie la durée, la vitesse, la recharge, le suivi automatique et les indications du bandeau. Le rendu dans l’éditeur Unity reste à vérifier.

## Les grelots de la forêt

Dans ta partie solo, ouvre la carte avec **M** sur AZERTY et appuie sur **D**. Choisis **Valéria**, puis **Rejoindre le départ et escorter**. Le jeu te place près de Malo à la porte est. Ce premier trajet est disponible avant toute visite. Pour essayer les quinze départs dans une copie à part, choisis **Mes mondes → Cités [F9]** dans l’éditeur. Les autres départs se débloquent en visitant les marchés dans une partie normale.

| Situation | Action |
|---|---|
| Partir avec un marchand croisé sur la route | À pied, approche-toi et appuie sur **F2**. Choisis **Escorter ce chariot**. |
| Monter ou descendre | **H** avec un dragon adulte. Les escortes se jouent aussi à pied. |
| Suivre le chariot ou le voleur | En selle, maintiens le **clic droit**. Relâche pour voler librement. |
| Faire fuir le voleur | En selle, **clic gauche** à moins de 21 m, ou **P** pour une rafale à 30 m. À pied, **flèche haut** pour sonner du cor à 18 m. |
| Protéger la caisse | Plonge près du voleur à l’approche du chariot. Si la caisse est volée, poursuis-le, fais-le fuir et passe à 6 m de la caisse. |
| Donner des ordres aux Sept | Avec les sept adoptions, monte sur Arc-en-ciel et appelle-les avec **V**. **1** garde, **2** reconnaissance, **3** récupération, **4** parade. |
| Revenir après une interruption | **M → D → Rejoindre le chariot**. À plus de 48 m, le marchand attend. Pendant la poursuite, tu peux suivre le voleur plus loin. |
| Voyager au calme | **M → D**, clique sur **Attaques libres activées** pour les désactiver dans ce monde. Les départs volontaires restent accessibles. |

Une escorte classique dure environ 3 à 5 minutes jusqu’au relais violet et doré. Les 15 départs sont rejouables. Avant son adoption, Chapard guette les convois de Valéria deux fois par trajet. Une fois ton ami, il laisse les embuscades à Enfumard et Grappin. Dans les territoires de Hauteroche et de Port-Azur, Enfumard et Grappin alternent en trois passages. Si tu rejoins un chariot déjà en route, l’étape peut être plus courte. Un secours spontané rapporte un grelot et une escorte terminée en rapporte trois. Les décorations de selle apparaissent à 1, 6 et 15 grelots. On peut les masquer dans le carnet.

Les voleurs perdent du courage et s’enfuient. La caisse appartient au marchand. Aucun combat n’enlève de vie, de dragon ou de ressource du sac. La mission de marché en cours conserve sa progression. Les titres, les sceaux et le plafond de réputation des capitales sont inchangés.

## 0.53 · La réputation

Ouvre la carte avec **M**, puis appuie sur **P**. Chaque capitale a une jauge indépendante de 0 à 100. Sélectionne un territoire puis un lieu pour afficher ses missions. Une étoile dorée signale un marché où tu as déjà troqué. La ligne sous la liste indique si tu as le sceau de la caravane.

| Capitale | Villages et hameaux associés | Plan à 70 points |
| --- | --- | --- |
| Valéria | Prés-d’Or, Sabledoux, Le Vieux Moulin, La Source perdue | Jardin de la reine |
| Hauteroche | Forgecendre, Blanchecombe, Les Trois Fours, Le Col du loup | Forge de Garrick |
| Port-Azur | Clairfeuille, Anse-Corail, La Luciole, Les Deux Voiles | Pavillon de Naïa |

Une mission terminée rapporte **5 points** au territoire qui l’a confiée. Le premier troc de chaque marché vaut **4 points**. Le premier échange avec une caravane originaire du territoire en vaut **5**. Les quinze missions, les cinq marchés et le sceau de la caravane totalisent exactement 100 points. Refaire le même échange ne rapporte aucun point. Les actions enregistrées dans les anciennes versions comptent déjà.

| Points | Distinction de la capitale |
| --- | --- |
| 15 | Un premier titre et un article de plus à chaque troc de marchandises sur ses marchés. Les plans et les caravanes gardent leur tarif habituel. |
| 40 | Un nouveau titre et une housse de selle aux couleurs de la capitale. |
| 70 | Un troisième titre et le plan exclusif dans **O → Cités**. Le plan est appris automatiquement. En Aventure, prévois les matériaux de construction. |
| 100 | Un dernier titre régional et des fanions ornés d’or sur le dragon. |

Clique sur **Porter** pour choisir un titre ou **Retirer** pour l’enlever. Le titre porté détermine les couleurs du dragon et les décorations visibles. Les bonus des marchés et les plans acquis restent disponibles. À 100 dans les trois capitales, tu peux porter le treizième titre, **Légende du Val**, avec les fanions tricolores.

**Premier objectif dans l’essai F9**. Termine la recherche et le sauvetage de Valéria, troque une fois sur la place et une fois avec la caravane de Valéria. Avec 19 points, tu peux porter le titre **Ami des prés** dès ton retour dans **M → P**.

## 0.52 · Les routes commerciales

Les quinze marchés sont reliés par des routes pavées, des ponts en bois et des passages sous les reliefs. Les tronçons apparaissent en ocre sur la carte. Pour rejoindre la chaussée depuis un marché, pars vers l’est. Les portes et leurs panneaux sont près du bord de la ville.

1. Approche-toi d’un poteau de bois surmonté d’une lanterne. À pied, appuie sur **F2**. Choisis ta destination avec les flèches. Le panneau donne la direction et la distance restante par la route jusqu’à la porte.
2. Choisis **Guider jusqu’au marché**. À pied sur la route, le losange du compas indique le prochain embranchement. La distance du repère reste celle à vol d’oiseau. En dehors de la chaussée ou en vol, tu peux couper directement vers la destination.
3. Quand une caravane passe, approche-toi du conducteur et appuie sur **F2**. Trois offres dépendent de sa provenance. Le troc ambulant a priorité sur la lecture du panneau lorsque le chariot est proche. Il ne valide pas les livraisons des marchés.
4. Dans l’essai F9, ouvre **M → C**, sélectionne une ville et clique sur **Caravane [essai]**. Tu arrives à la porte pendant une halte de douze secondes. Le temps avance dans cette copie. Retourne au marché avec **M → C → Visiter [essai]**.

Les trajectoires partent des quinze marchés. Les attelages voyagent dans les deux sens et changent de provenance au retour. Seules les caravanes proches sont affichées. Leur heure de passage découle de l’horloge du monde. Les routes évitent la vallée d’origine et les sites des confins. Leur chaussée est protégée entre les villes. Les anciennes modifications restent prioritaires et peuvent interrompre localement un tronçon.

## 0.51 · Les missions du Val

Chaque localité propose une livraison, une recherche et un sauvetage. Pour essayer une mission courte, reste sur la place de Valéria, à pied. Ouvre la carte avec **M**, appuie sur **N**, choisis **Broche d’Aliénor** et clique sur **Accepter et suivre**. Tu peux aussi ouvrir les missions depuis un étal ou en parlant à un habitant.

- **Objet perdu**. Suis le repère jusqu’à la malle au point d’exclamation. Appuie sur **F2** pour la fouiller, puis retourne voir un marchand de la même localité.
- **Sauvetage**. Retrouve le petit animal et appuie sur **F2** pour le mettre dans ton panier. Rapporte-le au marché. Le panier est conservé avec la mission et ne prend aucune place dans le sac.
- **Livraison**. Le colis t’est confié dès le départ. Rejoins la localité indiquée, à dos de dragon si tu le souhaites, puis approche-toi à pied d’un comptoir et appuie sur **F2**.

Une mission peut être suivie à la fois. Le carnet affiche les 45 missions, leurs récompenses et leur état. Les flèches changent de lieu et de mission. Si tu as remplacé ton repère, **M → N → Suivre le repère** le rétablit. Tu peux abandonner après confirmation et recommencer. Une mission terminée ne paie qu’une fois. Si le sac est plein, fais de la place et reviens. En Créatif, le stock reste illimité.

## Sauvegardes et vérifications

Les cités et leurs nouveautés concernent le solo, en Créatif et en Aventure. Les capitales, villages et hameaux gardent les protections de la 0.49.1. Le LAN reste sur son terrain antérieur. Les dragonnets sauvés sur les îles et les sept habitats conservent leurs propres règles.

[Marchés et vie quotidienne](Guide-050.md) · [Vérifications de cette version](QA-0552.md) · [Réseau](LAN-0552.md)

Les guides et scripts plus anciens correspondent à la version indiquée dans leur nom. Pour cette livraison, utiliser **BUILD-AND-TEST-0552.cmd** ou **TEST-0552.cmd** si le Player Windows a déjà été construit.

Après compilation, **TEST-PRECHARGEMENT-0552.cmd** permet de mesurer un vol de 30 secondes sur ce PC.
