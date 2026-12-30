# Préparation des jalons S4, S5, S6 (rien n'est déclaré terminé)

| Jalon | Élément | État |
|---|---|---|
| S4 | Courbe de difficulté **dessinée à la souris** (`AnimationCurve` dans `GameDataSet`), axes : X = numéro de vague, Y = niveau de difficulté | **Fait** (code + éditeur) ; interface = l'éditeur de courbe d'Unity avec aperçu des multiplicateurs |
| S4 | Lecture runtime : hauteur lue au début de chaque vague, multiplicateurs hp / vitesse / effectifs / graines | **Fait** (testé : changer la courbe change la vague, sans toucher au code) |
| S4 | Équivalence avec `AnimationCurve.Evaluate` d'Unity | Test écrit (`UnityOnly`), **non exécuté ici** |
| S5 | Fichier de configuration à côté du build, F5, validation, repli sans blocage, journal daté des valeurs changées | **Code et tests purs faits et validés** |
| S5 | Télémétrie CSV | **Code et tests faits et validés** ; lecture dans Excel non vérifiée |
| S5 | Simulation accélérée déterministe + simulation complète avec joueur automatique + comparaison | **Fait** (testé ; menu *Playtest*) ; observation dans `MESURES.md` |
| S5 | Comparaison de résultats | **Fait** pour le Balance Inspector |
| S6 | **Contrat final signé** : impression, signatures manuscrites, photo `CONTRAT_signe.jpg` à côté de `CONTRAT.md` | **À faire — au plus tard le 10 janvier 2027** (brouillon rédigé : `CONTRAT.md`) |
| S6 | Rapport, guide designer | Squelette (`RAPPORT.md`) ; `GUIDE_DESIGNER.md` à jour |
| S6 | Build exécutable, vidéo, release v1.0, mobile | **À faire** |
