# Contrat designer ↔ développeurs (version initiale, à discuter)

Parties : équipe de développement et designer (voir `EQUIPE.md`).

## Clauses proposées
1. **Source de vérité** : les fichiers de `donnees/` sont modifiés par le designer ; les développeurs ne changent jamais une valeur d'équilibrage sans son accord.
2. **Valeurs provisoires** : toutes les valeurs livrées en S1–S3 sont provisoires jusqu'à validation du designer (`docs/EQUILIBRAGE.md`).
3. **Autonomie** : le designer peut modifier, importer, tester et comparer sans toucher au code (`docs/GUIDE_DESIGNER.md`).
4. **Validation** : toute donnée invalide est refusée à l'import et au build avec un message compréhensible.
5. **Questions** : le designer formule des questions d'équilibrage ; les développeurs répondent par un outil ou une mesure (`docs/QUESTIONS.md`).
6. **Réglage dans le build** : seuls les paramètres de la liste blanche (`configuration.json > external`) sont modifiables hors build.
8. **Changements** : une demande hors périmètre est notée dans `DECISIONS.md` avec son impact.
9. **Propriété et crédits** : voir `CREDITS.md`.
