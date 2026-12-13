# Guide de build

Avant tout build : **importer** les données (sinon refus). Un hook `IPreprocessBuildWithReport` (`BuildGuard`) lève une `BuildFailedException` si :
- les fichiers de `donnees/` sont invalides (même validateur que l'import) ;
- les ScriptableObjects ne correspondent plus à l'empreinte SHA-256 des CSV/JSON.
Un avertissement signale d'éventuels nombres de réglage en dur dans `Scripts/Gameplay`.

**Menu** : Tools > Potager Defense > Build Windows (validated) → `Builds/Windows/GardenFight.exe`. Après le build, `configuration.json` est copié à côté de l'exécutable (+ dossier `telemetrie/`).
**Ligne de commande** : `Unity -batchmode -quit -projectPath . -executeMethod GardenFight.EditorBuild.BuildCommands.BuildWindows -logFile build.log` (code retour 1 en cas de refus).

## Démontrer le refus sans abîmer les données
`-gardenFightDataDir donnees_invalides/03_cout_negatif` (ou variable `GARDENFIGHT_DATA_DIR`) fait valider ce dossier à la place de `donnees/`. Le build échoue avec la liste des erreurs. Les 13 cas sont décrits dans `donnees_invalides/README.md`. Tests : `UnityIntegrationTests.BuildGuard_ThrowsForEveryInvalidDataset`.

## Réglage dans le build
Éditer `configuration.json` à côté de l'exécutable (sections `settings` et `overrides`), puis **F5** en jeu. Seuls les champs de `external.*` sont modifiables ; une valeur interdite ou une configuration invalide est refusée (valeurs précédentes conservées, résultat journalisé et affiché). Exemple : `"overrides": {"defenses": {"scarecrow": {"damage": 7}}}`.

## Mobile
Non configuré (S6) : Android/iOS exigent les modules de plateforme Unity ; orientation paysage à fixer dans Player Settings.
