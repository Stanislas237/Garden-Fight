# Télémétrie

Un fichier par jour : `telemetrie/telemetrie_AAAAMMJJ.csv` (à côté de l'exécutable en build, racine du projet dans l'éditeur). UTF-8 avec BOM, séparateur `;` : **double-clic dans Excel**. Décimale réglée par `telemetry_decimal_separator`. Désactivable (`telemetry_enabled`).

| Colonne | Sens |
|---|---|
| partie_id | `AAAAMMJJ-HHMMSS-xxxx`, une valeur par partie |
| terrain | id du terrain |
| vague_id | id de la vague vaincue, ou `TOTAL` (ligne de fin de partie) |
| temps_s | temps de jeu simulé écoulé (secondes) |
| nuisibles_apparus / _elimines / _arrives | pour cette vague (TOTAL : toute la partie) ; apparus inclut les nuisibles libérés à la mort |
| graines_gagnees / graines_depensees | depuis la ligne précédente |
| protections_utilisees | protections posées à cet instant, ex. `scarecrowx3|netx1` |
| degats_infliges | dégâts réellement infligés (sans excédent) |
| resultat | `EnCours` (ligne de vague), `Victoire` ou `Defaite` (ligne TOTAL) |

Lecture : par vague, `arrives / apparus` = taux de fuite ; ligne TOTAL pour le résultat. Une défaite en cours de vague n'écrit que la ligne TOTAL. Le temps est le temps simulé (non affecté par la pause, multiplié par la vitesse de jeu).
