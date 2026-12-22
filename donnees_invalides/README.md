# Jeux de donnees volontairement fautifs

Chaque dossier = copie complete de `donnees/` avec UNE faute. Le validateur et le build DOIVENT les refuser.
Ils ne sont jamais utilises par le jeu : seuls les tests et `-gardenFightDataDir` les lisent.

| Cas | Code attendu | Faute |
|---|---|---|
| 01_id_manquant | `ENEMY_ID_MISSING` | Le premier nuisible n'a pas d'id. |
| 02_ids_dupliques | `DEF_ID_DUP` | Deux protections s'appellent "scarecrow". |
| 03_cout_negatif | `DEF_COST_INVALID` | Le cout de l'epouvantail vaut -50. |
| 04_pv_invalides | `ENEMY_HP_INVALID` | Les PV du puceron valent 0. |
| 05_portee_incoherente | `DEF_RANGE_INVALID` | La portee du desherbant (99) depasse le terrain. |
| 06_reference_inexistante | `WAVE_ENEMY_REF` | La vague w01 reference "dragon". |
| 07_vague_vide | `WAVE_EMPTY` | La vague w10 n'a plus aucun groupe. |
| 08_composition_impossible | `COMP_AIR_UNBEATABLE` | Aucune protection ne peut toucher les volants. |
| 09_parametre_obligatoire_absent | `CFG_MISSING_KEY` | Parametre obligatoire starting_lives supprime. |
| 10_colonne_manquante | `CSV_COLUMN_MISSING` | La colonne max_hp est absente de nuisibles.csv. |
| 11_chemin_diagonal | `TERRAIN_PATH_DIAGONAL` | Un segment du chemin est en diagonale. |
| 12_courbe_invalide | `DIFF_ORDER` | Les points de la courbe ne sont pas croissants. |
| 14_projectile_negatif | `DEF_PROJECTILE_SPEED` | La vitesse du projectile de la catapulte est negative. |
| 15_vies_max_trop_basses | `CFG_MAXLIVES_INVALID` | max_lives (5) est inferieur a starting_lives. |
| 16_courbe_un_seul_point | `DIFF_EMPTY` | La courbe de difficulte n'a qu'un point. |
| 17_courbe_negative | `DIFF_MULTIPLIER_INVALID` | La courbe donne un niveau negatif : multiplicateurs <= 0. |
| 13_json_casse | `JSON_SYNTAX` | vagues.json est syntaxiquement invalide. |
