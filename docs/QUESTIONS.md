# Questions du designer

| # | Question | Comment y répondre | Statut |
|---|---|---|---|
| Q1 | Quelle protection rapporte le plus de dégâts par graine et laquelle domine ? | Balance Inspector, scénario « all », colonnes Dég./graine et Verdict | Outil livré (S3) ; résultat provisoire dans `EQUILIBRAGE.md` |
| Q2 | Le premier achat est-il pertinent au départ (200 graines) ? | Scénario « early » (budget 100) : comparer les rangs | Outil livré |
| Q3 | Les volants (papillon, guêpe, corbeau) sont-ils trop dangereux sans filet ? | Placer uniquement épouvantail/désherbant dans le Balance Inspector et lire « % PV » sur « mid » | À étudier |
| Q4 | L'arroseur vaut-il son prix ? | Colonne « Ralenti/graine » ; comparer deux configurations avec et sans arroseur dans une partie réelle | Mesure partielle (S3), valeur en mix à étudier (S5) |
| Q5 | Quelle vague provoque le plus de défaites ? | Télémétrie (`docs/TELEMETRIE.md`) : lignes avec `resultat = Defaite` | Données à collecter (S5) |
| Q6 | Quelle forme de courbe de difficulté donne la meilleure progression ? | Modifier `difficulte.json` (linear/smoothstep/step) et relancer le Balance Inspector et la simulation | Format livré ; interface S4 |
| Q7 | Une nouvelle valeur casse-t-elle une partie ? | Import (validation) puis comparaison d'instantanés | Outil livré |
