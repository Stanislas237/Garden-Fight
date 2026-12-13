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

## Résultat obtenu (valeurs provisoires, scénario « all », budget 300, graine 42)
| Rang | Protection | Copies | Dég./graine | Éliminations | % PV | Ratio | Verdict |
|---|---|---|---|---|---|---|---|
| 1 | Tracteur | 2 | 27,4 | 97 | 43 | 1,48 | Équilibrée (limite) |
| 2 | Granulés | 7 | 25,7 | 71 | 38 | 1,39 | Équilibrée |
| 3 | Épouvantail | 6 | 23,2 | 101 | 36 | 1,25 | Équilibrée |
| 4 | Catapulte | 2 | 18,5 | 90 | 27 | 1,00 | Équilibrée |
| 5 | Désherbant | 1 | 17,8 | 22 | 16 | 0,96 | Équilibrée |
| 6 | Pulvérisateur | 3 | 15,5 | 67 | 25 | 0,84 | Équilibrée |
| 7 | Filet | 3 | 10,4 | 31 | 13 | 0,56 | Faible (spécialiste air) |
| 8 | Arroseur | 5 | 9,3 | 32 | 15 | 0,50 | Contrôle (6,3 s ralenti/graine) |

Premier passage : le tracteur était **dominant** (ratio 1,77) ; ses dégâts sont passés de 4 à 3 et ceux du filet de 10 à 14 (valeurs provisoires). Le tracteur reste à la limite du seuil : **décision du designer requise**. Résultats à régénérer avec l'outil après toute modification.
