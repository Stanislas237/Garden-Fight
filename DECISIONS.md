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
| D23 | Les chemins `Resources` respectent exactement la casse des dossiers du dépôt (`Terrain`, `Enemies`, `Defenses`, `Icons`, `UI`, `Anim/...`) | Android est sensible à la casse | Renommer un dossier impose de mettre le code à jour |
| D24 | Orientation des nuisibles pilotée par les données (`sprite_orient`, `sprite_facing_deg`), animation de marche à 8 images/s au rythme de la vitesse réelle, mort = chute + rétrécissement + fondu (0,6 s) | Les planches regardent dans des directions différentes ; choix du designer | Valeurs d'orientation estimées à l'œil : à ajuster |
| D25 | `planches.json` + `decouper_planches.ps1` (du designer) remplacent mes JSON et mon script Python ; propriété `clip` ajoutée (recadrage commun aux cadres d'une animation) | Plus court, outil déjà adopté par l'équipe | Modification du script PowerShell **non exécutée ici** (pas de PowerShell) ; la logique a été vérifiée en Python sur les vraies planches |
| D26 | UI : boîtes CSS de la maquette rendues par code (dégradés, bordures, ombres dures et floues, reflets) dans `UiStyle`, police Fredoka (OFL) en TextMeshPro dynamique, Canvas de référence 1560 × 720 | Reproduction fidèle de la maquette sans images | Textures générées au démarrage (coût CPU à mesurer sur mobile) |
| D27 | Pose des protections en deux touches (fantôme puis confirmation) | Évite les erreurs au doigt sur mobile | Plus lent à la souris |
| D28 | Les protections s'orientent vers `PrimaryTarget` (lecture seule, même choix que le tir) selon `sprite_orient` / `sprite_facing_deg` ; l'orientation est purement visuelle | Demande du designer ; ne change ni règles ni déterminisme (test : empreinte d'état inchangée) | Une protection garde sa dernière direction sans cible |
| D29 | Le repos d'une protection = cadre 1 de son animation de tir (constante `IdleIsFirstFrame`) | Les dessins du sprite fixe et des cadres diffèrent pour 3 protections | Icône des cartes (sprite fixe) ≠ dessin sur le plateau tant que les planches ne sont pas harmonisées |
