# Décisions techniques

| # | Décision | Raison | Conséquence |
|---|---|---|---|
| D1 | Logique de jeu en C# pur (assemblies `noEngineReferences` : Core, Data, Gameplay, Telemetry, Simulation, Validation) | Une seule implémentation des règles pour le jeu, la simulation et les tests | Vue/UI séparées (Presentation, UI) ; `Vec2`/`Cell` maison |
| D2 | Simulation = même `BattleWorld` piloté sans rendu | Exigence : pas de second moteur | L'accélération ne change que le nombre de pas par image |
| D3 | Pas fixe (`fixed_step_seconds`) et `SimulationClock` | Déterminisme, indépendance du temps réel | Tirs instantanés (hitscan), pas de projectiles physiques |
| D4 | CSV `;` + virgule décimale (Excel FR), parseur tolérant (`;` `,` tab, `.` ou `,`) | Public francophone | Documenté dans `docs/GUIDE_IMPORT.md` |
| D5 | `vagues.csv` (groupes) + `vagues.json` (métadonnées : libellé, délai, bonus) | Le tableur reste plat, le JSON porte les attributs de vague ; croisement validé | Deux fichiers à garder cohérents (validé par `WAVE_META_MISSING`, `WAVE_EMPTY`) |
| D6 | Pas de `configuration.csv` : `configuration.json` (réglages, terrain, scénarios, liste blanche) | Données structurées (chemin, listes) sous forme d'arbre qui sont mieux exploitables | Écart avec la demande « config en CSV » |
| D7 | Les ScriptableObjects enveloppent des classes de données `[Serializable]` | Pas de duplication de champs ; mapping trivial | Les SO sont régénérés à l'import : changement durable = modifier le CSV |
| D8 | Scènes minimales (un GameObject + bootstrap) ; caméra, monde et UI construits par code | Scènes éditées à la main fiables ; pas de prefab à maintenir | **Aucun prefab livré** ; remplaçable plus tard |
| D9 | Rendu 2D intégré (SpriteRenderer), sans URP | Moins de dépendances | Migration URP possible |
| D10 | Entrée via `#if ENABLE_INPUT_SYSTEM` / ancien Input Manager | Ne dépend pas d'un réglage de projet non versionné | — |
| D11 | Blocs d'interface bloquants gérés par rectangles (pas d'`IsPointerOverGameObject`) | Comportement identique souris/tactile | Chaque panneau doit s'enregistrer |
| D12 | Balance Inspector : protections testées une par une, même budget, vies infinies | Isole le rapport dégâts/graine | Ne mesure pas les synergies ; sature sur vagues faciles (colonne % PV) |
| D13 | Contrôle (type Slow) non jugé sur les dégâts ; métrique « secondes de ralentissement/graine » | Demande explicite (limite d'interprétation) | La valeur réelle du contrôle dans un mix reste à étudier |
| D14 | Liste blanche du fichier externe lue depuis les données figées du build ; `fixed_step_seconds`, `max_steps_per_frame`, séparateur décimal jamais modifiables ; revalidation complète | Le fichier externe ne peut pas se donner des droits ni contourner les contrôles | Un champ interdit = rechargement refusé |
| D15 | Build refusé si CSV invalides OU si les SO ne correspondent plus aux CSV (hachage SHA-256) | Empêche de livrer des données périmées | Import obligatoire avant build |
| D16 | Paysage 12×7 cases, 1 case = 1 unité | Simplicité du prototype | Version portrait à étudier |
| D17 | Placement en un seul toucher (pas de confirmation) | Prototype | Risque d'erreur au doigt : à améliorer (S6) |
