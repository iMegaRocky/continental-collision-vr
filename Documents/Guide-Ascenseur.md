# Collision des plaques continentales · Guide de l’ascenseur

La scène à ouvrir est [ExpeditionHimalayaVR.unity](../Assets/Scenes/ExpeditionHimalayaVR.unity). Elle contient déjà les objets et les cartes de lumière. Les scripts complets se trouvent dans le projet. Aucune copie manuelle n’est nécessaire.

[Ancien APK de développement pour Quest 3, sans la mission](../Builds/Android/ExpeditionAscenseur_20261219_120702.apk) · Le casque l’affiche sous le nom **VR_Base_Template**. L’identifiant reste `com.UnityTechnologies.com.unity.template.urpblank`. Les anciens APK du Mac sont conservés. La compilation n’installe rien dans le casque.

## Démonstration en deux minutes

1. Depuis la station, suivre la passerelle jusqu’au belvédère. Passer en **Coupe**. Faire avancer les blocs jusqu’au contact à 30 %. La croûte mesure toujours 35 km.
2. Mémoriser l’instant A à 30 %. Suivre la rampe jusqu’au poste. À gauche de la console de terrain, choisir **Entrer dans la cabine**. L’entrée se fait par téléportation, sans ouverture de la rambarde.
3. Sur le panneau à gauche, toucher **Mode lent** pour afficher **Mode direct**. Sélectionner **Base / racine**. Lire 35,0 km. Avant et au contact, la racine supplémentaire est nulle.
4. Faire passer le curseur à 100 %. Le plancher reste au même endroit. Le trait bleu montre l’ancienne base. La croûte s’épaissit vers le haut et surtout vers le bas. Le compteur indique maintenant 40,8 km car la surface a monté de 5,8 km.
5. Toucher de nouveau **Base / racine**. Le repère de la cabine rejoint la limite croûte–manteau à 70 km. Lever la tête pour revoir l’ancienne limite bleue. Depuis le bas, l’ensemble de la coupe dépasse le champ de vision.
6. Revenir à **Entre couches**, puis **Surface**. Pour essayer le mouvement continu, passer en **Mode lent** puis choisir la destination. **ARRÊT** immobilise la cabine. Pour repartir, choisir un arrêt. **Sortir au poste** ramène directement sur le plateau depuis n’importe quelle position.
7. Refaire la comparaison depuis la maquette ou essayer la mission à droite de la console de terrain. **Recommencer** remet la collision à zéro et efface A.

## Les cinq montagnes invisibles

Depuis le poste de terrain, utiliser le panneau de droite. La mission remplace les trois questions de l’ancien parcours. Les commandes de l’ascenseur restent accessibles à gauche.

1. Démarrer au contact. La ligne bleue de l’instant A indique la base initiale de la croûte à 35 km sous la surface de départ.
2. Placer sa prévision en kilomètres **sous cette ligne**. Valider pour observer la coupe finale. Le repère de prévision reste sur la grande coupe.
3. Entrer dans la cabine et suivre les consignes du panneau de mission. Le mode direct permet de faire les relevés sans trajet continu. Utiliser les commandes de mission pour rejoindre la base initiale, puis la nouvelle base.
4. Comparer les deux profondeurs depuis la surface finale. L’ancienne base se trouve à 40,83 km car la surface est montée de 5,83 km. La nouvelle base se trouve à 70 km. Leur différence donne une racine supplémentaire de 29,17 km.
5. Observer les cinq segments de la règle et comparer avec sa prévision. Un segment représente le relief gagné, pas l’altitude de l’Everest. Avec les densités choisies dans le modèle d’Airy, la racine mesure cinq fois le relief. Ce rapport dépend des densités.

Le raccourcissement de 29,3 % concerne l’ensemble de la zone déformée. L’épaisseur de 70 km est mesurée au centre. La coupe est un modèle simplifié qui conserve son aire. L’animation du relief GMRT actuel illustre la progression géologique et ne reconstitue pas le paysage passé.

## Lire les mesures

Le compteur indique la profondeur du repère à 1,25 m du plancher par rapport à la surface actuelle, sur l’axe de convergence. Il est indépendant de la taille du visiteur. Si la cabine dépasse la surface après un retour en arrière, l’écran l’indique. La lecture automatique et le curseur interrompent un trajet. Choisir une destination interrompt la lecture de la collision. Le bouton de mode affiche le mode en cours.

| Progression | Surface | Entre couches | Base de la croûte | Racine sous la base initiale |
|---|---:|---:|---:|---:|
| 0 % à 30 % | 0 km | 11,7 km | 35,0 km | 0 km |
| 65 % | 0 km | 17,5 km | 52,5 km | 14,6 km |
| 100 % | 0 km | 23,3 km | 70,0 km | 29,2 km |

La coupe utilise 5,25 m dans la scène pour 35 km, soit 15 cm par kilomètre. À 100 %, la descente complète couvre 10,50 m. À 0,45 m/s, elle dure environ 23 secondes. Le modèle qualitatif partage les 35 km supplémentaires entre 5,8 km de relief et 29,2 km de racine, pour 29 % de raccourcissement. L’altimètre du paysage GMRT a un autre repère.

## Vérifications sur le Mac

1. Dans Unity Hub, ouvrir le projet avec **6000.6.12f1**. Dans **Project**, ouvrir **Assets → Scenes → ExpeditionHimalayaVR** par double clic.
2. Pour régénérer si nécessaire, sauvegarder les modifications en cours, quitter Play, puis choisir **Outils → Expédition Himalaya → Construire la scène**. Cette commande reconstruit la racine Expedition et recalcule les lumières. Pour la lumière seule, ouvrir uniquement cette scène et choisir **Calculer l’éclairage** dans le même menu.
3. Dans **Window → General → Test Runner**, choisir **EditMode**. Sélectionner **CollisionPlaques.Tests.EditMode** puis **Run Selected**. Le [rapport XML historique](Tests-Ascenseur.xml) couvre les 51 premiers cas uniquement. Inclure les tests du corps et de la mission dans la nouvelle exécution.
4. Appuyer sur **Play**. Avec le simulateur XR du projet, utiliser W/A/S/D et les flèches pour orienter la vue. Maj + I/J/K/L simule la marche avec collisions. Tab change de périphérique. Suivre la démonstration ci-dessus.
5. Vérifier à 0, 30, 45 et 100 % que les deux consoles et la cabine partagent la même progression. Mémoriser sans avancer pour vérifier la superposition des lignes. Vérifier aussi le cas d’une diminution de la progression depuis le fond et deux cycles entrée/sortie.
6. Dans **Window → General → Console**, contrôler les erreurs et les références manquantes. Les performances de l’éditeur sur Mac ne permettent pas de prédire celles du casque.

## Vérifications dans le Quest 3

1. Pour recompiler, sélectionner **File → Build Profiles → Android → Switch Platform** si nécessaire. Vérifier ARM64, IL2CPP et Vulkan dans **Player Settings**, puis **XR Plug-in Management → OpenXR → Android → Render Mode → Single Pass Instanced**. Le menu **Outils → Expédition Himalaya → Compiler l’APK Quest de développement** écrit un fichier daté dans **Builds/Android** avec la seule scène Expédition.
2. Brancher le Quest en USB, accepter le débogage dans le casque et installer l’APK via Meta Quest Developer Hub. Le même identifiant Android est conservé. L’installation peut remplacer une ancienne application de ce projet. Ouvrir l’application depuis les sources inconnues.
3. D’abord en mode direct, essayer les trois arrêts avec les manettes puis avec les mains, par pointage et pincement. Tester un passage mains/manettes dans la cabine. Vérifier les deux yeux, le confort assis et debout, la netteté du texte et l’accès à **ARRÊT**. En mode lent, vérifier la vignette avec l’option de la station active, puis coupée.
4. Essayer la marche et la téléportation après la sortie. Vérifier qu’aucun déplacement ne se déclenche seul. Repasser par la rampe, les outils, la comparaison, le son et la mission.
5. Dans **Window → Analysis → Profiler**, choisir le lecteur Android connecté. Désactiver **Deep Profile**. Après échauffement, enregistrer séparément un trajet, la lecture de la collision et un déplacement continu du curseur, avec A visible. Examiner **CPU Usage → Hierarchy → GC Alloc** sur les méthodes Update, LateUpdate et FixedUpdate. Viser 0 octet par image dans les scripts. Contrôler aussi les reconstructions des textes et des interfaces.
6. Sur le casque réglé à 72 Hz, relever les temps CPU et GPU ainsi que les images perdues pendant plusieurs minutes, avec les outils de performance Quest. À 72 images/s, le budget est de 13,89 ms par image. Refaire les mesures sans compilation de développement pour la validation finale.

## Fichiers complets et effet attendu par étape

Tous les chemins ci-dessous partent de [Assets/_Project](../Assets/_Project/). Les contrôles et effets sont des points à vérifier dans le casque.

| Étape | Sources principales | Vérification et coût attendu |
|---|---|---|
| 1. Échelle | Scripts/Simulation/ProfilAscenseur.cs, Scripts/Simulation/PaysageCrete.cs, Tests/EditMode/ProfilAscenseurTests.cs | Vérifier les valeurs du tableau et le contour aux deux bords. Calculs scalaires, sans objet à créer par image. |
| 2. Cabine | Editor/ConstructeurExpedition.Ascenseur.cs, Scripts/Interaction/AscenseurGeologique.cs | Contrôler entrée et sortie. Quelques vitres transparentes ajoutent du travail au GPU. |
| 3. Confort | Scripts/Interaction/LocomotionCabine.cs, Scripts/Interaction/AscenseurGeologique.cs | Contrôler vitesse, arrêt et vignette. Déplacement vertical sans reconstruction du décor. |
| 4. Mesures | Scripts/View/TableauAscenseur.cs, Scripts/View/PanneauProgression.cs, Scripts/View/ComparaisonInstants.cs | Vérifier A, le curseur et la lecture. Les textes numériques utilisent des tampons réutilisables. |
| 5. Maquette | Editor/ConstructeurExpedition.Lisibilite.cs, Materials/CouchesMaquette.shader | Vérifier le contraste en Surface et Coupe. Éclairage léger calculé par sommet. |
| 6. Coupe | Scripts/View/CretePaysage.cs, Editor/ConstructeurExpedition.Lisibilite.cs | Contrôler les strates et le filet doré. Coordonnées de texture fixes, 64 segments par bloc et mise à jour seulement lors des changements. |
| 7. Montagnes | Materials/ReliefAltitude.shader, Scripts/View/ReliefVivant.cs, Editor/ConstructeurExpedition.cs | Vérifier la neige sur les pentes et la brume. Deux lectures de texture par pixel pour mélanger roche et neige. Compression Android ASTC 6×6. |
| 8. Décor et Quest | Editor/ConstructeurExpedition.Decor.cs, Editor/ConstructeurExpedition.cs, Scripts/View/RenduQuest.cs | Vérifier la lumière, les détails à distance et la fréquence. Cartes précalculées, détails masqués au loin par LOD, matériaux compatibles avec l’instanciation, regroupement statique Android. MSAA 4× conservé, résolution de rendu ramenée de 1,2 à 1,0. |

Le constructeur met la scène Expédition en tête de la liste de compilation, en conservant les autres scènes. Le regroupement statique et l’instanciation ne s’appliquent pas nécessairement aux mêmes objets. La cabine mobile et la coupe déformée restent hors du regroupement statique.

## Provenance

Les deux shaders, les motifs de roche, les éléments de cabine et les détails architecturaux ont été créés pour le projet. Les textures et les cartes de lumière sont produites localement. Aucun paquet ni contenu tiers supplémentaire. Le relief réutilise les données GMRT du projet sous CC BY 4.0. Les composants de locomotion et la vignette utilisent les paquets et exemples XRI déjà installés.

## Aperçus et repères de contrôle

Les vues de la [station](Apercus-Ascenseur/station-exp.png), du [poste](Apercus-Ascenseur/terrain-exp.png), de [l’accès](Apercus-Ascenseur/acces-exp.png), du [belvédère](Apercus-Ascenseur/maquette-exp.png), de la [cabine](Apercus-Ascenseur/cabine-exp.png) et de [l’Everest](Apercus-Ascenseur/everest-exp.png) proviennent du mode Play sur Mac avec une caméra de contrôle temporaire. Les icônes du simulateur ne font pas partie du tableau de bord. Seul un essai en casque permet de valider l’échelle perçue, la stéréoscopie et le confort.

Pour le trajet aux mains seules, viser la passerelle, le belvédère et la rampe, puis suivre les six petits disques ocre jusqu’au point d’accès du poste. Laisser le curseur à 30 % pour comparer l’ancienne base à celle de 100 %. La rampe de la tranchée reste accessible à pied.

Le rapport [Tests-Ascenseur.xml](Tests-Ascenseur.xml) est une sortie automatique de Unity. Le fichier [Sources-Ascenseur.zip](Sources-Ascenseur.zip) rassemble les sources complètes créées ou modifiées, avec leurs chemins relatifs. La scène et les ressources produites sont déjà enregistrées dans le projet. La sauvegarde avant travaux est dans [Sauvegardes](Sauvegardes/). Elle couvre la scène Expédition, le dossier _Project, les paramètres de rendu et XR, les paquets et les réglages du projet.

## Références techniques

- Les guides XRI 3.7 installés dans le projet couvrent la coordination des déplacements et la vignette dans `locomotion.md`, `locomotion-providers.md`, `gravity-provider.md` et `tunneling-vignette-controller.md`.
- Les réglages Android utilisent [SetStaticBatchingForPlatform](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerSettings.SetStaticBatchingForPlatform.html). Le calcul de l’éclairage utilise [LightingSettings](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/LightingSettings.html). La compilation locale a été faite dans la version du projet.
- Pour les contrôles sur Mac, les références de la CLI et de Unity Pipeline consultées comprennent `build-run-test.md`, `playmode-verification-loop.md`, `projects-templates.md`, `connectivity.md`, `commands/scripts.md`, `commands/build-and-compilation.md`, `commands/editor-lifecycle-and-observability.md`, `commands/scenes.md`, `commands/runtime.md`, `commands/wait.md` et `commands/capture.md`.
