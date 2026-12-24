# ValCraft 0.26 · Plan de test

**Candidat source Windows 64 bits, Unity 6000.6.3f1 et URP 17.6.0.** Les essais Unity ci-dessous restent à exécuter. Le rapport QA-026.txt distingue les vérifications déjà effectuées, le modèle géométrique et les validations en jeu.

## 1. Premier essai conseillé

1. Extraire l’archive dans un dossier neuf. Dans Unity Hub, ouvrir le dossier contenant Assets, Packages et ProjectSettings. Laisser finir l’import. Charger Assets/Valcraft.unity, puis lancer Play.
2. Choisir **Nouvelle partie → Aventure**, saisir **42** dans le champ de graine et créer le monde. Contrôler le numéro de graine dans **M**.
3. À huit blocs à l’est du départ, casser trois blocs du tronc de cèdre. Avec **Tab**, choisir **Repère** sous le village de Boisclair. Rejoindre la place par la route.
4. Appuyer sur **F2** près de Lina, à gauche en arrivant du sud, puis **Livrer**. Vérifier la réception des cinq pommes. Choisir **Aller** sous le sanctuaire de Boisclair.
5. Avec l’aide activée, utiliser **F2** près de chacune des trois runes demandées. Après la troisième, ouvrir le coffre au nord par clic droit et récupérer son contenu. Chercher le passage à l’est.
6. Ouvrir **Tab → Cascade de Sylve → Aller**. À pied, offrir deux pommes avec **F2**, puis observer l’œuf dans **U**. Attendre 20 secondes en jeu, menus fermés. Vérifier l’éclosion, sauvegarder avec **F5**, quitter et reprendre.

### Coordonnées de référence

Ces valeurs entières X / Z ont été calculées à partir des formules de placement. La place indique le centre du village. Le repère de voyage du village se trouve trois blocs au sud de ce centre. Le portail indique la case devant l’entrée du sanctuaire.

| Graine | Départ | Place de Boisclair | Portail |
| --- | --- | --- | --- |
| 42 | 79 / 35 | 90 / 95 | 146 / 84 |
| 43 | 69 / 17 | 78 / 72 | 144 / 61 |
| −1 | 102 / 27 | 91 / 85 | 149 / 74 |
| 26021 | 72 / 84 | 74 / 145 | 139 / 134 |

## 2. Contrôles automatisés

### Hors Unity

Depuis la racine du projet, avec Python 3, exécuter les commandes suivantes. Le second script nécessite g++ ou clang++ avec C++17.

    python VERIFY-026.py
    python CHECK-MAZES-026.py

Pour comparer l’inventaire d’origine, fournir à VERIFY-026.py le chemin de l’archive 0.22 en argument. Le premier script vérifie les fichiers, versions, identifiants, délimiteurs et connexions entre composants. Le second extrait les méthodes de labyrinthe, de construction et d’ouverture de passages et transpose leur logique entière en C++ dans un dossier temporaire. Il contrôle la connectivité et les accès des deux côtés de la résolution. Les champs de bruit, le rendu et les collisions Unity restent à mesurer dans le moteur.

### Sous Windows avec Unity

Utiliser une machine disposant de Unity 6000.6.3f1, du support de compilation Windows et d’une session graphique. Les lanceurs CMD fonctionnent sans script PowerShell. Ouvrir le terminal à la racine du projet.

- **Compilation et tests**. Fermer cette instance du projet dans l’éditeur avant de lancer la commande suivante. Le premier argument est facultatif si Unity occupe son emplacement standard.

      .\BUILD-AND-TEST-026.cmd "C:\Program Files\Unity\Hub\Editor\6000.6.3f1\Editor\Unity.exe"

- **Tests du build existant**. Après **Valcraft → Construire pour Windows**, lancer la commande suivante.

      .\TEST-026.cmd

Le lanceur vérifie le code de sortie et le marqueur de succès de chaque suite. La compilation automatisée exige aussi le marqueur de build 026. Inspecter les journaux de Logs, notamment les erreurs de shader et les exceptions. Les trois processus s’exécutent successivement en fenêtre 1280 × 720, profil Ultra. Les tests utilisent des données isolées. Les captures de la suite TRAIL sont écrites dans Build et remplacées au prochain essai.

| Suite | Contrôles principaux | Marqueur requis |
| --- | --- | --- |
| WORLDGEN | Sept graines, départ, mine, îles, biomes, grottes, butin, éviction et rechargement de secteurs, maillage initial | VALCRAFT WORLDGEN CHECK PASSED |
| TRAIL | Sept graines, marche dans les salles sur deux niveaux libres, sites et butin, marché, essais négatifs, runes, passages, œufs, élevage, pouvoirs, sauvegarde et relecture | VALCRAFT TRAIL CHECK PASSED |
| LAN | Format de paquet, cellule protégée, ouverture d’une connexion locale, échange initial et requête de l’invité | VALCRAFT LAN CHECK PASSED |

La suite TRAIL positionne le personnage et prépare son inventaire pour isoler les étapes. Elle utilise aussi des interactions du jeu, le rendu du Player et les vrais fichiers temporaires. Vérifier les captures 026-Route, 026-Mission, 026-Runes, 026-Sylve, 026-Nacre et 026-Refuge. La connexion LAN de test utilise la boucle locale. Il reste à jouer avec deux clients.

## 3. Recette manuelle

Pour chaque ligne, relever le statut **OK**, **Échec**, **Bloqué** ou **Non exécuté**, puis le journal et la capture correspondants. Les lignes P0 conditionnent la première partie. Les P1 couvrent la progression complète, les régressions et le confort.

| Cas | Action | Résultat attendu |
| --- | --- | --- |
| P0-01 | Importer la scène et compiler Windows | Aucune erreur C# ou URP, menus lisibles, terrain sans matériau rose |
| P0-02 | Créer successivement deux graines vides, puis deux parties 42 et une 43 | Tirages distincts consécutifs, mêmes repères pour 42, repères différents pour 43, stocks indépendants |
| P0-03 | Saisir 0, un texte et un entier hors limites, puis −1 | Les lettres sont ignorées, 0 et les dépassements sont refusés. La graine signée valide lance une partie |
| P0-04 | Marcher depuis le départ, sauter, utiliser R et ouvrir le coffre de départ en Aventure | Sol sec, espace libre, bois accessible, premier coffre à cinq blocs au nord |
| P0-05 | Suivre les routes des trois villages. Tester chaque personnage de face et à distance | Deux interlocuteurs par place, bonne mission ou boutique, aucune interaction à distance |
| P0-06 | Tenter une livraison sans stock, puis avec la quantité exacte. Réessayer | Débit et récompense une seule fois. La livraison valide ouvre le voyage vers le sanctuaire |
| P0-07 | Troquer deux fois, en Créatif puis en Aventure. Tester un sac plein | Quantité réellement possédée requise. Aucun débit en cas de refus |
| P0-08 | Atteindre un sanctuaire avant d’aider le village. Essayer de casser et de remplacer une rune, un mur et une grille | Les blocs protégés restent intacts. Aucun crédit de matériau. Aucun coffre utilisable avant résolution |
| P0-09 | Activer une bonne rune, puis une mauvaise. Sauvegarder au milieu de la bonne séquence | Retour à zéro au mauvais choix. La progression correcte revient après rechargement |
| P0-10 | Résoudre les trois sanctuaires. Vérifier le coffre nord et la cache est | Deux passages ouverts par sanctuaire. Une relique par coffre nord et une seule découverte par cache |
| P0-11 | Vider les coffres, quitter, reprendre et revenir sur les lieux | Les six passages restent ouverts. Les coffres vidés restent vides et fixes |
| P0-12 | Tester chaque œuf avant son seuil, avec une seule pomme puis deux, puis recommencer | Sylve exige une relique, Nacré deux. Exactement deux pommes consommées par œuf acquis |
| P0-13 | Ouvrir U, choisir un dragon, attendre l’éclosion, nourrir trois fois puis monter avec H | Les 14 cartes sont accessibles, croissance et digestion avancent menus fermés, le vol fonctionne |
| P0-14 | Tenter le croisement avec un parent trop loin ou immature, puis avec les trois reliques et les deux adultes installés au plus à 16 blocs | Refus explicite quand une condition manque. Un œuf de Zénith dans le troisième nid libre, parents conservés |
| P0-15 | Sauver, reprendre et passer à une autre partie puis revenir | Nids, noms, crêtes, reliques, stocks, fermes et quêtes préservés dans le bon monde, aucun personnage dupliqué |
| P0-16 | Démarrer deux builds 0.26 selon LAN-026.md. Modifier des blocs avant et après arrivée de l’invité | Même relief, reprise de l’état initial, avatars et modifications visibles des deux côtés |
| P0-17 | En LAN, tenter une modification protégée, puis une pose ordinaire. Quitter et reprendre le solo | Refus local sans déconnexion, pose ordinaire synchronisée, aucune écriture du LAN dans le monde solo |
| P1-01 | Suivre la cascade du sommet au bassin et traverser la vallée sous l’arche | Rideau d’eau animé, bassin nageable, arche creuse et franchissable. Observer aussi les limites de secteur |
| P1-02 | Explorer la grotte, les plages, les collines et les arbres, puis passer par K, J et M | Cristaux visibles, aucune entrée obstruée, mine et île du nid cohérentes avec la graine |
| P1-03 | Couper l’aide dans Tab. Lire les trois portails et résoudre sans le plan | Boisclair de gauche à droite, Rochebrune de droite à gauche, Clairval dans l’ordre 2, 3, 1 |
| P1-04 | Utiliser le pouvoir de Sylve près de cultures et d’un œuf, puis hors de portée | Les cultures à portée mûrissent, l’œuf reste intact, aucun temps de recharge si rien ne pousse |
| P1-05 | Utiliser Nacré devant du vide, puis Zénith à pied et en vol. Comparer les niveaux 1 et 4 | Pont de 9 à 18 blocs au maximum. Zénith exige la selle et accélère le vol de 12 à 24 secondes |
| P1-06 | Changer la crête et l’accessoire dans J, choisir un autre dragon, revenir et sauvegarder | Apparence conservée par compagnon, sans incidence sur l’inventaire |
| P1-07 | Construire un plan, déplacer un meuble et un nid, faire pousser et récolter une culture, réclamer une étoile et ouvrir une expédition présente | Construction, ferme, refuge, journal Y et carnet L opérationnels |
| P1-08 | Tester Classique, Équilibré, Ultra et Ultra+ à 1280 × 720 puis 3440 × 1440 | Aucun chevauchement des commandes, carte des runes lisible, ciel, eau et éclairage corrects |
| P1-09 | Traverser rapidement les villages en vol, changer de monde et répéter les voyages pendant 15 minutes avec F3 | Relever FPS, pics de temps, mémoire et secteurs. Rechercher les trous durables, blocages et acteurs résiduels |
| P1-10 | Refuser un mauvais code LAN, puis relancer les deux applications avec le bon code | Aucune entrée avec le code invalide, session valide après relance |

## 4. Compte rendu

Pour toute anomalie, indiquer le numéro de cas, la version de Unity, le mode, la graine, les coordonnées X/Y/Z, le profil, la résolution, les actions exactes, le résultat observé et la première erreur complète. Joindre le journal du processus concerné. Sur un essai à deux postes, identifier l’hôte et l’invité.

Valider séparément la compilation, les trois suites du Player, la partie manuelle et la session LAN réelle. Un résultat hors moteur ne suffit pas à valider ces étapes.
