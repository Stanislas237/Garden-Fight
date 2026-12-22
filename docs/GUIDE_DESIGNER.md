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
