# Prompt sheet_002 — sheet_002_nuisibles_b_projectiles

Statut : **non genere** (a produire avec un generateur d'images, puis enregistrer en `sheet_002.png`, 1536x1536).

## Prompt (a copier tel quel)

Une planche de sprites de jeu video 2D, 9 objets disposes en grille 3x3, lus de gauche a droite puis de haut en bas.

Style : illustration 2D de jeu mobile, vue de dessus legerement inclinee (environ 20 degres), silhouettes simples et tres lisibles, volumes arrondis, contours doux brun fonce #4A3B2A d'epaisseur reguliere, aplats de couleur avec une seule ombre douce, aucun degrade complexe, aucun detail fin illisible a 64 pixels. Univers : potager miniature fantastique, chaleureux et ludique. Palette stricte : vert sauge #9DB78F, vert profond #2A4D38, terre cuite #C2735A, jaune graine #F2CC40, creme #F5EBCC, contour brun #4A3B2A.

Format : image carree 1536x1536 pixels, grille invisible 3 colonnes x 3 lignes, chaque cellule de 512x512 pixels. FOND : une couleur unie parfaitement uniforme #FF00FF (magenta) sur TOUTE l'image, sans degrade, sans ombre portee au sol, sans texture. Un seul objet par cellule, centre dans sa cellule, occupant au maximum 70 % de la largeur et de la hauteur de la cellule, avec au moins 40 pixels de fond visible a chaque bord de cellule. Aucun element ne deborde de sa cellule. Aucun texte, aucun chiffre, aucune lettre, aucune ligne de grille, aucune bordure, aucun filigrane. Proportions coherentes entre cellules. Ne pas utiliser du magenta/rose dans les objets.

Contenu des 9 cellules :
1. (ligne 1, colonne 1) Corbeau : gros oiseau sombre #2E2E3A ailes deployees vu de dessus, bec jaune
2. (ligne 1, colonne 2) Taupe : gros corps brun #5B4636 trapu, grandes pattes avant en pelle, nez rose clair
3. (ligne 1, colonne 3) Reine puceron : grand puceron vert #6E9B28 avec une petite couronne jaune
4. (ligne 2, colonne 1) Goutte d'eau bleue #4FA3D9 stylisee
5. (ligne 2, colonne 2) Petit nuage de pulverisation violet #8E5BC9
6. (ligne 2, colonne 3) Granule rond rouge #C94F4F
7. (ligne 3, colonne 1) Petit pot de terre cuite lance en l'air
8. (ligne 3, colonne 2) Goutte de desherbant verte #1F6F4A
9. (ligne 3, colonne 3) Filet circulaire creme deplie

## Prompt negatif
texte, lettres, chiffres, logo, filigrane, grille visible, bordures, ombre portee au sol, degrade de fond, plusieurs objets dans une cellule, objet coupe, photorealisme, personnage ou univers de jeu existant.

## Apres generation
1. Verifier visuellement : fond uni #FF00FF, rien ne deborde, 9 objets.
2. `python tools/sprites/extract_spritesheet.py docs/prompts_sprites/sheet_002.json chemin/sheet_002.png`
3. Lire le rapport ; regenerer la planche si une cellule est en ERREUR.
4. Voir `docs/prompts_sprites/GUIDE_IMPORT_SPRITES.md`.
