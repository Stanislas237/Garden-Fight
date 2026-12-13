# Importer les sprites dans Unity

1. Generer la planche (prompt `sheet_00X.md`), la sauvegarder hors du depot ou dans `docs/prompts_sprites/` (non versionnee si lourde).
2. `pip install -r tools/sprites/requirements.txt`, puis `python tools/sprites/extract_spritesheet.py docs/prompts_sprites/sheet_00X.json sheet_00X.png`.
3. Les PNG arrivent dans `Assets/Art/Resources/Sprites/<categorie>/<id>.png` (ex. `enemies/aphid.png`). Le jeu charge automatiquement `Resources/Sprites/enemies/<id>` : si le fichier existe, il remplace le carre provisoire ; sinon le carre est conserve.
4. Reglages d'import (a appliquer une fois dans l'Inspector, ou via Presets) : Texture Type = Sprite (2D and UI), Sprite Mode = Single, Pixels Per Unit = 512 (1 cellule = 1 case), Pivot = Center, Mesh Type = Full Rect, Filter = Bilinear, Compression = None, Generate Mip Maps = off, Alpha Is Transparency = on.
5. Les `id` des cellules doivent etre identiques aux `id` des CSV (`aphid`, `scarecrow`...). Terrain : `terrain/tile` est utilise pour le sol.
6. Lisibilite : verifier chaque sprite a 64 px de large sur un telephone.
