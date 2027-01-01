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

## Analyse des trois parties du 30/12/2026 (bloc ajouté le 01/01/2027)

**Sources** : `docs/preuves/telemetrie_20261230.csv` (32 lignes de données), `journal_configuration.log`, `docs/preuves/configuration_modifiee.json`. Colonnes : `docs/TELEMETRIE.md`.

### Chronologie

| Heure (30/12) | Trace | Auteur |
|---|---|---|
| 15:34 | Réimport des données, courbe de difficulté réinitialisée | Développeur, avant la séance d'équilibrage du designer. Effet : les trois parties ont été jouées avec la courbe initiale |
| 15:56:43 | Chargement initial, aucune différence avec les valeurs embarquées | Développeur, avant la séance d'équilibrage du designer. Aucune valeur changée |
| 15:57:37 | F5 : graines de départ 200 → 500 | Développeur, avant la séance d'équilibrage du designer. Effet : les 500 graines sont restées actives pendant les trois parties |
| 15:58:02 et 15:58:12 | F5 : aucune différence | Développeur, avant la séance d'équilibrage du designer. Aucune valeur changée |
| 15:58:26 | **Partie 1** (500 graines) | Designer |
| 16:06:24 | **Partie 2** (500 graines) | Designer |
| 16:13:52 à 16:14:30 | Chargements à 800 graines, puis 200, puis 500 | Designer |
| 16:15:15 à 16:22:03 | Essai à 80 vies maximum | Designer |
| 16:22:18 | F5 refusé : graines de départ négatives | Designer |
| 16:28 | Simulation automatique (20 parties), voir le bloc ci-dessus | Designer |
| 17:21:14 | **Partie 3** (500 graines, dégâts relevés) | Designer |

### Configuration de chaque partie

Parties 1 et 2 : seul changement chargé, `starting_seeds` 200 → 500.

Partie 3 : Les modifications retenues par le designer : `starting_seeds` 200 → 500, et les dégâts ci-dessous. La limite de vies est revenue à 30.

| Protection | Dégâts parties 1 et 2 | Dégâts partie 3 | Facteur |
|---|---|---|---|
| épouvantail | 5,0 | 10,0 | ×2,00 |
| arroseur | 1,0 | 2,0 | ×2,00 |
| pulvérisateur | 6,0 | 12,0 | ×2,00 |
| granulés | 9,0 | 18,0 | ×2,00 |
| tracteur | 2,8 | 6,0 | ×2,14 |
| filet | 14,0 | 28,0 | ×2,00 |
| catapulte | 16,0 | 32,0 | ×2,00 |
| désherbant | 45,0 | 90,0 | ×2,00 |

La courbe de difficulté était la courbe **initiale**, pas celle dessinée par le designer le 26/12 : les PV par vague de la partie 3 correspondent à la courbe initiale (dégâts des vagues 4, 5, 6 et 8 dans le CSV : 580,11 ; 670,80 ; 1346,19 ; 2352,80, égaux à la colonne « avant » du tableau du 26/12 ci-dessus). Étant donné que le designer allait justement passer à l'équilibrage, nous avons convenu qu'il n'était pas nécessaire de re-dessiner sa courbe tout de suite.

### Comparaison des parties

| Mesure | Partie 1 | Partie 2 | Partie 3 |
|---|---|---|---|
| Heure de début | 15:58:26 | 16:06:24 | 17:21:14 |
| Identifiant | `20261230-155826-2c14` | `20261230-160624-7540` | `20261230-172114-f821` |
| Nuisibles apparus | 233 | 237 | 253 |
| Nuisibles éliminés | 193 | 187 | 253 |
| Nuisibles arrivés au potager | 28 | 36 | 0 |
| Taux de fuite (arrivés / apparus) | 12,0 % | 15,2 % | 0,0 % |
| Dégâts infligés | 14841,87 | 14606,88 | 19611,97 |
| Graines de départ | 500 | 500 | 500 |
| Graines gagnées (somme des lignes) | 1175 | 1132 | 1771 |
| Graines dépensées (somme des lignes) | 1560 | 1560 | 1830 |
| Graines restantes (calculées) | 115 | 72 | 441 |
| Dégâts par graine dépensée | 9,51 | 9,36 | 10,72 |
| Durée simulée (s) | 640,27 | 1206,90 | 526,30 |
| Vagues terminées | 9 | 9 | 10 |
| Résultat | Défaite en vague 10 | Défaite en vague 10 | Victoire |
| Protections posées en fin de partie | catapulte ×4, désherbant ×2, filet ×4, épouvantail ×2, arroseur ×4 | catapulte ×3, désherbant ×3, filet ×3, épouvantail ×3, arroseur ×4 | catapulte ×4, désherbant ×4, filet ×2, épouvantail ×5, arroseur ×3 |

### Détail par vague (apparus / éliminés / arrivés)

| Vague | Partie 1 | Partie 2 | Partie 3 |
|---|---|---|---|
| 1 | 8 / 8 / 0 | 8 / 8 / 0 | 8 / 8 / 0 |
| 2 | 16 / 16 / 0 | 16 / 16 / 0 | 16 / 16 / 0 |
| 3 | 16 / 16 / 0 | 16 / 16 / 0 | 16 / 16 / 0 |
| 4 | 16 / 16 / 0 | 16 / 11 / 5 | 16 / 16 / 0 |
| 5 | 19 / 19 / 0 | 19 / 19 / 0 | 19 / 19 / 0 |
| 6 | 26 / 25 / 1 | 26 / 21 / 5 | 26 / 26 / 0 |
| 7 | 27 / 21 / 6 | 31 / 31 / 0 | 31 / 31 / 0 |
| 8 | 26 / 15 / 11 | 26 / 12 / 14 | 26 / 26 / 0 |
| 9 | 49 / 45 / 4 | 49 / 47 / 2 | 49 / 49 / 0 |
| 10 | 30 / 12 / 6 (inachevée) | 30 / 6 / 10 (inachevée) | 46 / 46 / 0 |

Pour les défaites, la ligne de la vague 10 est calculée : total de la partie moins les vagues 1 à 9. Une vague est « terminée » même si des nuisibles sont passés.

### Faits observés

- Les deux premières parties sont perdues à la vague 10 avec les dégâts d'origine.
- Premières fuites : vague 6 en partie 1, vague 4 en partie 2, aucune en partie 3.
- La vague 8 est la vague terminée avec le plus de fuites : 11 sur 26 en partie 1, 14 sur 26 en partie 2.
- Les parties 1 et 2 dépensent le même nombre de graines (1560), avec des compositions différentes.
- La partie 3 élimine les 253 nuisibles apparus.

### Interprétations (non démontrées)

- La victoire de la partie 3 est cohérente avec la hausse des dégâts. Elle ne l'isole pas comme seule cause : les achats et leur ordre changent aussi d'une partie à l'autre.
- Une seule victoire sans aucune fuite peut indiquer un réglage devenu trop facile. Une partie ne suffit pas à le dire.

## Mise à jour des chiffres du premier tableau (01/01/2027)

| Mesure | Valeur au 01/01/2027 | Méthode |
|---|---|---|
| Tests C# purs | 46 réussis / 0 échoué | exécution hors Unity (.NET 8), avec un substitut minimal des assertions NUnit |
| Tests d'intégration Unity | 6 réussis / 0 échoué | Test Runner de Unity |
| Jeux de données fautifs | 17 dossiers | `donnees_invalides/` |
| Lignes des scripts / des tests | 5835 / 803 | `wc -l` sur les fichiers `.cs` |

## Simulation avec les valeurs proposées pour la version 1.0 (01/01/2027)

Code du projet exécuté hors Unity, 20 parties, graines 1 à 20, 500 graines de départ, dégâts relevés, courbe initiale.

| Mesure | Valeur | Avec les valeurs du dépôt |
|---|---|---|
| Victoires | 20 / 20 | 0 / 20 |
| Vagues vaincues (moyenne) | 10 | 6 |
| Vies restantes (moyenne) | 29,95 | 0 |
| Protections posées (moyenne) | 30,95 | 12,2 |
| Durée simulée (moyenne, s) | 270 | 191 |
