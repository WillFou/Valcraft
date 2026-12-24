# ValCraft 0.20 — Ultra+

Le quatrième profil est accessible par le bouton ULTRA+ du menu Graphismes. Il réutilise le pipeline Ultra (4× MSAA, ombres 4096) sans modifier les assets. Rayon de streaming 10 (441 secteurs maximum, au lieu de 289), horizon étendu, ombres de nuages animées sur le terrain et reflets d'eau écran. Reflets et nuages sont indépendamment désactivables ; couper l'eau avancée coupe aussi les reflets.

Les reflets échantillonnent la texture opaque et la profondeur URP (20 pas maximum), seulement sur l'eau proche et au-dessus de celle-ci. Une surface non visible, un rayon manqué ou un bord d'écran revient au ciel analytique. Ce ne sont ni des reflets planaires ni du ray tracing. Le shader ne fournit pas de SSAO écran ni de volumétrie. Le profil Ultra historique garde ses réglages et ses trois boutons restent aux mêmes positions.

## Qualification
`powershell -NoProfile -ExecutionPolicy Bypass -File .\TEST-ULTRAPLUS.ps1` après compilation. Vérifier visuellement l'eau (constructions, falaises, bords écran, mouvements, jour/nuit), nuages à midi, mine, retour Classique/Ultra, FPS et pics pendant vol rapide à 3440×1440. Tester séparément les bascules. Les tests de contrôle des paramètres ne constituent pas une validation visuelle du shader.
