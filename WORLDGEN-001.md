# ValCraft 0.22 — WORLDGEN-001

**Candidat source cumulatif, basé sur la 0.21.** Unity 6000.6.3f1, URP 17.6.0. Aucun exécutable ou résultat Unity n'est fabriqué dans cet environnement.

## Ce qui change

- Fin du noyau préconstruit 192 × 192 : un seul générateur par secteurs 16 × 16 × 160. Relief, hautes terres, bassins, chenaux et végétation dépendent de la graine en coordonnées absolues.
- Plusieurs champs de bruit continus (continentalité, montagnes, chaleur, humidité et détail). Les cinq régions repères restent garanties pour le voyage et les quêtes ; des zones climatiques supplémentaires apparaissent hors des régions repères.
- Bassins irréguliers et chenaux sinueux à altitude commune. Maillage d'eau par secteur couvrant uniquement les colonnes naturellement humides, fusionnées en bandes. Nage et filtre sous-marin lisent le même masque. Pas de simulation de fluides ni de réseau hydrologique avec débit, pente et cascades.
- Grottes distribuées sous forme de rubans continus à largeur, altitude et plafond variables, avec ouvertures lorsque le relief les rencontre. Filons de rubis, saphir, améthyste et diamant. Mine accessible garantie avec entrée, galerie, lanternes et les quatre gemmes ; K utilise ses coordonnées. Les grottes sont volontairement sèches au-dessus de la mer.
- Îles flottantes indépendantes issues de tuiles géographiques, avec rayon, altitude, forme et position variables. Une île de nid et trois sanctuaires générés autour du départ, avec rotation, altitude et position liées à la graine.
- Ruines naturelles à la demande : fondations, murs, entrée ouverte et coffre de butin reproductible. Les trois coffres de quête (Aventure), cinq caches régionales, expéditions et formations de nature sont créés lors de la création solo et persistés comme modifications initiales. L'implantation des expéditions et habitats reste opportuniste : les sites incompatibles sont écartés plutôt que forcés. Pas de garantie de six expéditions pour toute graine.
- Départ décalé dans chaque monde, prairie localement nivelée et protégée, bois de départ, positions de faune proches du départ. Le guide du nid, la carte, le retour R et la caméra du menu utilisent les nouveaux repères. Dragons, pouvoirs, ferme, atelier, meubles, plans, quêtes et graphismes de 0.21 restent présents.
- Graine affichée sur la carte et dans la bibliothèque. Nouvelle partie : champ facultatif, entier signé 32 bits non nul. Vide = aléatoire. Le même nombre dans deux parties 0.22 reproduit le même monde naturel, sans partager les modifications.
- Cache FIFO limité à 640 secteurs. Modifications réappliquées après génération. Le maillage calcule ses faces à partir du premier espace libre et des colonnes voisines afin de ne pas perdre grottes et dessous des îles. Chargement initial progressif en jeu normal.

## Données et coopération

Pas de migration. Répertoire solo Mondes-022, schéma 22 et nouvel encodage unique des blocs. Les anciens fichiers restent en place, pas de réécriture automatique. Les fichiers 0.22 peuvent enregistrer notamment récoltes, styles, inventaire, coffres vidés et démolitions. Un coffre naturel jamais ouvert reçoit son butin déterministe lors de la première interaction ; les stocks déjà ouverts sont sauvegardés, même vides.

LAN : le prototype créatif à deux joueurs de 0.21 reste séparé du solo. Protocole 22001, graine commune 22021, mêmes options de lancement. Les deux joueurs doivent utiliser 0.22 ; les anciens clients sont refusés. La personnalisation de graine concerne le solo ; le LAN conserve sa graine fixe et ne synchronise ni quêtes, ni dragons, ni coffres, ni agriculture. Pas de nouvelle persistance réseau.

## Architecture

- Valley.Generation.cs : plan, bruit, relief, grottes, mine, îles, ruines, butin.
- Valley.World.cs : cache, encodage, pages, végétation aux frontières, modifications.
- Valley.Biomes.cs : régions, climat, surfaces, végétation spécialisée, caches.
- Valley.Expeditions.cs / Valley.Nature.cs : recherche de sites persistants.
- ChunkMesh.cs : faces, eau par secteur, réutilisation des maillages.
- Game.Worlds.cs : saisie et création, isolation des parties.
- Game.CheckWorldgen.cs : contrôles dans le Player Unity.

## Limites à qualifier

Taille de jeu toujours 2048 × 2048 × 160. L'étude d'extension est livrée séparément. Distribution visuelle, coût de génération, continuité perçue des cours d'eau, accès aux grottes, fréquence des sites adaptés, ressources et jeu à deux machines demandent des essais Unity. Reproductibilité visée pour la même version Unity / générateur ; aucune promesse bit-à-bit entre architectures ou versions du moteur. Les validations de la 0.21 ne sont pas considérées comme réexécutées.
