# Planches à (re)générer

Règle commune à TOUTES les nouvelles planches d'animation : **le sujet regarde vers la DROITE** (comme il avance en vue de profil ou de dessus). Les planches déjà reçues regardent dans des directions variées : le champ `sprite_facing_deg` de `donnees/nuisibles.csv` compense (voir `docs/GUIDE_IMPORT.md`).

Ajouter à la fin de chaque prompt d'animation (remplace l'ancien paragraphe sur le mouvement) :

> Exagère le mouvement : les 4 cadres doivent être distincts au premier coup d'œil, même réduits à 64 px. Cadre 1 = pose extrême A, cadre 2 = pose intermédiaire, cadre 3 = pose extrême opposée à A, cadre 4 = pose intermédiaire. Amplitude visible : pattes ou membres qui changent nettement de position, corps qui monte et descend d'environ 8 % de sa hauteur, antennes/ailes/tentacules qui changent d'angle. Le dessin, les couleurs et la taille du sujet restent identiques à la référence ; seule la pose change.

## Planches manquantes

| Manifeste | Fichier attendu | Contenu | Pourquoi |
|---|---|---|---|
| S11 | `sheet_011.png` | moth + wasp | **Le fichier actuel `sheet_012.png` contient déjà moth + wasp : renommez-le `sheet_011.png`.** |
| S12 | `sheet_012.png` | **crow + queen_aphid** (marche) | jamais générée |
| S17 | `sheet_017.png` | snail + mole (marche, mouvement plus ample) | mouvement trop faible (mole 6,8 %, snail 10,7 %) |
| S18 | `sheet_018.png` | sprinkler (tir, mouvement plus ample) | mouvement trop faible (8,3 %) |

Les planches S17 et S18 sont découpées **après** S09, S10 et S13 : leurs fichiers remplacent ceux de la première version (mêmes noms).

Prompts : reprendre `sheet_012.md` (crow + queen_aphid), `sheet_009.md`/`sheet_010.md` (snail + mole : une seule planche, 4 cadres chacun) et `sheet_013.md` (sprinkler seul : 4 cadres, le reste de la planche vide), en ajoutant le paragraphe ci-dessus.

## Constat du 14/12 sur le dépôt (défenses)
- Il n'existe **aucune planche tracteur + filet** (S15). Les cadres `tractor_fire_*` et `net_fire_*` qui existaient étaient des copies de la catapulte et du désherbant : ils ont été **retirés** (le tracteur et le filet restent donc statiques).
- Contenu réel des fichiers : `sheet_014` = épouvantail + arroseur, `sheet_015` = pulvérisateur + granulés, `sheet_016` = catapulte + désherbant. Les identifiants du manifeste (S13 à S16) ne correspondent pas aux numéros de fichiers : **toujours donner explicitement le couple `-Planche` / `-Id` au découpage** (S13 ← sheet_014, S14 ← sheet_015, S16 ← sheet_016).
- À générer : **S15 = tracteur + filet** (`sheet_015.png` est déjà pris : l'enregistrer sous `sheet_019.png` et lancer `-Planche sheet_019.png -Id S15`). Le tracteur est dessiné vu de 3/4 regardant à gauche : demander « regarde vers la DROITE ».
- Dessins qui diffèrent du sprite fixe : arroseur (fixe bleu/gris, S18 vert), pulvérisateur (fixe avec tuyau, cadres sans tuyau), désherbant (fixe en bidon, cadres en bouteille). À harmoniser en joignant bien le sprite fixe comme référence.

## Mouvement mesuré (pourcentage de pixels qui changent entre deux cadres, planches reçues)
Faibles (< 12 %) : mole 6,8 · sprinkler 8,3 · snail 10,7. Limites : ant 13,4 · beetle 14,7 · net 15,6 · aphid 15,7. Bons : tous les autres (19 à 45 %). Mesure indicative : elle ne distingue pas un déplacement d'une déformation.
