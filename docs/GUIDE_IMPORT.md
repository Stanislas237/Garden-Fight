# Guide d'import des données

Dossier `donnees/`. Éditer avec Excel/LibreOffice (enregistrer en **CSV UTF-8**, séparateur `;`). Le lecteur accepte aussi `,` ou tabulation, et `0,5` comme `0.5`. Les lignes commençant par `#` sont ignorées. Importer ensuite : **Tools > Potager Defense > Import Designer Data** (Prévalider puis Importer). En cas d'erreur, rien n'est modifié ; le rapport est dans la fenêtre et dans `donnees/rapport_import.txt`.

## nuisibles.csv (une ligne = un nuisible)
| Colonne | Obligatoire | Sens |
|---|---|---|
| id | oui | identifiant unique sans espace (ex. `aphid`) |
| name, description | name oui | texte affiché |
| movement | oui | `Ground` (sol) ou `Air` |
| max_hp | oui | points de vie, > 0 |
| speed | oui | cases par seconde, > 0 |
| reward_seeds | oui | graines gagnées à la mort, >= 0 |
| damage_to_goal | oui | vies perdues s'il atteint le panier, >= 1 |
| armor | oui | réduction de dégâts 0 à 0,9 (0,3 = −30 %) |
| slow_resistance | oui | 0 = subit le ralentissement, 1 = immunisé |
| regen_per_second | oui | PV regagnés par seconde |
| spawn_on_death_id / _count | non | nuisible libéré à la mort et nombre (id existant, pas de boucle) |
| size | oui | taille d'affichage en cases (> 0) |
| color_hex | oui | couleur provisoire `#RRGGBB` |
| sprite_orient | non | `Rotate` (défaut) : le sprite pivote vers sa direction de marche ; `Flip` : miroir gauche/droite seulement (sprites de profil) ; `FlipTilt` : miroir selon le côté **puis** rotation résiduelle (jamais la tête en bas : fourmi, puceron, doryphore) ; `None` : ne tourne pas |
| sprite_facing_deg | non | direction regardée par le dessin : 0 = droite, 90 = haut, 180 = gauche, 270 = bas (défaut 0) |

## protections.csv
| Colonne | Sens |
|---|---|
| id, name, description | identité |
| attack_type | `SingleTarget` (1 à `max_targets` cibles), `Splash` (zone autour de la cible), `Aura` (jusqu'à `max_targets` cibles à chaque pulsation), `Slow` (cibles + ralentissement) |
| target_priority | `First` (le plus avancé), `Last`, `Strongest` (plus de PV), `Weakest`, `Closest` |
| cost | graines, entier > 0 |
| damage | dégâts par tir et par cible, >= 0 |
| range | portée en cases (> 0, <= taille du terrain) |
| fire_rate | tirs par seconde, > 0 |
| splash_radius | rayon de zone (obligatoire > 0 pour `Splash`) |
| max_targets | 1 à 32 |
| slow_factor / slow_duration | part de vitesse retirée (0 à 0,95) / durée (s) ; requis pour `Slow` |
| armor_pierce | part d'armure ignorée, 0 à 1 |
| hits_ground / hits_air | `true`/`false` (au moins un vrai) |
| projectile_sprite / projectile_speed | non | sprite du projectile (dossier `Enemies`, ex. `proj_pot`) et vitesse en cases/s. **0 = effet instantané** (pas de projectile). Avec un projectile, **dégâts et effets arrivent à l'impact** : un projectile à tête chercheuse dont la cible meurt avant est perdu ; un tir de zone (`Splash`) vise l'endroit où sera la cible |
| sprite_orient | `Flip` (défaut : miroir gauche/droite vers la cible), `FlipTilt` (miroir + inclinaison), `Rotate` (rotation complète, vues de dessus), `None` (ne se tourne jamais) |
| sprite_facing_deg | direction regardée par le dessin : 0 = droite, 180 = gauche |
| size, color_hex | affichage provisoire |

## vagues.csv (une ligne = un groupe) et vagues.json (une entrée = une vague)
`vagues.csv` : `wave_id;enemy_id;count;spawn_interval;start_delay` (nombre, secondes entre deux apparitions, délai avant le premier). `vagues.json` : `id`, `label`, `prep_time` (secondes avant lancement automatique si `auto_start_waves`), `clear_bonus` (graines). L'ordre dans le JSON = l'ordre de jeu. Chaque `wave_id` du CSV doit exister dans le JSON et inversement.

## difficulte.json et courbe de difficulté
La courbe est **dessinée à la souris dans Unity** (type `AnimationCurve`). Axe X : numéro de vague (1 à N). Axe Y : **niveau de difficulté** (1 = réglage de base, 2 = deux fois plus dur). Au début de chaque vague, le jeu lit la hauteur de la courbe et en déduit les multiplicateurs : `1 + (niveau - 1) x poids`, avec un poids par caractéristique (PV, vitesse, effectifs, graines).

`donnees/difficulte.json` ne sert qu'à **initialiser** la courbe et à fixer les poids :
```json
{ "weights": { "hp": 1.0, "speed": 0.125, "count": 0.25, "reward": 0.17 },
  "curve": [ { "time": 1, "value": 1.0, "in": 0.05, "out": 0.05 }, { "time": 10, "value": 2.2, "in": 0.25, "out": 0.25 } ] }
```
`time` = numéro de vague, `value` = niveau, `in`/`out` = tangentes (comme une `Keyframe` Unity ; une tangente infinie donne un palier). Après le premier import, **la courbe vit dans `Assets/Data/GameDataSet.asset` > Difficulty Curve** : l'import ne l'écrase plus (case « Réinitialiser la courbe » pour repartir du JSON). Poids et courbe sont validés (`DIFF_*`).

## configuration.json
`settings` (tous obligatoires) : `starting_seeds`, `starting_lives`, `max_lives` (plafond de la santé du potager, >= starting_lives), `lives_regen_per_second` (vies regagnées par seconde pendant une vague), `lives_on_wave_clear` (vies regagnées à chaque vague vaincue), `auto_start_waves`, `spawn_jitter` (0–0,5 : variation aléatoire des intervalles), `fixed_step_seconds` (pas de simulation, 0,005–0,1), `max_game_speed` (1–16), `max_steps_per_frame`, `max_enemies_per_wave`, `dominance_ratio_threshold` (> 1), `balance_test_budget`, `balance_test_max_seconds`, `telemetry_enabled`, `telemetry_decimal_separator` (`,` ou `.`).
`terrain` : `id`, `name`, `width`, `height`, `path` (points de virage `[x,y]` en cases, segments horizontaux/verticaux, de l'apparition au panier), `blocked_cells`.
`scenarios` : `id`, `name`, `first_wave`, `last_wave`, `seed`, `budget` (0 = `balance_test_budget`). `external` : listes blanches des champs modifiables hors build. `overrides` : valeurs appliquées par le fichier placé à côté du jeu (ignorées à l'import).

## Erreurs fréquentes
Les messages indiquent fichier, ligne, colonne et correction. Codes (ex. `DEF_COST_INVALID`) listés dans `donnees_invalides/README.md`.
