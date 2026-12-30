# CLAUDE.md — Projet 01 : Collision des plaques continentales (AR / Meta Quest 3)

## Contexte & Objectif
Application pédagogique en Réalité Augmentée (Master SDIA-S9) permettant d'observer la surface et la coupe verticale de deux plaques continentales en collision, reliées à un modèle qualitatif de raccourcissement, d'épaississement de la croûte et de formation du relief.

## Stack Technique (Strict)
- **OS de développement :** macOS (Apple Silicon)
- **Moteur :** Unity 6 (`6000.6.12f1`), Universal Render Pipeline (URP)
- **Cible :** Meta Quest 3 — Build autonome Android (ARM64, IL2CPP, Vulkan ou OpenGLES3)
- **XR :** OpenXR + Meta Quest Support + AR Foundation (Passthrough activé)
- **Interactions :** XR Interaction Toolkit (XR Origin, contrôleurs Quest 3)

## Architecture & Conventions C#
- Séparer la logique de simulation pure (`Assets/_Project/Scripts/Simulation/`) des composants Unity (`Assets/_Project/Scripts/View/` et `Interaction/`).
- La logique d'interpolation des 3 états de la coupe et du modèle qualitatif doit être testable sans `MonoBehaviour` (EditMode Tests).
- **Performance Meta Quest 3 (72-90 FPS) :**
  - Zéro allocation mémoire (`new`, LINQ, concaténation de strings) dans `Update()` ou `FixedUpdate()`.
  - Utiliser `Single Pass Instanced` pour le rendu stéréo.
  - Privilégier la déformation de mesh pré-allouée ou les blendshapes/shaders simples plutôt que de recréer des meshes à chaque frame.
  - Caméra URP configurée pour le Passthrough (Clear Flags: Solid Color, Alpha = 0, Post-Processing désactivé ou minimal).

## Fonctionnalités Clés (Périmètre)
1. Deux blocs continentaux bicolores avec vue de surface et coupe verticale lisible.
2. Curseur temporel manipulable en XR (interpolation fluide sur 3 états clés).
3. Boutons XR : Pause (pour comparer 2 instants), bascule vue Surface / Profondeur, Reset à l'état initial.
4. Repères visuels clairs (épaisseur de la croûte, altitude du relief).

## Règles de travail pour Claude Code
- Toujours vérifier les erreurs de compilation Unity après modification de script.
- Ne jamais modifier les fichiers `.meta` manuellement.
- Proposer des scripts courts, commentés en français et conformes aux API Unity 6 / XRIT récentes.
