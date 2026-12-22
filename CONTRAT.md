# Contrat designer ↔ programmeur — Garden Fight

**Statut : BROUILLON v0.1** (prévu en semaine 1, à discuter avec le designer). La **version finale signée** est attendue en semaine 6, **au plus tard le 10 janvier 2027** (voir « Signature » en bas).

**Programmeur** : KAMGA Stanislas, matricule 22P007. **Designer** : EKANGA Maxime.

## 1. Objet
Ce document dit **qui décide de quoi** dans le projet, pour que chacun avance sans bloquer l'autre. Le jeu est piloté par des données : le designer règle le jeu dans `donnees/` et dans Unity ; le programmeur fournit les outils et garantit qu'une donnée invalide est refusée.

## 2. Qui décide de quoi
| Sujet | Décide | Règle |
|---|---|---|
| Prix, dégâts, points de vie, vitesses, portées, cadences, récompenses | **Le designer, seul** | Il modifie `nuisibles.csv`, `protections.csv`, puis importe. Pas besoin de demander. |
| Composition et nombre des vagues, intervalles d'apparition | **Le designer, seul** | `vagues.csv` et `vagues.json`. |
| Courbe de difficulté | **Le designer, seul** | Il déplace les points à la souris dans Unity (Assets/Data/GameDataSet). Le code n'est pas touché. |
| Graines et vies de départ, régénération du potager, max de vies | **Le designer, seul** | `configuration.json`. |
| Noms, descriptions, textes affichés | **Le designer, seul** | Fichiers de données. |
| Nouveau type de nuisible (nouveau comportement) ou nouveau type d'attaque | **Ensemble, d'abord discuté** | Le designer décrit ce qu'il veut, le programmeur dit ce que c'est faisable et le délai. Rien n'est codé avant l'accord. |
| Nouvelle règle de jeu (revente, nouvelle ressource, nouveau terrain…) | **Ensemble, d'abord discuté** | Même procédure. |
| Nouvelle colonne ou nouveau format dans les tableaux | **Le programmeur propose, le designer valide** | Le programmeur documente dans `docs/GUIDE_IMPORT.md`. |
| Architecture, outils, validation, format des fichiers, performance, build | **Le programmeur, seul** | Il informe le designer de tout changement qui touche son travail. |
| Style graphique et images | **[À DISCUTER]** | Proposition : le designer décide du style, le programmeur intègre. |

## 3. Règles de collaboration
1. **Le programmeur ne modifie jamais une valeur d'équilibrage** sans l'accord écrit du designer. Les valeurs livrées sont provisoires tant que le designer ne les a pas validées.
2. **Le designer ne modifie pas le code.** S'il lui manque un outil, il le demande.
3. Une donnée invalide est refusée à l'import et au build avec un message compréhensible ; le programmeur aide à corriger si le message n'est pas clair.
4. Les demandes se font **par écrit** (message ou ticket) ; réponse sous [2 jours ouvrés — À DISCUTER].
5. Tout est versionné dans Git. Le designer fait ses commits de données (messages clairs) ; le programmeur les relit s'ils touchent aux règles.
6. Désaccord : on cherche un compromis ; à défaut, l'enseignant [À CONFIRMER] tranche.

## 4. Preuve de bon fonctionnement
Le designer change la courbe de difficulté (ou une valeur d'un tableau) ; le programmeur ne touche à aucun fichier de code ; la partie suivante est différente. Ce test est conservé dans les tests automatiques du projet.

## 5. Calendrier
S1 conception · S2 données · S3 outils et validation · S4 courbe de difficulté · S5 configuration externe, télémétrie, simulation · **S6 contrat signé, rapport, build, release v1.0**. [Dates exactes — À COMPLÉTER]

## 6. Signature (version finale, semaine 6)
Le programmeur **imprime la version finale** de ce contrat ; chacun la **signe à la main** ; une **photo de la page signée** est ajoutée au dépôt, **à côté de `CONTRAT.md`** (par exemple `CONTRAT_signe.jpg`), **au plus tard le 10 janvier 2027**. Tant que cette photo n'existe pas, ce document reste un brouillon qui n'engage personne.

| Programmeur — [NOM] (22P007) | Designer — [NOM] |
|---|---|
| Date : ____ / ____ / ________ | Date : ____ / ____ / ________ |
| Signature : | Signature : |
