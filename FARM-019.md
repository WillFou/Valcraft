# ValCraft 0.19 — Ferme avancée

- F4, arrosoir équipé : arrose les cultures non mûres proches (3 blocs).
- F6 en visant une culture : fertilisation avec un blé, récolte de cinq produits au lieu de trois. Tomate fertile et pommier renouvelables ; les autres cultures restent à récolte unique.
- F6 sur un animal domestique adulte ami : reproduction avec un autre adulte de même espèce à quatre blocs maximum, deux aliments, emplacement libre, plafond historique de 60 animaux et délai de 120 s.
- F9 sur une créature sauvage visible : adoption contre son aliment (pomme, carotte ou blé). Huit adoptés par monde au maximum ; V suit/reste. Les adoptés sont des compagnons pacifiques, pas des animaux de production.
- Les champs de sauvegarde sont additifs. Les anciennes cultures gardent le comportement initial.
- Aucun nouvel identifiant de bloc ni nouvelle culture alimentaire : atlas et inventaire inchangés. Le mode enclos existant est réutilisé.

## Qualification
Construire dans Unity puis `powershell -NoProfile -ExecutionPolicy Bypass -File .\TEST-FARM.ps1`. Vérifier manuellement reproduction, deux aliments exactement, refus si place ou nourriture insuffisante, limite d'adoption, terrain adapté, V suivre/rester, changement de monde, retour des anciens animaux. Ne jamais utiliser un monde important sans copie. Compilation et tests Unity non exécutés ici.
