# Fiche du jeu — Garden Fight

**Concept** : tower defense 2D dans un potager miniature fantastique. Des nuisibles suivent un chemin vers un panier de légumes ; le joueur dépense des graines pour poser des protections (objets de jardinage détournés).
**Public** : joueurs occasionnels sur mobile, parties courtes (10 vagues ≈ 8 à 12 min). **Plateforme** : mobile (Android/iOS), test sur PC dans l'éditeur.

## Boucle de gameplay
Observer la vague suivante (info) → acheter et placer des protections → lancer la vague (ou attendre le compte à rebours si activé) → les nuisibles avancent, les protections tirent → les éliminations rapportent des graines, un bonus tombe à la fin de la vague → réinvestir.

## Contrôles
Toucher/cliquer une protection en bas pour la sélectionner, puis une case libre pour la poser. Toucher une protection posée : portée et fiche. Toucher un nuisible : fiche. Boutons : Lancer la vague, vitesse (x1, x2, x4), Pause. Éditeur : **F5** recharge les données.

## Règles
Victoire : toutes les vagues lancées et tous les nuisibles éliminés (y compris ceux libérés à la mort d'un autre) avec au moins 1 vie. Défaite : vies à 0. Un nuisible qui atteint le panier retire `damage_to_goal` vies. **La santé du potager se régénère** : environ +1 vie toutes les 10 s pendant qu'une vague est en cours, +4 vies à chaque vague vaincue, avec un maximum (valeurs provisoires dans `configuration.json` : `lives_regen_per_second`, `lives_on_wave_clear`, `max_lives`).

## Ressources
**Graines** : départ, récompense par nuisible, bonus de fin de vague. Dépense : achat de protections (pas de revente dans cette version). **Vies** : 20 au départ, maximum 30 (valeurs provisoires).

## Nuisibles (12, valeurs provisoires)
| Nom | Déplacement | PV | Vitesse | Récompense | Armure |
|---|---|---|---|---|---|
| Puceron | Ground | 12,0 | 1,3 | 2 | 0,0 |
| Fourmi | Ground | 20,0 | 1,7 | 3 | 0,05 |
| Sauterelle | Ground | 14,0 | 2,6 | 4 | 0,0 |
| Limace | Ground | 60,0 | 0,7 | 6 | 0,1 |
| Escargot | Ground | 90,0 | 0,5 | 9 | 0,4 |
| Chenille | Ground | 45,0 | 1,0 | 5 | 0,0 |
| Doryphore | Ground | 80,0 | 0,9 | 8 | 0,3 |
| Taupe | Ground | 400,0 | 0,6 | 40 | 0,25 |
| Papillon de nuit | Air | 16,0 | 2,0 | 4 | 0,0 |
| Guepe | Air | 30,0 | 2,4 | 6 | 0,1 |
| Corbeau | Air | 120,0 | 1,4 | 14 | 0,2 |
| Reine puceron | Ground | 100,0 | 0,9 | 10 | 0,0 |

## Protections (8, valeurs provisoires)
| Nom | Type | Coût | Dégâts | Portée | Cadence | Cibles max |
|---|---|---|---|---|---|---|
| Epouvantail | SingleTarget | 50 | 5,0 | 2,5 | 1,5 | 1 |
| Arroseur | Slow | 60 | 1,0 | 2,2 | 1,0 | 3 |
| Pulverisateur | Splash | 100 | 6,0 | 2,4 | 1,0 | 1 |
| Granules anti-limaces | SingleTarget | 40 | 9,0 | 1,6 | 0,8 | 1 |
| Tracteur | Aura | 150 | 3,0 | 1,5 | 4,0 | 6 |
| Filet anti-oiseaux | SingleTarget | 80 | 14,0 | 3,2 | 1,0 | 1 |
| Catapulte a pots | Splash | 140 | 16,0 | 4,2 | 0,5 | 1 |
| Desherbant | SingleTarget | 170 | 45,0 | 4,8 | 0,35 | 1 |

## Direction artistique
Voir `docs/ART_DIRECTION.md` (palette sauge/vert profond/terre cuite/jaune graine/crème, vue de dessus, silhouettes lisibles).

## Objectifs d'équilibrage
Aucune protection ne doit dominer : le rapport dégâts/graine de chacune reste entre 1/1,5 et 1,5 fois la médiane sur les scénarios de test. Le contrôle (arroseur) se juge sur sa valeur de ralentissement, la spécialiste aérienne (filet) sur les vagues aériennes. Le choix doit dépendre du coût, du type de nuisible (sol/air, armure, groupes) et de la composition des vagues. Valeurs à valider par le designer.

## Courbe de difficulté
La difficulté des vagues suit une **courbe dessinée par le designer** dans Unity (axe X : numéro de vague, axe Y : niveau de difficulté, 1 = réglage de base). Au début de chaque vague, le jeu lit la hauteur de la courbe et ajuste les points de vie, la vitesse, le nombre de nuisibles et les graines gagnées. Les mesures et observations sont dans `MESURES.md`.
