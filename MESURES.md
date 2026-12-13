# Mesures

| Mesure | Valeur | Méthode |
|---|---|---|
| Tests unitaires (pur C#) | 31 réussis / 0 échoué | Test Runner avec assemblie de test Unity |
| Temps d'exécution des 31 tests | ≈ 36 s (hors compilation) | estimation à vue de nez |
| Lignes de code (scripts) | ≈ 4 000 | `wc -l` |
| Lignes de tests | ≈ 490 | `wc -l` |
| Nuisibles / protections / total | 12 / 8 / 20 | `donnees/*.csv` |
| Vagues | 10 | `vagues.json` |
| Jeux de données fautifs rejetés | 13 / 13 | `InvalidDatasetRunner` (test `Validator_RejectsEachInvalidDataset`) |
| Nombres de réglage en dur dans Gameplay + Simulation | 0 | `HardcodedNumberScanner` |
| Extraction de sprites | testée sur image synthétique (cellule vide et débordement détectés) | `extract_spritesheet.py` |
