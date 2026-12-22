# Guide de build

Avant tout build : **importer** les données (sinon refus). Un hook `IPreprocessBuildWithReport` (`BuildGuard`) lève une `BuildFailedException` si :
- les fichiers de `donnees/` sont invalides (même validateur que l'import) ;
- les ScriptableObjects ne correspondent plus à l'empreinte SHA-256 des CSV/JSON.
Un avertissement signale d'éventuels nombres de réglage en dur dans `Scripts/Gameplay`.

**Menu** : Tools > Potager Defense > Build Windows (validated) → `Builds/Windows/GardenFight.exe`. Après le build, `configuration.json` est copié à côté de l'exécutable (+ dossier `telemetrie/`).
**Ligne de commande** : `Unity -batchmode -quit -projectPath . -executeMethod GardenFight.EditorBuild.BuildCommands.BuildWindows -logFile build.log` (code retour 1 en cas de refus).

## Démontrer le refus sans abîmer les données
Trois façons, de la plus simple à la plus complète (les données de `donnees/` ne sont jamais modifiées ; les 17 jeux fautifs sont dans `donnees_invalides/`, décrits dans son `README.md`) :
1. **Menu** *Tools > Potager Defense > Verify build refusal on invalid datasets* : passe chaque jeu fautif dans le garde-fou du build et écrit dans la Console « Refusé ✔ … » avec la première erreur, puis « 17 / 17 jeux de données fautifs refusés ». Aucun build lancé.
2. **Menu** *Tools > Potager Defense > Build with INVALID dataset (refusal demo)* : lance un **vrai** build Windows en pointant sur `donnees_invalides/03_cout_negatif`. Il doit échouer tout de suite avec « BUILD REFUSÉ : données invalides… » (aucun exécutable produit).
3. **Ligne de commande** (Unity **fermé**, un projet ne peut être ouvert qu'une fois), depuis la racine du projet, PowerShell :
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe" -batchmode -quit -projectPath . `
  -executeMethod GardenFight.EditorBuild.BuildCommands.BuildWindows `
  -gardenFightDataDir donnees_invalides\03_cout_negatif -logFile build.log
echo $LASTEXITCODE        # attendu : 1 (le build est refusé)
Select-String "BUILD REFUSÉ" build.log
```
Sans `-gardenFightDataDir`, le même appel valide `donnees/` et construit si tout est valide (code retour 0). Tests automatiques : `UnityIntegrationTests.BuildGuard_ThrowsForEveryInvalidDataset` (Test Runner > EditMode).

## Réglage dans le build
Éditer `configuration.json` à côté de l'exécutable (sections `settings` et `overrides`), puis **F5** en jeu. Seuls les champs de `external.*` sont modifiables ; une valeur interdite ou une configuration invalide est refusée (valeurs précédentes conservées, résultat journalisé et affiché). Exemple : `"overrides": {"defenses": {"scarecrow": {"damage": 7}}}`.

## Mobile
Non configuré (S6) : Android/iOS exigent les modules de plateforme Unity ; orientation paysage à fixer dans Player Settings.
