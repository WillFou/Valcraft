# ValCraft 0.54 · Les grelots du Val

Projet Unity complet pour Windows, en français. [Guide illustré des escortes](ValCraft-0.54-Escortes.html) · [Contrôles et parcours de test](QA-054.md).

## Reprendre un monde 0.53

Décompresse **ValCraft-0.54** dans un nouveau dossier. Dans Unity Hub, ajoute le dossier qui contient **Assets**, **Packages** et **ProjectSettings**. Ouvre **Assets/Valcraft.unity** avec Unity **6000.6.3f1**, puis lance **Play → Mes mondes**. Sur le même PC et le même compte Windows, choisis directement ta partie. Garde son nom et sa graine.

Le jeu recherche les parties sous `%USERPROFILE%\AppData\LocalLow\Valcraft\Valcraft`. Il lit un monde depuis **Mondes-053** si sa copie 0.54 est absente. La première écriture crée la copie dans **Mondes-054**, sous le même nom de fichier. **F5** en jeu force la sauvegarde. Les fichiers d’origine restent dans leur dossier. Les anciennes parties hors dossier suivent la même règle pour `val-053.json` et `aventure-053.json`. Chaque version garde ensuite sa propre progression. La 0.53 ne lit pas les parties enregistrées par la 0.54.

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

Une escorte classique dure environ 3 à 5 minutes jusqu’au relais violet et doré. Les 15 départs sont rejouables. Les convois de Valéria croisent Chapard deux fois. Dans les territoires de Hauteroche et de Port-Azur, Enfumard et Grappin alternent en trois passages. Si tu rejoins un chariot déjà en route, l’étape peut être plus courte. Un secours spontané rapporte un grelot et une escorte terminée en rapporte trois. Les décorations de selle apparaissent à 1, 6 et 15 grelots. On peut les masquer dans le carnet.

Les voleurs perdent du courage et s’enfuient. La caisse appartient au marchand. Aucun combat n’enlève de vie, de dragon ou de ressource du sac. La mission de marché en cours conserve sa progression. Les titres, les sceaux et le plafond de réputation des capitales sont inchangés. Le royaume de Noirecime et l’adoption de Chapard font partie de la suite envisagée.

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

[Marchés et vie quotidienne](Guide-050.md) · [Vérifications de cette version](QA-054.md) · [Réseau](LAN-054.md)

Les guides et scripts plus anciens correspondent à la version indiquée dans leur nom. Pour cette livraison, utiliser **BUILD-AND-TEST-054.cmd** ou **TEST-054.cmd** si le Player Windows a déjà été construit.
