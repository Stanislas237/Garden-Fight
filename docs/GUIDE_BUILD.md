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

## Réglage dans le build (sans reconstruire)
Le build copie `configuration.json` à côté de l'exécutable (`Builds/Windows/configuration.json`). Le jeu le relit **au démarrage** et à chaque appui sur **F5**. Seuls les champs listés dans `configuration.json > external` sont modifiables (aujourd'hui : `starting_seeds`, `starting_lives`, `max_lives`, `lives_regen_per_second`, `lives_on_wave_clear`, `spawn_jitter`, `auto_start_waves`, `telemetry_enabled` ; pour les nuisibles `max_hp`, `speed`, `reward_seeds`, `armor` ; pour les protections `cost`, `damage`, `range`, `fire_rate`). La liste vient des données **figées dans le build** : le fichier externe ne peut pas se donner de droits.

Procédure de test (à faire dans un vrai build) :
1. Construire (menu *Build Windows (validated)*) puis ouvrir `Builds/Windows/configuration.json`.
2. Modifier une valeur autorisée, par exemple `"starting_seeds": 400` dans `settings`, et `"scarecrow": { "damage": 9 }` dans `overrides.defenses` (voir `donnees/configuration_externe.exemple.json`). Lancer le jeu : le compteur de graines affiche 400.
3. Jeu lancé, modifier encore une valeur, enregistrer, appuyer sur **F5** : message « Rechargement réussi : N changement(s) appliqué(s) ».
4. **Faute volontaire** : casser le fichier (supprimer une virgule) puis F5 : « Rechargement REFUSÉ (valeurs précédentes conservées) », le jeu continue avec les valeurs précédentes.
5. **Valeur interdite** : mettre `"fixed_step_seconds": 0.5` : refusé, avec l'explication.
6. Ouvrir `journal_configuration.log` (à côté de l'exécutable ; racine du projet dans l'éditeur) : une ligne datée par chargement, avec le résultat et, dessous, **les valeurs qui ont changé** (ex. `defenses.scarecrow.damage : 5 → 9`).

Dans l'éditeur (sans build) : copier `donnees/configuration_externe.exemple.json` à la racine du projet sous le nom `configuration_externe.json`, lancer, modifier, F5.

Règles : un fichier externe absent, illisible, interdit ou incohérent n'empêche **jamais** de jouer ; au démarrage on utilise les valeurs du build, au rechargement on garde les valeurs précédentes ; tout est validé par le même validateur que l'import.

## Mobile
Non configuré (S6) : Android/iOS exigent les modules de plateforme Unity ; orientation paysage à fixer dans Player Settings.
