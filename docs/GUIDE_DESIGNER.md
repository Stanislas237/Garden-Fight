# Guide du designer

1. **Ouvrir le projet** : Unity Hub, version 6000.3.25f1, ouvrir le dossier ; attendre l'import automatique des données (console : « Import automatique… réussi »).
2. **Modifier le tableur** : éditer `donnees/*.csv` / `*.json` (colonnes dans `docs/GUIDE_IMPORT.md`), enregistrer en CSV UTF-8.
3. **Importer** : *Tools > Potager Defense > Import Designer Data* → Prévalider → Importer. Corriger les erreurs signalées au besoin.
4. **Modifier dans Unity** : sélectionner un asset dans `Assets/Data/...` et changer une valeur pour un essai rapide (l'inspecteur d'une protection affiche son rapport dégâts/graine théorique). Un nouvel import écrase ces essais : le CSV reste la référence.
5. **Lancer une partie** : ouvrir `MainMenu`, Play. Pendant la partie, **F5** recharge les valeurs (SO ou fichier externe) sans redémarrer ; si les identifiants ou la structure des vagues/terrain changent, un redémarrage de partie est demandé.
6. **Comparer deux configurations** : *Balance Inspector* → Lancer l'analyse → nommer et *Enregistrer ce résultat* → modifier les données → relancer → *Comparer*. Les instantanés sont dans `telemetrie/comparaisons/`.

Interpréter le Balance Inspector : `docs/EQUILIBRAGE.md`. Questions : `docs/QUESTIONS.md`.
