# ValCraft 0.49.1 · Cités protégées

Depuis les plaines, repère les tours de Valéria, traverse les arches de Hauteroche et pose ton dragon près du phare de Port-Azur. Quinze marchés répartis sur la carte proposent soixante échanges. Chaque capitale possède un plan que tu peux apprendre et reconstruire chez toi.

[Ouvrir l’atlas des marchés](ValCraft-0.49-Atlas.html) · [Retrouver les habitats](ValCraft-0.48-Habitats.html) · [Retrouver la campagne](ValCraft-0.47-Carnet.html) · [Consulter les vérifications](QA-0491.md)

## Sites protégés en solo

En **Aventure** et en **Créatif**, tu peux visiter les maisons, grimper aux tours, te poser à dos de dragon et troquer avec les marchands. Les constructions, les rues, le port, les jardins et le sous-sol sont protégés. La mention **Site protégé** apparaît dans le carnet des cités et à la première découverte. Tu la retrouves quand tu essaies de modifier les lieux.

| Localité | Zone protégée, centre compris |
|---|---|
| 3 capitales | 193 × 193 blocs |
| 6 villages régionaux | 93 × 93 blocs |
| 6 hameaux régionaux | 47 × 47 blocs |
| 3 villages de la Route des sources et hameaux des confins | 27 × 27 blocs |

La protection couvre toute la couche terrestre, du fond du monde à Y = 159. Les îles flottantes situées au-dessus gardent leurs propres règles. Pour construire, dépasse la limite de la localité et garde toute la construction à l’extérieur. Par exemple, pour une capitale, à 97 blocs du centre vers l’est, l’ouest, le nord ou le sud, tu sors de la zone. La distance en diagonale est plus grande, car les zones sont carrées.

Le jeu bloque la casse, la pose, le remplacement et la décoration des blocs. Il empêche aussi de semer, d’installer un mécanisme ou de construire avec un plan dans la zone. Un outil de construction qui empiète sur le site annule toute l’action. Tu gardes tes matériaux.

**Ta partie 0.49 reste compatible.** Rouvre-la dans **Mes mondes**. Les modifications déjà enregistrées en ville sont conservées et protégées en l’état. Le jeu ne reconstruit pas les bâtiments endommagés avant ce correctif. Tu peux toujours ouvrir un coffre et en retirer les objets, franchir une porte ou un portillon déjà posé et récupérer un ancien mécanisme avec la commande de démontage.

## Découvrir les cités rapidement

Extrais le dossier **ValCraft-0.49.1**. Dans Unity Hub, ajoute ce projet avec **Unity 6000.6.3f1**. Ouvre **Assets/Valcraft.unity** puis lance **Play**.

Dans l’éditeur, **Mes mondes → Cités [F9]** crée une partie créative indépendante à partir du modèle des 14 champions. Tu démarres à pied devant un marchand de Valéria. Appuie sur **F2** pour lui parler. Ouvre la carte avec **M**, puis appuie sur **C**. Choisis une autre destination et clique sur **Visiter [essai]**. Les quinze marchés sont accessibles dans cette copie. Chaque nouvel appui sur F9 dans Mes mondes crée une nouvelle copie.

Dans une partie ordinaire, utilise **Poser le repère** depuis le même carnet. Approche-toi de la ville à moins de 50 blocs de hauteur par rapport à sa place. Une fois la ville découverte, **Revenir au marché** permet de retourner près d’un marchand. Les capitales restent repérables sur la carte. Pour les autres marchés, le carnet indique les coordonnées et la distance avant la première visite.

## Les grandes distances

Le générateur réserve au moins 6 000 blocs entre les centres de deux capitales, au moins 1 900 entre deux des quinze localités et 1 000 par rapport aux anciens hameaux des confins. Il préserve les trois villages de la Route des sources. Les distances sont mesurées à vol d’oiseau.

Dans la partie **14 champions** et l’essai **F9** de graine **1683533928**, Valéria et Hauteroche sont séparées de **8 192 m**. Port-Azur se trouve à **8 704 m** de chacune. Les deux localités nouvelles les plus proches sont Clairfeuille et La Luciole, à environ 2 111 m l’une de l’autre.

| Capitale | Maisons | À explorer | Plan exclusif | Prix |
|---|---:|---|---|---|
| Valéria | 38 | Château aux cinq tours, galeries, remparts et allées de cerisiers | Halle de Valéria | 3 rubis |
| Hauteroche | 38 | Aqueduc, citadelle et cheminées des fondeurs | Brasero de Hauteroche | 3 saphirs |
| Port-Azur | 30 | Grand phare, pontons et voiliers | Phare de Port-Azur | 3 améthystes |

Les capitales occupent une zone d’environ 193 blocs de côté. Chaque village compte douze maisons et chaque hameau en compte trois.

| Région | Village | Hameau | Ressources disponibles dans la région |
|---|---|---|---|
| Plaines | Prés-d’Or | Le Vieux Moulin | Blé, laine, pommes, lait |
| Désert | Sabledoux | La Source perdue | Grès sculpté, cactus, pierres solaires |
| Terres volcaniques | Forgecendre | Les Trois Fours | Magma, rubis, briques, tuiles |
| Royaume enneigé | Blanchecombe | Le Col du loup | Glace, saphirs, cristaux de givre |
| Forêt enchantée | Clairfeuille | La Luciole | Chapeaux magiques, treillis fleuris, améthystes |
| Îles tropicales | Anse-Corail | Les Deux Voiles | Corail, parquet, meubles, sable |

L’[atlas interactif](ValCraft-0.49-Atlas.html) fonctionne hors ligne. Choisis une ressource à obtenir pour mettre ses marchés en évidence. Sélectionne un point de départ pour comparer les distances. L’atlas utilise les positions du modèle des 14 champions. Pour une autre graine ou une ancienne partie déjà bâtie, les coordonnées du carnet en jeu font foi.

## Un premier voyage commercial

1. Récolte **10 blés**, puis apporte-les à **Prés-d’Or**. À pied, approche-toi d’un marchand au chapeau doré et appuie sur **F2**. Tu reçois quatre laines.
2. À **Blanchecombe**, troque les quatre laines contre deux saphirs. Recommence le trajet une fois pour en obtenir quatre au total.
3. À **Hauteroche**, échange trois saphirs contre le plan du brasero. Ouvre ensuite **O → Cités** à pied. Le plan reste appris dans ce monde.
4. Réunis les matériaux indiqués. Hors de la zone protégée, prévisualise le plan sur un sol plat, tourne-le avec **N**, fixe-le au clic droit et construis avec **Entrée**.

Les marchands d’un même marché partagent quatre offres. Les ressources se troquent autant de fois que le permettent le stock et la place dans le sac. En Aventure, aucun paiement n’est prélevé en cas de refus. En Créatif, les ressources restent illimitées et les plans se découvrent aussi sur place. L’apprentissage d’un plan est définitif dans la partie. Le premier troc de chaque marché est mémorisé.

## Reprise et réseau

Les parties 0.48 et 0.49 peuvent être reprises depuis **Mes mondes**. Les nouvelles écritures utilisent **Mondes-049** pour les mondes nommés. Lors de la première génération des cités, un emplacement déjà occupé par une modification enregistrée, un coffre ou le joueur est écarté. La sauvegarde mémorise ensuite les positions retenues. Le correctif conserve la génération et les coordonnées de la 0.49.

Les nouvelles protections, les cités et le troc régional sont disponibles en solo. Les parties LAN gardent le terrain antérieur afin que l’hôte et l’invité partagent la même géographie. Voir [LAN-049.md](LAN-049.md). Les habitants de cette version se promènent sur les places et les marchands restent à leur étal. Les horaires, les caravanes, la réputation et la fondation d’un village personnel restent des pistes pour la suite.

Le projet contient les scripts **BUILD-AND-TEST-049.cmd** et **TEST-049.cmd**. Les anciennes notices et les scripts des versions précédentes sont conservés à titre d’historique.
