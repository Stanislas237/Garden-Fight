# Équilibrage et Balance Inspector

**Question** : quelle protection inflige le plus de dégâts par graine dépensée, et laquelle domine ?

## 1. Méthode
Chaque protection est testée seule, avec le même budget, les mêmes vagues et la même graine aléatoire, sur les cases couvrant le plus de chemin, avec le vrai moteur et des vies infinies.
**Ratio** = dégâts par graine ÷ médiane des protections hors contrôle. `Dominante` si le ratio atteint 1,5 ; `Faible` sous 1/1,5 ; l'arroseur (`Contrôle`) est jugé sur les secondes de ralentissement par graine.

## 2. Résultats de la version 1.0
Valeurs des points V1 à V4 du contrat, scénario « all » (vagues 1 à 10), budget 300, graine 42. Calculé le 01/01/2027 avec le code du projet, hors Unity.

| Rang | Protection | Copies | Dégâts/graine | Éliminations | % PV | Ratio | Verdict |
|---|---|---|---|---|---|---|---|
| 1 | Tracteur | 2 | 38,4 | 144 | 61 | 1,30 | Équilibrée |
| 2 | Épouvantail | 6 | 36,7 | 165 | 59 | 1,24 | Équilibrée |
| 3 | Granulés | 7 | 35,9 | 116 | 54 | 1,21 | Équilibrée |
| 4 | Désherbant | 1 | 29,6 | 37 | 27 | 1,00 | Équilibrée |
| 5 | Catapulte | 2 | 26,9 | 105 | 40 | 0,91 | Équilibrée |
| 6 | Pulvérisateur | 3 | 24,6 | 103 | 40 | 0,83 | Équilibrée |
| 7 | Arroseur | 5 | 16,2 | 71 | 26 | 0,55 | Contrôle (5,4 s ralenties/graine) |
| 8 | Filet | 3 | 15,5 | 46 | 20 | 0,52 | Faible (spécialiste air) |

**Réponse** : aucune protection n'atteint le seuil de domination. Le tracteur est la plus rentable.

Autres scénarios : hors contrôle et filet, les ratios vont de 0,92 à 1,08 sur les vagues 1 à 3 (budget 100) et de 0,82 à 1,12 sur les vagues 4 à 7. Le filet tombe à 0,15 sur les vagues 4 à 7 : il ne touche que les volants.

## 3. Avant et après la séance du 30/12

| Mesure | Avant (200 graines) | Après (500 graines, dégâts relevés) |
|---|---|---|
| Victoires du joueur automatique (20 parties) | 0 | 20 |
| Vagues vaincues en moyenne | 6 | 10 |
| Vies restantes en moyenne | 0 | 29,95 |
| Ratio du tracteur (scénario « all ») | 1,48 | 1,30 |

Parties humaines (détail dans `MESURES.md`) : deux défaites en vague 10 avec les anciens dégâts et 500 graines, puis une victoire sans aucune fuite avec les nouveaux.

**Lecture** : le réglage est passé d'un jeu perdu par le joueur automatique à un jeu gagné presque sans perte de vie. Il est probablement devenu facile. Pistes pour après la version 1.0 : dégâts ×1,5 au lieu de ×2, ou moins de graines de départ. Toute modification relève du designer.

## 4. Limites
- Test en isolation : pas de synergie entre protections.
- Quand « % PV » approche 100 %, la vague est trop facile et le classement ne départage plus.
- Budget 100 : le tracteur, la catapulte et le désherbant sont hors de prix ; le filet n'a pas de cible volante.
- Placement automatique et déterministe, pas optimal.
- Le joueur automatique n'est pas un humain ; une seule partie humaine a été jouée avec les nouvelles valeurs.

## 5. Historique
Premier passage : tracteur à ×1,77. Après ajout des projectiles : ×1,56, puis dégâts baissés de 3,0 à 2,8, soit ×1,48. Après la séance du 30/12 : ×1,30.
