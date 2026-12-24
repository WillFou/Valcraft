# ValCraft 0.35.2 · Le lac des aurores

## Reprise du parcours

Le [plan interactif](ValCraft-0.35.2-Plan-de-tests.html) et sa [version texte](ValCraft-0.35.2-Plan-de-tests.md) gardent les 90 fiches. Le prochain cas est le **12.13, renommer Azur**. Ensuite, revenir au foulard du **12.12**, encore à observer. Aucun verdict de la 0.32 ne vaut validation de cette version.

Pour l’interface, voir C08 pour la série de coups, I01 pour les trois modes et Alt gauche, I02 pour les quantités et la molette, 32-P1-09 pour les résolutions et 32-P0-13 pour le LAN. Ces cas restent à jouer.

## Essai rapide de la casse en solo

1. En Créatif, ouvre **Échap** et vérifie que le bouton affiche **Casse par coups**. Pose un bloc de terre et deux blocs d’ardoise l’un derrière l’autre. Range l’outil avec **X**.
2. Clique une fois sur la terre. Relâche, attends puis clique encore. Les deux coups doivent suffire. Vérifie que le sac gagne une seule unité.
3. Vise l’ardoise. Maintiens le bouton gauche dix secondes. Une seule case sur six doit s’allumer. Relâche et attends sans bouger. Les fissures restent. Clique cinq fois en gardant le bouton enfoncé au dernier coup. Le deuxième bloc doit rester intact.
4. Équipe la pioche dans **E → Récolte**. L’ardoise demande deux clics gauches. Avec une pelle elle en demande six. La terre demande un seul clic à la pelle. Vérifie le son, le geste et les éclats à chaque frappe. Essaie aussi une série de clics rapides.
5. Commence à frapper, puis change de bloc et reviens au premier. Refais l’essai en changeant d’outil, en ouvrant le sac et en passant en pause. Dans chaque cas, la jauge doit repartir à zéro et le sac rester inchangé.
6. Vise un mur de 3 × 3 en ardoise à la pioche. Un clic gauche puis un clic droit doivent laisser un seul segment de zone sur trois. Maintenir ne fait rien de plus. Deux autres clics droits doivent récolter les neuf blocs ensemble. Contrôle le stock et le journal.
7. Vérifie la protection d’un coffre plein et d’un sanctuaire, puis la pose de blocs et l’ouverture d’un coffre au clic droit. En Créatif, vérifie que le mode **Casse instantanée** enlève un seul bloc par clic. En Aventure, l’ardoise doit toujours demander six coups à la main.

## Contrôles automatisés

Depuis la racine du projet, **python Tests/run.py** lance les essais de logique avec le SDK .NET 8. **python VERIFY-035.py** contrôle la structure du projet. Dans le Player Windows, la suite TIDES vérifie aussi la frappe à la main, le changement de pioche et le gain d’une seule ardoise au dernier coup.

## Rendu et performances

1. Charge le monde de comparaison, graine 42. Sélectionne Ultra+, active les détails, l’eau et les reflets. Choisis Discrète avec Retour arrière. F3 affiche les compteurs. Note la résolution, le temps par image et la file de secteurs après stabilisation puis en vol rapide. Compare Ultra et Ultra+ depuis la même position, à météo égale.
2. Survole une côte à dos de dragon ou en vol créatif (F). Le rayon maximal Ultra+ passe de 10 à 14 secteurs de 16 blocs. La grille passe de 441 à 841 secteurs au maximum. Le voile en altitude diminue. Contrôle les trous, les apparitions brusques et les pics de temps de calcul dans les virages, notamment pendant Vent des cimes.
3. Observe les nuages au coucher du soleil. Ultra+ calcule leur épaisseur sur huit couches dans le ciel. Les nuages restent un effet de ciel. Vérifie le mouvement de l’herbe et des feuillages de près et leurs ombres.
4. Creuse une galerie à angle droit et compare le fond, l’entrée et une lanterne posée puis enlevée. La détection utilise des sondes locales et le relief. Vérifie que le plein jour ne disparaît pas sous un arbre et que les blocs lumineux gardent leurs détails.
5. Compare les vagues depuis la berge et en altitude. Observe la glace à angle rasant, puis à la verticale. Les fissures, bulles et variations d’épaisseur sont simulées sur une surface solide. Les reflets de scène sur les faces supérieures utilisent uniquement les objets visibles à l’écran en Ultra+. Teste aussi sans reflets. Casse et replace une dalle pour vérifier que sa couche réfléchissante disparaît et revient.
6. Passe de Classique à Ultra+, reviens à Ultra puis relance. Vérifie les réglages, les flocons et les aurores par nuit claire. En cas de coût trop élevé, Ultra garde le rayon de 8 secteurs. Aucun objectif de FPS n’a encore été validé.

## Royaume enneigé et physique

1. Crée un monde Créatif, graine 42. Ouvre M → Biomes et voyages → Royaume enneigé. Place le repère et rejoins-le en vol. Le voyage rapide se débloque après découverte. Le point d’arrivée au sud du lac doit être enneigé.
2. Marche droit sur le lac pendant une seconde puis relâche. Attends environ 3,5 blocs de glisse à vitesse de marche. Refais le test en freinant dans la direction opposée, en sautant, en touchant un mur et en rejoignant la neige. Vérifie aussi des blocs de glace posés à la main.
3. Rejoins la rive nord. Entre sous la voûte, trouve la galerie à gauche vers l’ouest et la chambre du coffre. Observe les pointes de glace, les cristaux et les éclairages. Vérifie le transfert des objets, la destruction d’un cristal et leur état après rechargement.
4. Observe les sapins étagés, les crêtes rocheuses et les formes des îles secondaires. Vérifie que le nid principal et les sanctuaires sont accessibles. Compare deux créations avec la même graine puis une autre graine. Les aurores ont deux rideaux animés par nuit claire, détails activés.
5. Teste le LAN avec deux copies de la 0.35.2 et une graine inédite. Un pair 0.34 ne doit pas être accepté. Le protocole est 35001. Les sauvegardes réseau 035 sont séparées.

## Validation Windows à exécuter ultérieurement

Ferme l’éditeur puis lance BUILD-AND-TEST-035.cmd. Le script compile le Player et exécute les cinq suites historiques. TEST-ULTRAPLUS.ps1 vérifie le changement de profil sur le Player compilé. Aucun résultat Windows n’est présumé.
