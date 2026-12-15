# Prompt sheet_008 — animation walk : Sauterelle, Limace

Statut : **non genere**. A enregistrer en `sheet_008.png` (1536x1536).

**Images de reference a joindre au generateur** : le sprite statique actuel de chaque personnage (`grasshopper.png`, `slug.png`, dans `Assets/Art/Resources/Sprites/enemies/`). Consigne : conserver EXACTEMENT le meme design, les memes couleurs, les memes proportions et la meme orientation que la reference ; seule la pose change entre les cadres.

## Prompt (a copier tel quel)

Une planche d'animation de jeu video 2D : 2 personnages/objets, 4 cadres chacun, disposes en grille 3x3 lue de gauche a droite puis de haut en bas. Chaque groupe de 4 cadres consecutifs est une boucle d'animation (se termine pour revenir au cadre 1) ; les 4 cadres d'un meme groupe doivent avoir exactement la meme taille, le meme centre et le meme point d'ancrage : seule la pose change.

Meme style que les planches existantes : illustration 2D de jeu mobile, vue de dessus legerement inclinee (~20 degres), silhouettes simples, volumes arrondis, contours doux brun fonce #4A3B2A d'epaisseur constante, aplats avec une seule ombre douce, lumiere venant du haut-gauche. Palette stricte : vert sauge #9DB78F, vert profond #2A4D38, terre cuite #C2735A, jaune graine #F2CC40, creme #F5EBCC, contour brun #4A3B2A.

Format : image carree 1536x1536 px, grille invisible 3x3, cellules de 512x512 px. FOND : couleur unie parfaitement uniforme #FF00FF sur toute l'image, sans degrade ni ombre au sol. Un seul dessin par cellule, centre, <= 70 % de la cellule, au moins 40 px de fond a chaque bord de cellule, rien ne deborde. Aucun texte, chiffre, lettre, ligne de grille, bordure, filigrane. Pas de flou de mouvement, pas d'effet de vitesse. Pas de magenta/rose dans les dessins.

Contenu :
- Cellules 1 a 4 (ligne 1, colonne 1 jusqu'a ligne 2, colonne 1) : **Sauterelle**, 4 cadres successifs. Mouvement : petit saut : pattes arriere repliees (1), poussee (2), corps en l'air pattes etirees (3), reception (4).
- Cellules 5 a 8 (ligne 2, colonne 2 jusqu'a ligne 3, colonne 2) : **Limace**, 4 cadres successifs. Mouvement : ondulation du pied : le corps s'etire (1), se contracte (2), s'etire (3), se contracte (4), tentacules qui oscillent.
- Cellule 9 (ligne 3, colonne 3) : laisser entierement vide (fond #FF00FF uni).

## Prompt negatif
texte, lettres, chiffres, grille visible, bordures, ombre portee au sol, degrade de fond, flou de mouvement, lignes de vitesse, design different de la reference, taille ou position qui change entre les cadres, objet coupe.

## Apres generation
1. Verifier : 8 dessins, 4 cadres coherents par groupe, cellule 9 vide.
2. `.\tools\sprites\decouper_planches.ps1 -Planche .\tools\sprites\sheet_008.png -Id S08`
3. Les PNG arrivent dans `Assets/Art/Resources/Sprites/<dossier>/` (voir `tools/sprites/planches.json`, planche S08).
4. Import Unity : voir `GUIDE_IMPORT_SPRITES.md` (PPU 512).
