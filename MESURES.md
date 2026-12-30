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

## Observation de la courbe de difficulté (semaine 4)

> Consigne de l'enseignant : la courbe est **dessinée par le designer** ; la part du programmeur est que **le jeu la lise**. On le montre par une **observation datée**.

**Comment l'observation est produite** (menu Unity *Tools > Potager Defense > Difficulty observation*) :
1. « 1. Save the BEFORE state » : relève, vague par vague, ce que le jeu fait avec la courbe actuelle (niveau lu au lancement, PV, vitesse, nombre de nuisibles réellement apparus), en exécutant la vraie logique du jeu.
2. Le designer modifie la courbe dans `Assets/Data/GameDataSet.asset` (Ctrl+S). **Aucun fichier de code n'est modifié.**
3. « 2. Compare AFTER and write into MESURES.md » : refait la mesure et **ajoute ci-dessous un bloc daté** (courbe avant/après, tableau de ce qui a changé dans le jeu). L'outil n'écrit rien si rien n'a changé.
4. En partie réelle, le jeu affiche au début de chaque vague « Vague N · difficulté ×L… », l'écrit dans la Console (`[Difficulté]`) et dans `telemetrie/difficulte_observee.csv`.

## Observation — courbe de difficulté — 2026-12-26 07:24

- **Mesure faite le** : 2026-12-26 07:24 (heure de l'ordinateur).
- **État de départ** : « avant modification de la courbe », relevé le 2026-12-26 07:23.
- **État d'arrivée** : « après modification de la courbe ».
- **Courbe dessinée par** : EKANGA MAXIME. Le programmeur n'a pas modifié la courbe ; sa part est la lecture de la courbe par le jeu.
- **Poids** (comment le niveau agit) : PV ×1, vitesse ×0,125, effectifs ×0,25, graines ×0,17 par point de niveau au-dessus de 1.

### Ce qui a changé dans la courbe (axe X : numéro de vague · axe Y : niveau de difficulté, 1 = base)

| Vague (X) | Niveau avant (Y) | Niveau après (Y) |
|---|---|---|
| 1 | 1 | 1 |
| 3 | 1,1 | 1,1 |
| 5 | 1,3 | 1,2 **←** |
| 8 | 1,7 | 1,46 **←** |
| 8,15 | 1,73 | 1,48 **←** |
| 10 | 2,2 | 1,71 **←** |
| 10,6 | 2,2 | 1,82 **←** |

### Ce qui a changé dans le jeu (mesuré en lançant chaque vague avec la vraie logique du jeu, sans joueur)

| Vague | Niveau lu au lancement | PV du premier nuisible | Vitesse | Nuisibles apparus | PV total de la vague |
|---|---|---|---|---|---|
| 1 · Premiers pucerons | 1 (inchangé) | aphid : 12 (inchangé) | 1,3 (inchangé) | 8 (inchangé) | 96 (inchangé) |
| 2 · Fourmis en renfort | 1,04 (inchangé) | aphid : 12,53 (inchangé) | 1,31 (inchangé) | 16 (inchangé) | 250,5 (inchangé) |
| 3 · Sauterelles | 1,1 (inchangé) | ant : 22 (inchangé) | 1,72 (inchangé) | 16 (inchangé) | 312,4 (inchangé) |
| 4 · Les volants arrivent | 1,19 → 1,14 | moth : 19,02 → 18,25 | 2,05 → 2,04 | 16 (inchangé) | 580,11 → 556,71 |
| 5 · Limaces | 1,3 → 1,2 | slug : 78 → 72,25 | 0,73 → 0,72 | 19 (inchangé) | 670,8 → 621,31 |
| 6 · Carapaces | 1,42 → 1,29 | beetle : 113,36 → 102,95 | 0,95 → 0,93 | 26 → 24 | 1346,19 → 1081,03 |
| 7 · Reines et escargots | 1,54 → 1,35 | queen_aphid : 154,3 → 134,56 | 0,96 → 0,94 | 19 → 18 | 1394,84 → 1095,33 |
| 8 · Corbeaux | 1,7 → 1,46 | crow : 204 → 174,63 | 1,52 → 1,48 | 26 → 24 | 2352,8 → 1816,19 |
| 9 · Grande offensive | 1,93 → 1,59 | snail : 173,93 → 143,36 | 0,56 → 0,54 | 33 → 30 | 3845,68 → 2867,29 |
| 10 · La Taupe | 2,2 → 1,71 | mole : 880 → 682,44 | 0,69 → 0,65 | 26 → 23 | 7612 → 4879,46 |

### Lecture

- Vagues dont le contenu a changé : 4, 5, 6, 7, 8, 9, 10.
- Vagues inchangées : 1, 2, 3.
- Aucun fichier de code n'a été modifié entre les deux mesures : seule la courbe (`Assets/Data/GameDataSet.asset`) a changé.
- Observation en jeu : capture dans `docs/preuves/capture.png`.

## Observations de la semaine 5 (configuration externe, télémétrie, simulation)

**A. Configuration externe et rechargement (F5)** : voire `journal_configuration.log` (chargement initial, rechargement réussi avec les valeurs changées, rechargement refusé après une faute volontaire) 

**B. Télémétrie CSV** : voir `docs/preuves/telemetrie_20261230.csv`. Colonnes : `docs/TELEMETRIE.md`.

**C. Simulation accélérée et comparaison** : menu *Tools > Potager Defense > Playtest (simulation) > Run and write into MESURES.md* ; l'outil ajoute ci-dessous un bloc daté (20 parties, résultat, vérification que l'accélération ne change pas le résultat, comparaison avec la mesure précédente). Pour comparer deux configurations : lancer le menu, modifier une valeur (ou la courbe), relancer.

**Observations enregistrées** : aucune pour l'instant.

## Observation — simulation complète — 2026-12-30 16:28

- **Mesure faite le** : 2026-12-30 16:28 (heure de l'ordinateur). **Données** : empreinte `4c3780b01af0`.
- **Méthode** : 20 parties complètes (toutes les vagues), sans joueur, avec le vrai moteur du jeu. Un joueur automatique simple achète les protections à tour de rôle dès qu'il a les graines. Graines aléatoires 1 à 20.

### Résultat

| Mesure | Valeur |
|---|---|
| Victoires | 0 / 20 (0 %) |
| Vies restantes (moyenne) | 0 |
| Vagues vaincues (moyenne) | 6 |
| Protections posées (moyenne) | 12,2 |
| Durée de jeu simulée (moyenne, s) | 191 |
| Temps de calcul total (ms) | 432,6 |

### Accélération : le résultat change-t-il ? (graine 1, même partie découpée différemment)

| Découpage du temps | Pas exécutés | Issue | Empreinte de l'état final | Identique à la référence | Calcul (ms) |
|---|---|---|---|---|---|
| 1 pas par image (vitesse normale) | 11682 | Défaite | `de936d0771c2a16d` | oui | 23,5 |
| 8 pas par image (accélérée ×8) | 11682 | Défaite | `de936d0771c2a16d` | oui | 21,6 |
| découpage arbitraire (0,05 s) | 11682 | Défaite | `de936d0771c2a16d` | oui | 21,1 |
| très accélérée (30 pas par image) | 11682 | Défaite | `de936d0771c2a16d` | oui | 20,7 |

### Lecture

- Accélérer le temps ne change ni l'issue ni l'état final (empreintes identiques).
- Limites : le joueur automatique n'est pas un humain ; les nombres décimaux (`float`) peuvent différer d'une plateforme à l'autre (voir `docs/ARCHITECTURE.md`).
