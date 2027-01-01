# Contrat designer – programmeur : Garden Fight

**Version 1.0 du 1er janvier 2027.** Elle n'engage les parties qu'une fois signée (voir section 7).

**Programmeur** : PONE KAMGA DIEUDONNE STANISLAS, matricule 22P007.
**Designer (client)** : EKANGA MAMA MAXIME FRANÇOIS.

## 1. Objet
Ce contrat dit qui décide de quoi. Le jeu est piloté par des données : le designer le règle dans `donnees/` et dans Unity ; le programmeur fournit les outils et garantit qu'une donnée invalide est refusée.

## 2. Qui décide de quoi

| Sujet | Décide | Règle |
|---|---|---|
| Prix, dégâts, PV, vitesses, portées, cadences, récompenses | Designer | `nuisibles.csv`, `protections.csv`, puis import. |
| Vagues : composition, effectifs, intervalles | Designer | `vagues.csv`, `vagues.json`. |
| Courbe de difficulté | Designer | Points déplacés à la souris dans Unity, sans toucher au code. |
| Graines et vies de départ, santé du potager | Designer | `configuration.json`. |
| Noms, descriptions, textes affichés | Designer | Fichiers de données. |
| Style graphique et images | Designer | Le programmeur les intègre. |
| Nouveau comportement, type d'attaque ou règle de jeu | Les deux | Discuté et accepté avant d'être codé. |
| Nouveau format de tableau | Programmeur propose, designer valide | Documenté dans `docs/GUIDE_IMPORT.md`. |
| Architecture, outils, validation, performance, build | Programmeur | Il signale ce qui touche le travail du designer. |

## 3. Règles de collaboration
1. Le programmeur ne modifie aucune valeur d'équilibrage sans l'accord écrit du designer.
2. Le designer ne modifie pas le code ; s'il lui manque un outil, il le demande.
3. Les demandes sont écrites ; réponse sous 2 jours ouvrés.
4. Tout est versionné dans Git, avec des messages clairs.
5. Avant de valider un changement, on vérifie avec `git status` qu'aucune donnée n'a changé par accident.
6. En cas de désaccord non résolu, l'enseignant tranche.

## 4. Preuve de bon fonctionnement
Le designer change la courbe ou une valeur ; le programmeur ne touche à aucun fichier de code ; la partie suivante est différente. Ce test est conservé dans les tests automatiques.

## 5. Calendrier
S1 conception · S2 données · S3 outils et validation · S4 courbe de difficulté · S5 configuration externe, télémétrie, simulation · S6 (4 au 10 janvier 2027) : contrat signé, build, rapport, vidéo, version `v1.0`.

## 6. Validations du designer pour la version 1.0
En signant, le designer valide par écrit les points suivants.

| N° | Point validé |
|---|---|
| V1 | **Courbe de difficulté** : la courbe de `difficulte.json` (niveaux 1 ; 1,1 ; 1,3 ; 1,7 ; 2,2 aux vagues 1, 3, 5, 8, 10) est retenue. Elle remplace sa courbe du 26/12/2026, écrasée le 30/12 et non restaurée. |
| V2 | **Graines de départ** : 500 (au lieu de 200). |
| V3 | **Dégâts** : épouvantail 10 ; arroseur 2 ; pulvérisateur 12 ; granulés 18 ; tracteur 6 ; filet 28 ; catapulte 32 ; désherbant 90. |
| V4 | **Santé du potager** inchangée : 20 vies au départ, 30 au maximum, +0,1 vie par seconde, +4 par vague. |
| V5 | **Les autres valeurs** de `donnees/` sont acceptées telles quelles. |
| V6 | **Intégration** : le programmeur est autorisé à écrire V2 et V3 dans `donnees/`. |
| V7 | **Difficulté connue** : avec V1 à V4, le joueur automatique gagne 20 parties sur 20 et garde 29,95 vies en moyenne. Le designer accepte ce niveau pour la version 1.0. |

Réserves éventuelles (à écrire à la main) : ______________________________________________

_______________________________________________________________________________________

## 7. Signatures
Le programmeur imprime cette version ; chacun la signe à la main ; une photo des pages signées est ajoutée au dépôt à côté de ce fichier (`CONTRAT_signe.jpg`) au plus tard le 10 janvier 2027.

| | Programmeur (22P007) | Designer |
|---|---|---|
| Nom | PONE KAMGA D. Stanislas | EKANGA MAMA M. François |
| Date | | |
| Signature | | |
