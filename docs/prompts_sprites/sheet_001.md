# Prompt sheet_001 — sheet_001_nuisibles_a

Statut : **non genere** (a produire avec un generateur d'images, puis enregistrer en `sheet_001.png`, 1536x1536).

## Prompt (a copier tel quel)

Une planche de sprites de jeu video 2D, 9 objets disposes en grille 3x3, lus de gauche a droite puis de haut en bas.

Style : illustration 2D de jeu mobile, vue de dessus legerement inclinee (environ 20 degres), silhouettes simples et tres lisibles, volumes arrondis, contours doux brun fonce #4A3B2A d'epaisseur reguliere, aplats de couleur avec une seule ombre douce, aucun degrade complexe, aucun detail fin illisible a 64 pixels. Univers : potager miniature fantastique, chaleureux et ludique. Palette stricte : vert sauge #9DB78F, vert profond #2A4D38, terre cuite #C2735A, jaune graine #F2CC40, creme #F5EBCC, contour brun #4A3B2A.

Format : image carree 1536x1536 pixels, grille invisible 3 colonnes x 3 lignes, chaque cellule de 512x512 pixels. FOND : une couleur unie parfaitement uniforme #FF00FF (magenta) sur TOUTE l'image, sans degrade, sans ombre portee au sol, sans texture. Un seul objet par cellule, centre dans sa cellule, occupant au maximum 70 % de la largeur et de la hauteur de la cellule, avec au moins 40 pixels de fond visible a chaque bord de cellule. Aucun element ne deborde de sa cellule. Aucun texte, aucun chiffre, aucune lettre, aucune ligne de grille, aucune bordure, aucun filigrane. Proportions coherentes entre cellules. Ne pas utiliser du magenta/rose dans les objets.

Contenu des 9 cellules :
1. (ligne 1, colonne 1) Puceron : petit corps ovale vert clair #9BCB3C, deux antennes courtes, six pattes minuscules
2. (ligne 1, colonne 2) Fourmi : corps brun #7A3B1E en trois segments, grosses mandibules, six pattes
3. (ligne 1, colonne 3) Sauterelle : corps vert-jaune #C8D44A allonge, longues pattes arriere repliees
4. (ligne 2, colonne 1) Limace : corps mou beige #B58A5B allonge, deux tentacules oculaires
5. (ligne 2, colonne 2) Escargot : corps creme et coquille spirale #D9A066 epaisse
6. (ligne 2, colonne 3) Chenille : trois a quatre segments ronds verts #5FA83C, petites pattes
7. (ligne 3, colonne 1) Doryphore : carapace bombee jaune #E0A526 rayee de brun, pattes courtes
8. (ligne 3, colonne 2) Papillon de nuit : ailes deployees creme #E6DDC4, corps fin, vu de dessus
9. (ligne 3, colonne 3) Guepe : corps jaune #F2C230 raye de noir, ailes translucides, dard visible

## Prompt negatif
texte, lettres, chiffres, logo, filigrane, grille visible, bordures, ombre portee au sol, degrade de fond, plusieurs objets dans une cellule, objet coupe, photorealisme, personnage ou univers de jeu existant.

## Apres generation
1. Verifier visuellement : fond uni #FF00FF, rien ne deborde, 9 objets.
2. `python tools/sprites/extract_spritesheet.py docs/prompts_sprites/sheet_001.json chemin/sheet_001.png`
3. Lire le rapport ; regenerer la planche si une cellule est en ERREUR.
4. Voir `docs/prompts_sprites/GUIDE_IMPORT_SPRITES.md`.
