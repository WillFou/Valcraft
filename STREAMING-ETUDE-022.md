# Étude — Streaming au-delà de 2048 blocs

## État réel de la 0.22

Le terrain naturel est une fonction des coordonnées et de la graine, sans tableau permanent pour une vallée centrale. Un secteur contient 16 × 16 × 160 octets de blocs (40 960 octets, hors métadonnées). 640 secteurs représentent environ 25 Mio de blocs, indépendamment de la superficie théorique ; maillages, textures, dictionnaires et modifications ajoutent leur propre consommation. Le tableau d'index reste dimensionné pour 128 × 128 secteurs (16 384 références). La vue charge au plus 289 ou 441 secteurs en régime stable selon le profil.

Le générateur peut conceptuellement échantillonner des coordonnées plus lointaines, mais le jeu est volontairement borné à X/Z -928..1119, Y 0..159. Il ne faut pas simplement augmenter Size : l'encodage int actuel dépasse 2^31 à une taille horizontale d'environ 3663 blocs pour 160 niveaux, et tableau de pages, carte, limites physiques et LAN sont couplés à Size. 4096² × 160 représente déjà 2 684 354 560 cellules.

## Cible recommandée 0.23+

1. Clés de secteur signées (cx, cz), dictionnaire LRU de pages, index local de voxel 0..40959. Les deltas persistent par secteur ; pas de tableau couvrant toute la carte. Coordonnées mondiales : int signé au départ, calculs de carrés en long/double ; éviter les additions susceptibles de déborder.
2. Sauvegarde par région (par exemple 32 × 32 secteurs), journal atomique par région, catalogue et métadonnées graine/version. Éviter la réécriture du JSON intégral à chaque autosave. Conserver coffres, entités, quêtes et lieux indépendamment de l'éviction RAM.
3. Carte : ensemble clairsemé de secteurs parcourus et tuilage multi-résolution plutôt qu'un bitset fixe. Ne pas générer les millions de secteurs non explorés. Lieux de progression proches du départ, ruines et lacs plus éloignés locaux.
4. Production en tâches : fonctions de bruit pures sans API Unity non garantie thread-safe ; données sur workers, annulation et priorités par distance. Sur le thread principal : application limitée des maillages. Une version par secteur empêche une tâche terminée en retard d'écraser une modification récente. Budget mémoire et queues bornés.
5. Pour très grandes coordonnées : origine flottante côté rendu/physique ; vérité logique en coordonnées entières. Adapter dragons, animaux, particules, ombres, météo, audio et guides. Mesurer les seuils de précision.
6. LAN : handshake comprenant version de génération et graine ; position répliquée par coordonnées de secteur + offset local, sans overflow de millimètres ; snapshots et deltas par zone d'intérêt. Ne pas élargir le protocole actuel sans validation.
7. Étendre en étapes : 4096, puis 8192, puis exploration pratiquement illimitée si le besoin est réel. Fixer un rayon et des quotas disque avant de parler de monde infini.

## Critères GO

- Même empreinte de secteurs dans un ordre aléatoire, négatif, positif et à plusieurs kilomètres ; retour exact après éviction.
- 1000 secteurs traversés avec mémoire stable après échauffement, absence de trous et de modifications perdues.
- P50/P95/P99 génération, maillage et frame, RAM/GPU, sauvegarde et taille disque ; comparer à 0.22 sur la machine cible, plusieurs profils.
- Marche, vol maximal, ballon, dragon, voyage et téléportation sans franchir du terrain non généré ; priorité aux secteurs proches.
- Deux clients LAN sur deux secteurs éloignés puis ensemble : monde identique, éditions conservées, aucune erreur d'index ni divergence.

**Décision 0.22 : étude livrée ; extension des limites non activée.** Priorité au jeu et à la validation du terrain.
