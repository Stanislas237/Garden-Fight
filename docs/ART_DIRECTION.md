# Direction artistique — Garden Fight

Univers : potager miniature fantastique, chaleureux, ludique, legerement strategique. Aucune reference a un jeu existant ; aucun asset externe.

## Palette (stricte)
| Role | Couleur |
|---|---|
| Vert sauge (herbe, boutons) | `#9DB78F` |
| Vert profond (fond UI, contours sombres) | `#2A4D38` |
| Terre cuite (chemin, accents) | `#C2735A` |
| Jaune graine (monnaie, mise en avant) | `#F2CC40` |
| Creme (panneaux, texte sur fond sombre) | `#F5EBCC` |
| Contour | brun `#4A3B2A` |

## Style et perspective
Vue de dessus legerement inclinee (~20 degres). Formes arrondies, volumes simples, contours doux d'epaisseur constante, un seul niveau d'ombre. Pas de texture fine.

## Silhouettes
Chaque nuisible se reconnait a sa silhouette seule (ovale = puceron, spirale = escargot, ailes ouvertes = papillon/corbeau). Les volants ont une ombre portee decalee dans le jeu (rotation 45 degres en provisoire). Les protections sont des objets de jardin detournes (epouvantail, arroseur, pulverisateur, tracteur...).

## Dimensions de reference
1 case = 1 unite Unity = 512 px (PPU 512). Planche source 1536x1536, cellule 512x512, objet <= 70 % de la cellule, marge de securite 24 px a l'export. Taille a l'ecran visee : nuisible 0,4 a 0,9 case, protection 0,6 a 1,0 case.

## Lisibilite mobile
Chaque sprite doit rester identifiable a 64 px. Contraste minimum : contour fonce sur toute forme. Zones tactiles >= 48 dp (boutons de reference 1920x1080 : >= 150 px de haut en bas de l'ecran). Ne jamais coder une information par la couleur seule (forme + taille aussi).

## Regles de coherence
1. Meme epaisseur de contour partout. 2. Meme direction de lumiere (haut-gauche). 3. Palette stricte ci-dessus. 4. Fond de planche magenta uni `#FF00FF` (couleur absente des sprites). 5. Pas de texte dans les images ; les libelles sont en TextMeshPro. 6. Les prompts sont dans `docs/prompts_sprites/` ; toute nouvelle planche incremente l'id (`sheet_007`...).

## Orientation des défenses (relevé sprite par sprite)
Chaque protection se tourne vers l'ennemi qu'elle cible, y compris entre deux tirs (elle garde la dernière direction quand plus rien n'est à portée). Règle par protection dans `donnees/protections.csv` (`sprite_orient`, `sprite_facing_deg`) :

| Protection | Ce que montrent le sprite et les cadres | Règle | Direction du dessin |
|---|---|---|---|
| scarecrow | frontal et symétrique ; le coup part vers la droite | `Flip` (miroir) | 0° (droite) |
| sprinkler | vue de profil, jet vers la droite | `FlipTilt` (miroir + inclinaison) | 0° |
| sprayer | vue de profil, buse vers la droite | `FlipTilt` | 0° |
| pellets | la boîte bascule vers la droite | `Flip` | 0° |
| tractor | vue 3/4, faux vers la gauche (pas d'animation) | `Flip` | 180° (gauche) |
| net | deux piquets et filet symétriques | `None` (ne se tourne jamais) | — |
| catapult | bras et pot vers la droite | `Flip` | 0° |
| herbicide | jet vers la droite | `FlipTilt` | 0° |

`Flip` = miroir gauche/droite selon le côté de la cible. `FlipTilt` = miroir + inclinaison de 35° au plus vers la hauteur de la cible. `Rotate` (rotation complète) n'est utilisé que pour des dessins vus de dessus ; il retournerait une vue de profil à l'envers. Règle pour les nouvelles planches : le sujet regarde vers la **droite** (`sprite_facing_deg` = 0).

Le sprite de repos est le **cadre 1 de l'animation de tir** quand elle existe (constante `IdleIsFirstFrame` dans `BoardView`) : plusieurs animations (arroseur, pulvérisateur, désherbant) ne reprennent pas exactement le dessin du sprite fixe, et alterner les deux faisait « sauter » le dessin à chaque tir. Les cartes de l'interface utilisent encore le sprite fixe.

## Orientation des ennemis (mise à jour)
Fourmi, puceron et doryphore regardent à gauche dans leurs animations : mode `FlipTilt` (miroir selon le sens de marche, puis rotation résiduelle) au lieu d'une rotation de 180° qui les retournait la tête en bas. Les autres (chenille, corbeau, sauterelle, taupe, papillon, reine, limace, escargot, guêpe) sont conservés tels quels.
