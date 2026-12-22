# Équilibrage et Balance Inspector

**Question** : quelle protection inflige le plus de dégâts par graine dépensée, et laquelle domine ?

## Méthode
Pour un scénario (vagues, graine aléatoire, budget) chaque protection est testée **seule** : elle est posée en autant d'exemplaires que le budget le permet, sur les cases couvrant le plus de chemin, puis la partie est simulée avec le vrai moteur (vies infinies pour que tous les nuisibles traversent). On mesure : dégâts réellement infligés (jamais plus que les PV restants), graines dépensées, dégâts/graine, nombre de cibles touchées (hits), éliminations, % des PV totaux des nuisibles, secondes de ralentissement/graine.
**Ratio** = dégâts/graine ÷ médiane (protections hors contrôle). Verdict : `DOMINANTE` si ratio ≥ `dominance_ratio_threshold` ; `Faible` si ≤ 1/seuil ; `Contrôle` pour le type Slow (non jugé sur les dégâts) ; sinon `Équilibrée`.

## Limites d'interprétation
- Test en isolation : pas de synergie (le ralentissement augmente les dégâts des autres).
- **Saturation** : si « % PV » approche 100 %, la vague est trop facile et le classement ne départage plus.
- Spécialistes (filet = air seulement) : lire un scénario où les volants sont nombreux ; leur dégâts/graine sur toutes les vagues est mécaniquement plus bas.
- Zone : les protections de zone touchent plus de cibles (colonne Cibles) : leur valeur dépend de la densité des vagues.
- Le placement est automatique et déterministe, pas optimal.

## Résultat obtenu (valeurs provisoires, scénario « all », budget 300, graine 42 — avec projectiles et courbe de Hermite)
| Rang | Protection | Copies | Dég./graine | Éliminations | % PV | Ratio | Verdict |
|---|---|---|---|---|---|---|---|
| 1 | Tracteur | 2 | 25,2 | 91 | 41 | 1,48 | Équilibrée (limite du seuil 1,5) |
| 2 | Granulés | 7 | 24,8 | 72 | 38 | 1,46 | Équilibrée |
| 3 | Épouvantail | 6 | 23,1 | 110 | 37 | 1,36 | Équilibrée |
| 4 | Désherbant | 1 | 17,0 | 21 | 16 | 1,00 | Équilibrée |
| 5 | Catapulte | 2 | 16,4 | 79 | 25 | 0,96 | Équilibrée |
| 6 | Pulvérisateur | 3 | 14,6 | 65 | 24 | 0,86 | Équilibrée |
| 7 | Filet | 3 | 9,3 | 26 | 12 | 0,55 | Faible (spécialiste air) |
| 8 | Arroseur | 5 | 9,0 | 32 | 15 | 0,53 | Contrôle (6,1 s ralenti/graine) |

Historique : le tracteur dominait à ×1,77 au premier passage ; avec les projectiles (les autres protections perdent un peu de rendement pendant le vol, le tracteur reste instantané) il est repassé à ×1,56 : ses dégâts ont été baissés de 3,0 à 2,8 (provisoire). **Décision du designer requise** : le tracteur et les granulés sont à la limite du seuil. Résultats à régénérer avec l'outil après toute modification.

Effet des projectiles : un tir à tête chercheuse peut être « perdu » si la cible meurt avant l'impact (surtout quand plusieurs protections visent le même ennemi) ; un tir de zone vise l'endroit où sera la cible, mais un ennemi rapide peut y échapper.
