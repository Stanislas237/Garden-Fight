# Importer les sprites dans Unity

1. Générer la planche à partir de son prompt (`docs/prompts_sprites/sheet_0XX.md`), l'enregistrer en `tools/sprites/sheet_0XX.png`.
2. Découper (Windows PowerShell 5.1) : `.\tools\sprites\decouper_planches.ps1 -Planche .\tools\sprites\sheet_0XX.png -Id S0X`. Tout est décrit dans **`tools/sprites/planches.json`** (une entrée par planche : grille, nom, dossier, taille de chaque sprite).
3. Les PNG arrivent dans `Assets/Art/Resources/Sprites/<Dossier>/<nom>.png`. **La casse des dossiers compte** (`Terrain`, `Enemies`, `Defenses`, `Icons`, `UI`, `Anim/Enemies`, `Anim/Defenses`) : Android distingue majuscules et minuscules, le code utilise exactement ces noms.
4. Animations : cadres `<id>_walk_0..3` (nuisibles) et `<id>_fire_0..3` (protections) dans `Anim/...`. Les cadres d'une même animation (propriété `clip`) partagent le même recadrage : ne jamais les découper à la main un par un. Le jeu repasse automatiquement au sprite fixe si les cadres sont absents.
5. Réglages d'import : le preset `Assets/Art/Resources/TextureImporter.preset` s'applique ; PPU 512 recommandé, mais le jeu redimensionne d'après la taille réelle du sprite.
6. Terrain : les tuiles `tile_grass`, `tile_soil`, `path_straight`, `path_corner` sont étirées (`stretch: true`) pour remplir la case sans marge ; `path_straight` relie gauche-droite, `path_corner` relie gauche-bas (le code les fait pivoter).
7. Orientation : `donnees/nuisibles.csv`, colonnes `sprite_orient` (`Rotate` = le sprite pivote vers sa direction ; `Flip` = miroir gauche/droite pour les sprites de profil) et `sprite_facing_deg` (direction regardée par le dessin : 0 droite, 90 haut, 180 gauche, 270 bas). Après import (`Import Designer Data`), rejouer et ajuster.
8. Lisibilité : vérifier chaque sprite à 64 px de large sur téléphone.
