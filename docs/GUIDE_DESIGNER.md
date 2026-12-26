# Guide du designer

1. **Ouvrir le projet** : Unity Hub, version 6000.3.25f1, ouvrir le dossier ; attendre l'import automatique des données (console : « Import automatique… réussi »).
2. **Modifier le tableur** : éditer `donnees/*.csv` / `*.json` (colonnes dans `docs/GUIDE_IMPORT.md`), enregistrer en CSV UTF-8.
3. **Importer** : *Tools > Potager Defense > Import Designer Data* → Prévalider → Importer. Corriger les erreurs signalées au besoin.
4. **Modifier dans Unity** : sélectionner un asset dans `Assets/Data/...` et changer une valeur pour un essai rapide (l'inspecteur d'une protection affiche son rapport dégâts/graine théorique). Un nouvel import écrase ces essais : le CSV reste la référence.
5. **Lancer une partie** : ouvrir `MainMenu`, Play. Pendant la partie, **F5** recharge les valeurs (SO ou fichier externe) sans redémarrer ; si les identifiants ou la structure des vagues/terrain changent, un redémarrage de partie est demandé.
6. **Comparer deux configurations** : *Balance Inspector* → Lancer l'analyse → nommer et *Enregistrer ce résultat* → modifier les données → relancer → *Comparer*. Les instantanés sont dans `telemetrie/comparaisons/`.

Interpréter le Balance Inspector : `docs/EQUILIBRAGE.md`. Questions : `docs/QUESTIONS.md`.

## Ajuster la difficulté (courbe dessinée dans Unity)
1. Sélectionner `Assets/Data/GameDataSet.asset`. Le champ **Difficulty Curve** est une courbe : **axe X = numéro de vague, axe Y = niveau de difficulté** (1 = réglage de base, 2 = deux fois plus dur).
2. **Cliquer sur la courbe** : l'éditeur de courbe s'ouvre. Déplacer les points à la souris ; clic droit sur la courbe > *Add Key* pour ajouter un point ; clic droit sur un point pour choisir la forme (lisse, droite, palier).
3. Dessous, **« Aperçu »** liste, vague par vague, le niveau lu et ses effets : PV ×, vitesse ×, effectifs ×, graines ×.
4. Jouer : au **début de chaque vague**, le jeu lit la hauteur de la courbe. En Play Mode, modifier la courbe puis **F5** (effet sur les vagues pas encore lancées). La vague suivante affiche son niveau (« ×1,57 »).
5. Le niveau agit sur chaque caractéristique selon un **poids** (`donnees/difficulte.json`) : `multiplicateur = 1 + (niveau - 1) x poids`. Les poids se règlent dans ce fichier, puis *Import Designer Data* (la courbe dessinée est conservée).

Autres leviers : `vagues.csv` (effectifs, intervalles), `nuisibles.csv` et `protections.csv` (statistiques), `configuration.json` (graines et vies de départ, santé du potager). Vérifier avec le Balance Inspector puis une vraie partie. Une courbe invalide est refusée au build avec un message clair (`DIFF_*`).

### Enregistrer la courbe et vérifier qu'elle agit
- **La courbe est enregistrée dans `Assets/Data/GameDataSet.asset`.** Après l'avoir modifiée : **Ctrl+S** (*File > Save Project*), puis commiter ce fichier avec Git. Sans sauvegarde, Unity garde la courbe en mémoire (le Play Mode l'utilise) mais la perd si on ferme l'éditeur.
- **Ne pas relancer *Import Designer Data* avec « Réinitialiser la courbe » cochée** : cela remet la courbe de `difficulte.json`.
- **Ce que la courbe change** : les *chiffres* de la vague (PV, vitesse, effectifs, graines), pas les types d'ennemis qui arrivent (c'est `vagues.csv`). Une barre de vie reste visuellement pleine quel que soit le total de PV, donc le changement ne se voit pas à l'œil. Pour le constater : au début de chaque vague, un message s'affiche (« Vague 3 · difficulté ×1,30 (PV ×1,30, effectifs ×1,08) ») et la même ligne est écrite dans la Console ; le panneau « Prochaine vague » montre les PV réels de chaque ennemi.
- **Test franc** : mettre toute la courbe à 3 (axe Y). Les PV de la vague 1 passent de 12 à 36 pour un puceron et il y a 12 pucerons au lieu de 8.

### Montrer que la courbe agit (observation datée)
Menu *Tools > Potager Defense > Difficulty observation* : « 1. Save the BEFORE state », puis modifier la courbe (Ctrl+S), puis « 2. Compare AFTER and write into MESURES.md ». L'outil écrit à la fin de `MESURES.md` un bloc daté : courbe avant/après et, vague par vague, ce qui a changé dans le jeu (niveau lu, PV, vitesse, effectifs). Détails dans `MESURES.md`.
