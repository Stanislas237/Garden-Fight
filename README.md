# Garden Fight

Jeu de stratégie 2D (Unity **6000.3.25f1**, C#) : des nuisibles traversent un potager par un chemin ; le joueur dépense des **graines** pour placer des protections (épouvantail, arroseur, tracteur…) et les arrêter. Tout l'équilibrage vient de tableurs (CSV/JSON) importés dans des ScriptableObjects.

Dépôt : https://github.com/Stanislas237/Garden-Fight — statut : **jalons S1 à S5 réalisés ; S6 en cours** (liste de contrôle dans `docs/RELEASE_v1.0.md`). Rapport : `RAPPORT.md`.

## Démarrage rapide
1. Ouvrir le dossier avec Unity Hub, version 6000.3.25f1 (la première ouverture importe les paquets et **importe automatiquement `donnees/`**).
2. Si Unity le propose : *Window > TextMeshPro > Import TMP Essential Resources*.
3. Ouvrir `Assets/Scenes/MainMenu.unity` et appuyer sur Play.
4. Pendant une partie : toucher/cliquer une protection en bas, puis une case libre ; **F5** recharge les données.

## Échéances
Contrat signé (photo à côté de `CONTRAT.md`) : **au plus tard le 10 janvier 2027** (semaine 6).

## Outils (menu Tools > Potager Defense)
Import Designer Data · Balance Inspector · Build Windows (validated).

## Documentation
`docs/FICHE.md` (concept) · `docs/ARCHITECTURE.md` · `docs/GUIDE_DESIGNER.md` · `docs/GUIDE_IMPORT.md` (colonnes des CSV) · `docs/GUIDE_BUILD.md` · `docs/EQUILIBRAGE.md` · `docs/QUESTIONS.md` · `docs/TELEMETRIE.md` · `docs/ART_DIRECTION.md` · `DECISIONS.md`.
