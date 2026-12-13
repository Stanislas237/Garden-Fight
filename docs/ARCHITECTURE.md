# Architecture

```
Assets/Scripts/
  Core/          (pur)  Vec2, Cell, SeededRandom, SimulationClock, EventHub, ValidationReport
  Data/          (pur)  modèles, CsvParser, MiniJson, DesignerDataLoader, DataValidator, ExternalConfig
  Gameplay/      (pur)  BattleWorld, GameSession, Enemies, Defenses (combat), Waves, Economy, Pathfinding
  Telemetry/     (pur)  TelemetryRecorder, format CSV
  Tools/Simulation (pur) BattleSimulator, PlacementPlanner, BalanceAnalyzer
  Tools/Validation (pur) HardcodedNumberScanner, InvalidDatasetRunner
  Configuration/ (Unity) ScriptableObjects, GameDataSet
  Utilities/     (Unity) sprites provisoires, chemins
  UI/            (Unity) uGUI + TextMeshPro : HUD, barre de protections, panneaux
  Presentation/  (Unity) bootstraps, BoardView, entrées, rechargement
  Tools/ (Editor) importateur, Balance Inspector, inspecteurs
  Build/ (Editor) garde-fou de build
```
Dépendances (flèche = « utilise ») : Presentation → UI, Configuration, Gameplay, Telemetry, Utilities ; UI → Gameplay ; Gameplay → Data → Core ; Simulation → Gameplay, Telemetry. Aucune dépendance de Gameplay/Data vers Unity (imposée par `noEngineReferences`). L'interface ne connaît pas le rendu du monde ; les vues lisent l'état du `BattleWorld` et réagissent aux événements typés (`EnemyKilled`, `DefenseFired`, …) d'un `EventHub` propre à chaque partie (pas de singleton).

## Responsabilités
- `BattleWorld` : règles. Ordre d'un pas : apparitions → statuts (ralentissement, régénération) → déplacement → tirs → résolution (morts, fuites, récompenses, apparitions à la mort) → bonus/fin de vague → victoire/défaite.
- `GameSession` : pause, vitesse, conversion temps réel → pas fixes (`SimulationClock`).
- `WaveDirector` : calcul des instants d'apparition (graine contrôlée), multiplicateurs de difficulté, compte à rebours.
- `DataValidator` : unique source des règles de cohérence ; utilisé par import, jeu, build, tests, simulation.
- `RuntimeDataService` : lecture des SO, fichier externe, rechargement sans perte en cas d'échec.

## Déterminisme
Mêmes données + même graine + même pas fixe ⇒ même `StateHash` (test : normal vs accéléré ×8 vs découpage arbitraire). Limites : flottants `float` (résultats identiques sur une même plateforme/compilation, pas garantis entre architectures ou entre Mono et IL2CPP) ; l'interface et les vues n'influencent jamais la simulation ; la graine du jeu réel vient de l'horloge (non reproductible sans la graine enregistrée).

## Performance
Pools d'ennemis et d'effets, tampon de cibles réutilisé, aucune recherche d'objet par image, textes d'interface mis à jour uniquement sur changement. Non mesuré dans Unity.
