# Garden Fight : rapport final

Programmeur : PONE KAMGA DIEUDONNE STANISLAS (22P007). Designer : EKANGA MAMA MAXIME FRANÇOIS.
Moteur : Unity 6000.3.25f1, C#. Dépôt : https://github.com/Stanislas237/Garden-Fight

## 1. Introduction et objectifs

Garden Fight est un tower defense 2D. Des nuisibles suivent un chemin vers un panier de légumes ; le joueur dépense des graines pour poser des protections inspirées d'objets de jardinage, et doit survivre à dix vagues.

L'objectif du projet dépasse le jeu lui-même : un designer doit pouvoir l'équilibrer sans toucher au code. Cela impose quatre exigences :
- toutes les valeurs de réglage vivent dans des fichiers de données ;
- une donnée fautive est refusée avec un message compréhensible, avant de casser une partie ;
- des outils répondent à des questions d'équilibrage avec des chiffres ;
- le jeu construit peut être réglé et observé sans être reconstruit.

Le travail a suivi six jalons : conception (S1), données (S2), outils et validation (S3), courbe de difficulté (S4), configuration externe, télémétrie et simulation (S5), livraison (S6).

## 2. Conception

La boucle de jeu est la suivante : observer la vague annoncée, acheter et placer des protections, lancer la vague, récolter les graines des nuisibles éliminés et le bonus de vague, puis réinvestir. La victoire demande d'éliminer tous les nuisibles avec au moins une vie ; la défaite survient à zéro vie.

Le contenu comprend douze nuisibles, huit protections et dix vagues. Les nuisibles se distinguent par leurs points de vie, leur vitesse, leur armure, leur déplacement (au sol ou en vol) et, pour certains, les nuisibles qu'ils libèrent en mourant. Les protections se distinguent par leur coût et leur type d'attaque : cible unique, zone, aura ou ralentissement. Certaines ne touchent que le sol ou que l'air, ce qui oblige à composer.

La santé du potager remonte lentement pendant les vagues et reçoit un bonus à chaque vague vaincue. Cette règle, demandée par le designer, laisse une chance de rattraper une erreur de placement.

## 3. Architecture

Le code est séparé en deux familles d'assemblies.

| Famille | Modules | Rôle |
|---|---|---|
| C# pur, sans Unity | Core, Data, Gameplay, Telemetry, Simulation, Validation | Règles, données, calculs |
| Unity | Configuration, Utilities, UI, Presentation, outils d'éditeur, Build | Affichage, entrées, éditeur |

L'interdiction de référencer Unity dans les modules de règles est imposée par la compilation. Elle apporte trois avantages. Le jeu, la simulation et les tests utilisent la même classe `BattleWorld` : il n'existe pas de second moteur qui pourrait diverger. Les règles sont testables sans ouvrir Unity. Enfin, l'affichage peut changer sans modifier les règles.

La simulation avance par pas de temps fixes avec un générateur aléatoire à graine. Les mêmes données et la même graine donnent la même empreinte d'état, que le temps soit accéléré ou non. Les vues lisent l'état du monde et réagissent à des événements typés, sans singleton.

Les principaux compromis sont notés dans `DECISIONS.md` : scènes minimales et interface construite par code, sans prefab à maintenir ; rendu 2D intégré sans URP ; logique écrite en `float`, donc un déterminisme garanti sur une plateforme mais pas entre plateformes.

## 4. Pipeline de données et outils

### 4.1 Des tableurs au jeu
Le designer modifie des fichiers CSV et JSON. L'importateur les prévalide puis génère des ScriptableObjects ; en cas d'erreur, rien n'est écrit. Les ScriptableObjects ne sont jamais recopiés à la main. Une empreinte des fichiers sources est conservée avec les assets.

### 4.2 Validation et refus de build
Un validateur unique sert à l'import, au jeu, au build, aux tests et à la simulation. Le build est refusé si les données sont invalides ou si les assets ne correspondent plus aux fichiers. Dix-sept jeux de données fautifs vérifient que chaque erreur est détectée.

### 4.3 Courbe de difficulté
La courbe est une `AnimationCurve` : la vague en abscisse, le niveau en ordonnée. Le jeu lit sa hauteur au début de chaque vague et ajuste les points de vie, la vitesse, les effectifs et les graines selon un poids par caractéristique. L'import conserve la courbe dessinée, sauf demande explicite. Le 26/12/2026, le designer a modifié la courbe, et une observation datée a montré que les vagues 4 à 10 changeaient sans aucune modification de code.

### 4.4 Réglage dans le jeu construit
Un fichier `configuration.json` placé à côté de l'exécutable est lu au démarrage et à chaque appui sur F5. Seuls les champs d'une liste blanche, figée dans le build, sont modifiables. Un fichier absent, illisible ou incohérent n'empêche jamais de jouer. Chaque chargement est journalisé avec les valeurs changées.

### 4.5 Mesurer
Le **Balance Inspector** teste chaque protection seule avec le même budget et calcule les dégâts par graine. La **télémétrie** écrit une ligne par vague et une ligne de total dans un CSV lisible par Excel. La **simulation** fait jouer vingt parties à un joueur automatique qui achète les protections à tour de rôle. Ce joueur est un repère de comparaison, pas un substitut à un joueur humain.

## 5. Équilibrage et résultats

### 5.1 La séance du 30/12/2026
La séance a eu lieu sur l'ordinateur du programmeur. Avant elle, celui-ci avait porté les graines de départ à 500. Le designer a gardé cette valeur et a suivi la boucle jouer, lire, régler, rejouer.

| Partie | Dégâts | Nuisibles arrivés | Résultat |
|---|---|---|---|
| 15:58 | d'origine | 28 | Défaite en vague 10 |
| 16:06 | d'origine | 36 | Défaite en vague 10 |
| 17:21 | relevés | 0 | Victoire |

Entre la deuxième et la troisième partie, le designer a essayé d'autres graines de départ et d'autres vies maximales, lancé la simulation, lu seul le CSV, puis saisi de nouveaux dégâts (doublés pour sept protections, de 2,8 à 6 pour le tracteur). La partie de 17:21 a été jouée dans le jeu construit, selon le programmeur.

### 5.2 Ce que disent les outils
Avec les valeurs d'origine, le joueur automatique ne gagnait aucune des vingt parties et battait six vagues en moyenne. Avec les nouvelles valeurs, il gagne les vingt, avec 29,95 vies restantes sur 30. Aucune protection n'atteint le seuil de domination de 1,5 : le tracteur est la plus rentable avec 1,30, le filet la plus faible avec 0,52, ce qui s'explique par sa spécialisation contre les volants.

Nous en concluons que la hausse des dégâts a probablement été trop forte. Ces valeurs sont soumises à la validation écrite du designer pour la version 1.0 (contrat, section 6) ; une hausse de moitié serait la première piste à essayer.

### 5.3 L'incident de la courbe
Le 30/12 à 15:34, la courbe dessinée par le designer a été remplacée par la courbe initiale, avant la séance, et le fichier modifié a été enregistré dans Git. Les trois parties ont donc été jouées avec la courbe initiale, comme le montrent les points de vie par vague de la télémétrie.

La cause, établie par la lecture du code et des horodatages, est un défaut des tests d'intégration : ils importaient les vraies données en réinitialisant la courbe. Les tests sauvegardent et restaurent désormais les fichiers. Il a été décidé de ne pas restaurer l'ancienne courbe ; le designer doit valider la courbe initiale par sa signature.

La leçon est double : un test ne doit jamais modifier les données d'un utilisateur, et un fichier de données modifié doit être relu avant d'être enregistré dans Git.

## 6. Tests et qualité

| Vérification | Résultat | Conditions |
|---|---|---|
| Tests C# purs | 46 réussis sur 46 | hors Unity, assertions NUnit remplacées par un substitut minimal |
| Tests d'intégration Unity | 6 réussis sur 6 | Test Runner |
| Jeux de données fautifs | 17 | dossier `donnees_invalides/` |
| Accélération du temps | même empreinte d'état | 1, 8 et 30 pas par image, et découpage de 0,05 s |

Les tests portent sur les données, les règles, la configuration externe, la télémétrie et la simulation. Ils n'évaluent ni l'interface, ni les performances, ni le confort de jeu.

Le défaut décrit en 5.3 montre une limite de notre démarche : les tests vérifiaient le comportement de l'importateur, pas leurs propres effets sur le projet.

## 7. Limites et perspectives

- **Équilibrage** : une seule partie humaine avec les valeurs finales. Il faudrait plusieurs joueurs et un joueur automatique moins naïf.
- **Difficulté** : probablement trop basse.
- **Plateforme** : le public visé est mobile, mais la version livrée est un build Windows. Les commandes tactiles sont prévues, sans test sur téléphone.
- **Traçabilité** : le journal de configuration n'enregistre ni l'auteur d'un changement, ni la version du jeu, ni le chemin du fichier lu. La télémétrie n'enregistre ni le niveau de difficulté, ni les vies. Ces colonnes auraient évité plusieurs reconstitutions.
- **Performances** : non mesurées.
- **Jeu** : pas de revente de protections, un seul terrain.

## 8. Bilan d'équipe

La répartition fixée par le contrat a fonctionné sur les points qui comptaient : le designer a modifié la courbe puis les dégâts sans toucher au code, et le programmeur a fourni les outils.

La principale difficulté a été le temps. Les délais étaient serrés et il était compliqué de trouver des créneaux communs. Une partie du code a été écrite avec l'aide d'un agent IA, y compris l'essentiel du système de courbe, les tests, leur correction, les visuels et interfaces, et le coeur du générateur aléatoire à graines. Les décisions d'équilibrage restent celles du designer.
