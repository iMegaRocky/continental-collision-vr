using System.Collections.Generic;
using System.Globalization;
using CollisionPlaques.Simulation;
using CollisionPlaques.View;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;
using CollisionPlaques.Interaction;

namespace CollisionPlaques.EditorOutils
{
    /// <summary>
    /// Construit la zone « Himalaya — Naissance d'une montagne » dans ExpeditionHimalayaVR.unity,
    /// à partir d'une copie de CollisionPlaquesVR (XR Origin, coupe et console réutilisés).
    /// Relançable : la partie générée (« Expedition ») est reconstruite à chaque appel.
    /// Unités : mètres, relief réel 1:1. z = est (regard vers l'Everest), x = sud, sol de la station en y = 0.
    /// </summary>
    public static partial class ConstructeurExpedition
    {
        const string SceneSource = "Assets/Scenes/CollisionPlaquesVR.unity";
        const string SceneCible = "Assets/Scenes/ExpeditionHimalayaVR.unity";
        const string DossierMat = "Assets/_Project/Materials/Expedition";
        const string DossierMesh = "Assets/_Project/Meshes/Expedition";

        // Repères du parcours
        static readonly Vector3 Depart = new Vector3(0f, 0f, -10f);
        static readonly Vector3 Poste = new Vector3(0f, 0f, 3.6f);
        const float Vallee = -15f;          // niveau de la vallée

        static TMP_FontAsset _police;
        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();

        public static void Construire()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneCible) == null)
                AssetDatabase.CopyAsset(SceneSource, SceneCible);
            var scene = EditorSceneManager.OpenScene(SceneCible, OpenSceneMode.Single);
            Dossier(DossierMat); Dossier(DossierMesh);
            _mats.Clear();

            // Les objets statiques reconstruits auront besoin de nouvelles cartes de lumière.
            if (LightmapSettings.lightmaps.Length > 0) Lightmapping.Clear();
            foreach (var r in scene.GetRootGameObjects())
                if (r.name == "Expedition") Object.DestroyImmediate(r);
            var racine = new GameObject("Expedition").transform;

            _police = GameObject.Find("Musee/Legende").GetComponent<TMP_Text>().font;

            ConfigurerVR();
            ConstruireStation(Enfant(racine, "Station"));
            ConstruirePasserelle(Enfant(racine, "Passerelle"));
            ConstruireBelvedere(Enfant(racine, "Belvedere"));
            ConstruireReliefReel(Enfant(racine, "Paysage"));
            DeplacerConsole();
            RelierConsole();
            LisibiliteMaquette();
            ConstruireBarrieresParcours(Enfant(racine, "Barrieres"));
            ConstruirePosteTerrain(Enfant(racine, "PosteTerrain"));
            ConstruireTeleportation(Enfant(racine, "Teleportation"));
            ConstruireComparaison();
            ConstruireAudio(racine);
            var vignette = ConstruireVignette();
            ConstruireConfort(racine.Find("Station"), vignette);
            ConstruireAscenseur(racine.Find("PosteTerrain"), vignette);
            var poste = racine.Find("PosteTerrain");
            ConstruireMission(poste);
            ConstruireRegle(poste);
            ConstruireCollisionCorps(racine);
            ConstruireOutils(racine);
            ConstruireAtelier(racine);
            ConstruireIsostasie(racine);
            ConstruireScanner(racine);
            ConstruireGestes(racine);
            racine.gameObject.AddComponent<RenduQuest>();
            var securite = racine.gameObject.AddComponent<RetourSecurite>();
            var sos = new SerializedObject(securite);
            sos.FindProperty("origine").objectReferenceValue = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            sos.FindProperty("pointRetour").objectReferenceValue = racine.Find("Teleportation/Point_Depart");
            sos.ApplyModifiedPropertiesWithoutUndo();
            Eclairage();
            Finitions(racine);
            SceneDeDemarrage();
            AssetDatabase.SaveAssets();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Expédition] Scène construite : " + SceneCible + " (relief réel, y = 0 à " + AltitudeY0.ToString("0", CultureInfo.InvariantCulture) + " m)");
        }

        // ---------------------------------------------------------------- VR immersive
        static void ConfigurerVR()
        {
            var ar = GameObject.Find("AR Session");
            if (ar != null) ar.SetActive(false);

            ConfigurerMains();
            ReglerRenduQuest();
            var origine = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            origine.transform.SetPositionAndRotation(Depart, Quaternion.identity);

            var cam = origine.Camera;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.55f, 0.62f, 0.72f, 1f);
            cam.farClipPlane = 45000f; // relief réel jusqu'à ~30 km (Makalu)
            var arCam = cam.GetComponent<UnityEngine.XR.ARFoundation.ARCameraManager>();
            if (arCam != null) arCam.enabled = false;

            // Marche libre : stick gauche = marcher (avant, arrière, côté), stick droit = tourner
            // (doux par défaut, par crans en option) ou téléporter (stick vers l'avant).
            // La gravité garde les pieds au sol ; saut, escalade et déplacement par saisie restent coupés.
            var loco = origine.transform.Find("Locomotion");
            foreach (var nom in new[] { "Jump", "Climb", "Grab Move" })
            {
                var t = loco.Find(nom);
                if (t != null) t.gameObject.SetActive(false);
            }
            foreach (var nom in new[] { "Move", "Gravity", "Teleportation", "Turn" })
            {
                var t = loco.Find(nom);
                t.gameObject.SetActive(true);
                foreach (var c in t.GetComponents<Behaviour>()) c.enabled = true;
            }
            // Le prefab « Hands » désactive la gravité par défaut : on la réactive via SerializedObject pour enregistrer le override prefab.
            var gravite = loco.Find("Gravity").GetComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity.GravityProvider>();
            if (gravite != null)
            {
                var sg = new SerializedObject(gravite);
                sg.FindProperty("m_UseGravity").boolValue = true;
                sg.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(gravite);
            }

            var marche = loco.Find("Move").GetComponent<DynamicMoveProvider>();
            marche.moveSpeed = 1.6f;
            marche.enableStrafe = true;
            marche.enableFly = false;
            // Direction donnée par la manette gauche : la tête reste libre de regarder ailleurs.
            marche.leftHandMovementDirection = DynamicMoveProvider.MovementDirection.HandRelative;
            marche.rightHandMovementDirection = DynamicMoveProvider.MovementDirection.HandRelative;
            loco.Find("Turn").GetComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.ContinuousTurnProvider>().turnSpeed = 70f;

            foreach (var c in origine.GetComponentsInChildren<ControllerInputActionManager>(true))
            {
                bool gauche = c.name.StartsWith("Left");
                var so = new SerializedObject(c);
                so.FindProperty("m_SmoothMotionEnabled").boolValue = gauche; // gauche : marche
                so.FindProperty("m_SmoothTurnEnabled").boolValue = true;     // droite : rotation douce + téléportation
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // Corps du joueur : gabarit réaliste (empêche les yeux de traverser les murs), marches et pentes franchissables.
            var corps = origine.GetComponent<CharacterController>();
            corps.radius = 0.24f;
            corps.skinWidth = 0.04f;
            corps.stepOffset = 0.3f;
            corps.slopeLimit = 40f;
            corps.minMoveDistance = 0f;
        }

        // ---------------------------------------------------------------- Netteté (Quest)
        /// <summary>
        /// Texte et arêtes plus nets dans le casque : MSAA 4x à la définition native.
        /// (Les calques de composition masqueraient les mains devant les panneaux tactiles : non retenus.)
        /// </summary>
        static void ReglerRenduQuest()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/Settings/Quest_RPAsset.asset");
            if (urp == null) return;
            urp.msaaSampleCount = 4;
            urp.renderScale = 1f;
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.Android, true);
            EditorUtility.SetDirty(urp);
        }

        // ---------------------------------------------------------------- Mains nues
        const string RigMains = "Assets/Samples/XR Interaction Toolkit/3.7.0/Hands Interaction Demo/Prefabs/XR Origin Hands (XR Rig).prefab";

        /// <summary>
        /// Active le suivi des mains (OpenXR Android) et remplace le rig manettes par la variante
        /// « mains » de XRI : poke des boutons du bout du doigt, pointage et téléportation par pincement.
        /// Le passage manettes ↔ mains est automatique (XRInputModalityManager).
        /// </summary>
        static void ConfigurerMains()
        {
            var reglages = UnityEngine.XR.OpenXR.OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            foreach (var f in reglages.GetFeatures())
            {
                var n = f.GetType().Name;
                if (n == "HandTracking" || n == "MetaHandTrackingAim" || n == "HandInteractionProfile")
                {
                    f.enabled = true;
                    EditorUtility.SetDirty(f);
                }
            }
            EditorUtility.SetDirty(reglages);

            var ancien = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(ancien.gameObject) == RigMains) { ReglerMains(ancien.transform); return; }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigMains);
            var nouveau = (GameObject)PrefabUtility.InstantiatePrefab(prefab, ancien.gameObject.scene);
            nouveau.transform.SetPositionAndRotation(ancien.transform.position, ancien.transform.rotation);
            nouveau.transform.SetSiblingIndex(ancien.transform.GetSiblingIndex());

            // Les objets hors du rig qui pointaient vers l'ancien (caméra des canvas…) suivent le nouveau.
            var dansAncien = new HashSet<Object>();
            foreach (var c in ancien.GetComponentsInChildren<Component>(true))
                if (c != null) { dansAncien.Add(c); dansAncien.Add(c.gameObject); }
            foreach (var racine in ancien.gameObject.scene.GetRootGameObjects())
            {
                if (racine == ancien.gameObject || racine == nouveau) continue;
                foreach (var c in racine.GetComponentsInChildren<Component>(true))
                {
                    if (c == null) continue;
                    var so = new SerializedObject(c);
                    var it = so.GetIterator();
                    bool change = false;
                    while (it.Next(true))
                    {
                        if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                        var cible = it.objectReferenceValue;
                        if (cible == null || !dansAncien.Contains(cible)) continue;
                        it.objectReferenceValue = Equivalent(ancien.transform, nouveau.transform, cible);
                        change = true;
                    }
                    if (change) so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            Object.DestroyImmediate(ancien.gameObject);
            nouveau.name = "XR Origin (XR Rig)";
            ReglerMains(nouveau.transform);
        }

        /// Même chemin relatif et même type de composant dans le nouveau rig.
        static Object Equivalent(Transform ancien, Transform nouveau, Object cible)
        {
            var go = cible as GameObject ?? ((Component)cible).gameObject;
            var t = go.transform == ancien ? nouveau : nouveau.Find(AnimationUtility.CalculateTransformPath(go.transform, ancien));
            if (t == null) return null;
            return cible is GameObject ? t.gameObject : (Object)t.GetComponent(cible.GetType());
        }

        static void ReglerMains(Transform rig)
        {
            // Visuels Quest des mains actifs ; l'objet au script manquant de l'exemple est coupé.
            foreach (var nom in new[] { "Camera Offset/Left Hand/LeftHandQuestVisual", "Camera Offset/Right Hand/RightHandQuestVisual" })
            {
                var t = rig.Find(nom);
                if (t != null) t.gameObject.SetActive(true);
            }
            var vis = rig.Find("Camera Offset/Hand Visualizer");
            if (vis != null) vis.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- Station
        static void ConstruireStation(Transform p)
        {
            Material mur = Mat("Ardoise", new Color(0.30f, 0.33f, 0.37f));
            Material sombre = Mat("ArdoiseFoncee", new Color(0.17f, 0.19f, 0.22f));
            Material ocre = Mat("Ocre", new Color(0.80f, 0.58f, 0.30f));
            Material metal = Mat("Metal", new Color(0.55f, 0.57f, 0.60f), 0.6f, 0.45f);
            Material roche = Mat("Roche", new Color(0.36f, 0.34f, 0.33f));

            Boite(p, "Sol", new Vector3(0f, -0.1f, -10f), new Vector3(8f, 0.2f, 8f), sombre, true);
            Boite(p, "Eperon_Rocheux", new Vector3(0f, -215.2f, -12f), new Vector3(12f, 430f, 13f), roche);
            BoiteBiseautee(p, "Mur_Fond", new Vector3(0f, 1.5f, -13.9f), new Vector3(8f, 3f, 0.2f), mur, collider: true);
            for (int s = -1; s <= 1; s += 2)
            {
                // Murs latéraux et avant : allège basse + bandeau haut, grandes baies ouvertes sur la vallée.
                BoiteBiseautee(p, "Allege_Cote", new Vector3(s * 3.9f, 0.5f, -10f), new Vector3(0.2f, 1f, 8f), mur, collider: true);
                BoiteBiseautee(p, "Bandeau_Cote", new Vector3(s * 3.9f, 2.7f, -10f), new Vector3(0.2f, 0.6f, 8f), mur, collider: true);
                BoiteBiseautee(p, "Allege_Avant", new Vector3(s * 2.5f, 0.5f, -6.1f), new Vector3(3f, 1f, 0.2f), mur, collider: true);
                BoiteBiseautee(p, "Pilier_Avant", new Vector3(s * 3.9f, 1.5f, -6.1f), new Vector3(0.3f, 3f, 0.3f), sombre, collider: true);
                BoiteBiseautee(p, "Pilier_Porte", new Vector3(s * 1.0f, 1.5f, -6.1f), new Vector3(0.2f, 3f, 0.3f), sombre, collider: true);
                BoiteBiseautee(p, "Pilier_Arriere", new Vector3(s * 3.9f, 1.5f, -13.9f), new Vector3(0.3f, 3f, 0.3f), sombre, collider: true);
                BoiteBiseautee(p, "Banc", new Vector3(s * 3.2f, 0.25f, -11f), new Vector3(0.9f, 0.5f, 2.4f), ocre, collider: true);
            }
            BoiteBiseautee(p, "Bandeau_Avant", new Vector3(0f, 2.7f, -6.1f), new Vector3(8f, 0.6f, 0.2f), mur, collider: true);
            BoiteBiseautee(p, "Toit", new Vector3(0f, 3.1f, -10f), new Vector3(8.8f, 0.2f, 8.8f), sombre, collider: true);
            Boite(p, "Liseré_Toit", new Vector3(0f, 2.98f, -5.62f), new Vector3(8.8f, 0.06f, 0.06f), ocre);
            Cylindre(p, "Mat_Antenne", new Vector3(-3f, 5.2f, -12.8f), new Vector3(0.08f, 2f, 0.08f), metal);
            Boite(p, "Panneau_Solaire", new Vector3(2f, 3.45f, -11.5f), new Vector3(2.4f, 0.05f, 1.4f), metal)
                .rotation = Quaternion.Euler(-25f, 0f, 0f);

            Texte(p, "Titre", "<b>Naissance de l’Himalaya</b>",
                new Vector3(0f, 2.72f, -6.30f), Quaternion.identity, 1.18f, new Vector2(6.5f, 0.5f), new Color(0.96f, 0.85f, 0.6f));
            Texte(p, "Accueil",
                "<b>Kala Patthar · 5 566 m</b>\nEverest, Nuptse et Lhotse à l’est, à l’échelle 1:1.\n\n" +
                "Stick gauche pour marcher. Stick droit pour tourner\nou téléporter vers les disques au sol.\n" +
                "Mains libres · toucher ou viser puis pincer.\n" +
                "X · tablette    B · outil    Gâchette · mesure\n\n" +
                "Au belvédère, lancer 70 millions d’années de collision.\nPuis suivre la rampe vers l’ascenseur géologique.",
                new Vector3(2.9f, 1.45f, -8.6f), Quaternion.Euler(0f, 60f, 0f), 0.43f, new Vector2(1.32f, 0.9f), Color.white);
            BoiteBiseautee(p, "Pupitre_Accueil", new Vector3(2.95f, 1.45f, -8.57f), new Vector3(1.45f, 1.0f, 0.04f), sombre, collider: true)
                .rotation = Quaternion.Euler(0f, 60f, 0f);
            // Pupitre légèrement derrière le texte
            var pupitre = p.Find("Pupitre_Accueil");
            pupitre.position += pupitre.forward * 0.03f;
        }

        // ---------------------------------------------------------------- Passerelle
        static void ConstruirePasserelle(Transform p)
        {
            Material metal = Mat("Metal", Color.gray);
            Material sombre = Mat("ArdoiseFoncee", Color.gray);
            Boite(p, "Tablier", new Vector3(0f, -0.05f, -2f), new Vector3(1.8f, 0.1f, 8.2f), sombre, true);
            for (int s = -1; s <= 1; s += 2)
            {
                Boite(p, "Poutre", new Vector3(s * 0.8f, -0.3f, -2f), new Vector3(0.15f, 0.4f, 8.2f), metal);
                Boite(p, "MainCourante", new Vector3(s * 0.88f, 1.05f, -2f), new Vector3(0.05f, 0.05f, 8.2f), metal, true);
                Boite(p, "Lisse", new Vector3(s * 0.88f, 0.55f, -2f), new Vector3(0.03f, 0.03f, 8.2f), metal, true);
                for (int i = 0; i <= 8; i++)
                    Boite(p, "Montant", new Vector3(s * 0.88f, 0.52f, -6f + i), new Vector3(0.05f, 1.05f, 0.05f), metal, true);
                Drapeaux(p, new Vector3(s * 0.88f, 2.1f, -5.9f), new Vector3(s * 0.88f, 2.1f, 1.9f));
            }
        }

        /// <summary>Guirlande de drapeaux de prières (5 couleurs réutilisées), légère flèche au centre.</summary>
        static void Drapeaux(Transform p, Vector3 a, Vector3 b)
        {
            Color[] couleurs = { new Color(0.15f, 0.35f, 0.75f), Color.white, new Color(0.75f, 0.15f, 0.12f),
                new Color(0.15f, 0.55f, 0.25f), new Color(0.95f, 0.78f, 0.15f) };
            string[] noms = { "Drapeau_Bleu", "Drapeau_Blanc", "Drapeau_Rouge", "Drapeau_Vert", "Drapeau_Jaune" };
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n;
                Vector3 pos = Vector3.Lerp(a, b, t) + Vector3.down * (0.35f * 4f * t * (1f - t) + 0.16f);
                Boite(p, "Drapeau", pos, new Vector3(0.01f, 0.28f, 0.22f), Mat(noms[i % 5], couleurs[i % 5]));
            }
        }

        // ---------------------------------------------------------------- Belvédère
        static void ConstruireBelvedere(Transform p)
        {
            Material sombre = Mat("ArdoiseFoncee", Color.gray);
            Material roche = Mat("Roche", Color.gray);
            Material metal = Mat("Metal", Color.gray);
            Material ocre = Mat("Ocre", Color.gray);
            // Arrière opaque sur le promontoire, avant en porte-à-faux avec plancher de verre :
            // depuis le poste, on voit la fosse de coupe et la racine en baissant les yeux.
            Boite(p, "Plateforme", new Vector3(0f, -0.1f, 3.15f), new Vector3(7f, 0.2f, 2.3f), sombre, true);
            Boite(p, "Promontoire", new Vector3(0f, -215.2f, 2.775f), new Vector3(9f, 430f, 3.05f), roche);
            Boite(p, "Plancher_Verre", new Vector3(0f, -0.05f, 6.15f), new Vector3(5f, 0.1f, 3.7f), Verre(), true);
            for (int s = -1; s <= 1; s += 2)
                Boite(p, "Bord_Plancher", new Vector3(s * 3.0f, -0.1f, 6.15f), new Vector3(1f, 0.2f, 3.7f), sombre, true);
            foreach (float z in new[] { 4.3f, 6.15f, 8.0f })
                Boite(p, "Traverse", new Vector3(0f, -0.17f, z), new Vector3(5f, 0.14f, 0.12f), metal);
            Boite(p, "Bordure_Ocre", new Vector3(0f, 0.01f, 7.9f), new Vector3(7f, 0.02f, 0.15f), ocre);
            // Garde-corps : avant et côtés, arrière ouvert sur la passerelle
            Boite(p, "MainCourante_Avant", new Vector3(0f, 1.05f, 7.95f), new Vector3(7f, 0.06f, 0.06f), metal, true);
            Boite(p, "Lisse_Avant", new Vector3(0f, 0.55f, 7.95f), new Vector3(7f, 0.03f, 0.03f), metal, true);
            for (int s = -1; s <= 1; s += 2)
            {
                if (s < 0)
                {
                    Boite(p, "MainCourante_Cote", new Vector3(s * 3.45f, 1.05f, 5f), new Vector3(0.06f, 0.06f, 6f), metal, true);
                    Boite(p, "Lisse_Cote", new Vector3(s * 3.45f, 0.55f, 5f), new Vector3(0.03f, 0.03f, 6f), metal, true);
                }
                else
                {
                    // Côté droit : ouverture (z 4,6 → 6,4) vers la rampe du chemin de terrain.
                    Boite(p, "MainCourante_Cote", new Vector3(3.45f, 1.05f, 3.3f), new Vector3(0.06f, 0.06f, 2.6f), metal, true);
                    Boite(p, "MainCourante_Cote", new Vector3(3.45f, 1.05f, 7.2f), new Vector3(0.06f, 0.06f, 1.6f), metal, true);
                }
                Boite(p, "MainCourante_Arriere", new Vector3(s * 2.2f, 1.05f, 2.05f), new Vector3(2.5f, 0.06f, 0.06f), metal, true);
                for (int i = 0; i <= 6; i++)
                    if (s < 0 || i < 3 || i > 4)
                        Boite(p, "Montant", new Vector3(s * 3.45f, 0.52f, 2f + i), new Vector3(0.05f, 1.05f, 0.05f), metal, true);
                if (s > 0) Texte(p, "Panneau_Chemin", "Chemin du poste de terrain →\n<size=70%>coupe de la collision, de près</size>",
                new Vector3(3.3f, 1.55f, 5.5f), Quaternion.Euler(0f, 90f, 0f), 0.4f, new Vector2(1.6f, 0.4f), new Color(0.96f, 0.85f, 0.6f));
            }
            for (int i = 0; i <= 7; i++)
                Boite(p, "Montant", new Vector3(-3.45f + i, 0.52f, 7.95f), new Vector3(0.05f, 1.05f, 0.05f), metal, true);
            // Âge de la collision et hauteur de l'Everest à l'instant affiché (mis à jour par ReliefVivant).
            Texte(p, "Age_Collision", "<b>Aujourd'hui</b>\n<size=80%>Everest : 8849 m</size>",
                new Vector3(2.2f, 1.25f, 7.93f), Quaternion.identity, 0.36f, new Vector2(2.4f, 0.3f), new Color(0.96f, 0.85f, 0.6f));
        }

        // ---------------------------------------------------------------- Relief réel (Everest)
        // Grille d'altitudes exportée avec BlenderGIS (Blender/exporte_relief_everest.py, données GMRT, CC BY 4.0),
        // à l'échelle 1:1 : +z = est (Everest droit devant), +x = sud. Le site (station, belvédère, plateau)
        // repose sur une terrasse aplanie au niveau y = Vallee, fondue dans le relief sur 160 m.
        const string FichierRelief = "Assets/_Project/Data/Relief_Everest.bytes";
        const string FichierSommets = "Assets/_Project/Data/Relief_Everest_Sommets.txt";
        static readonly Rect EmpriseSite = Rect.MinMaxRect(-14f, -18f, 68f, 54f); // (x, z)
        const float FonduSite = 160f;
        static ReliefReel _relief;
        static OutilsGeologue.Sommet[] _sommets;

        /// <summary>Altitude réelle (m) correspondant à y = 0 dans la scène.</summary>
        static float AltitudeY0 => _relief.AltitudeOrigine - Vallee;

        static float HauteurScene(float x, float z)
        {
            float h = _relief.Altitude(x, z) - AltitudeY0;
            float dx = Mathf.Max(EmpriseSite.xMin - x, 0f, x - EmpriseSite.xMax);
            float dz = Mathf.Max(EmpriseSite.yMin - z, 0f, z - EmpriseSite.yMax);
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Sqrt(dx * dx + dz * dz) / FonduSite);
            return Mathf.Lerp(Vallee - 0.5f, h, w);
        }

        static void ConstruireReliefReel(Transform p)
        {
            _relief = new ReliefReel(AssetDatabase.LoadAssetAtPath<TextAsset>(FichierRelief).bytes);
            // Proche : 2,4 km autour du site, maille de 30 m, texture de 2,3 m/texel.
            // Lointain : toute la grille, maille de 200 m, texture de 17 m/texel, abaissé sous la zone proche.
            var terrain = Enfant(p, "Relief");
            var proche = new Rect(-1175f, -1180f, 2400f, 2400f);
            var tout = Rect.MinMaxRect(_relief.X0, _relief.Z0, _relief.XMax, _relief.ZMax);
            var avecNeige = new[] { MatRelief("Relief_Proche", proche, 1024, true), MatRelief("Relief_Lointain", tout, 2048, true) };
            var sansNeige = new[] { MatRelief("Relief_Proche_SansNeige", proche, 1024, false), MatRelief("Relief_Lointain_SansNeige", tout, 2048, false) };
            for (int k = 0; k < 2; k++)
            {
                var m = avecNeige[k];
                m.shader = Shader.Find("Expedition/ReliefAltitude");
                m.SetTexture("_Roche", sansNeige[k].GetTexture("_BaseMap"));
                m.SetFloat("_Altitude", AltitudeY0);
                EditorUtility.SetDirty(m);
            }
            Relief(terrain, "Relief_Proche", proche, 30f, Rect.zero, avecNeige[0], ShadowCastingMode.Off);
            Relief(terrain, "Relief_Lointain", tout, 200f, proche, avecNeige[1], ShadowCastingMode.Off);
            var etiquettes = ConstruireSommets(p);
            ConstruirePlaques(p);

            // La collision se voit dans le vrai relief : les montagnes montent et la région se raccourcit.
            var coupe = Object.FindAnyObjectByType<CoupeDeformation>();
            var sc = new SerializedObject(coupe);
            sc.FindProperty("progressionPourcent").floatValue = 0f;   // état initial : plaques séparées (Lecture → aujourd'hui)
            sc.ApplyModifiedPropertiesWithoutUndo();
            var vivant = p.gameObject.AddComponent<ReliefVivant>();
            var sv = new SerializedObject(vivant);
            sv.FindProperty("coupe").objectReferenceValue = coupe;
            sv.FindProperty("relief").objectReferenceValue = terrain;
            sv.FindProperty("niveauSite").floatValue = Vallee;
            sv.FindProperty("altitudeSite").floatValue = _relief.AltitudeOrigine;
            var pe = sv.FindProperty("etiquettes");
            var pp = sv.FindProperty("positionsReelles");
            pe.arraySize = etiquettes.Count; pp.arraySize = etiquettes.Count;
            for (int i = 0; i < etiquettes.Count; i++)
            {
                pe.GetArrayElementAtIndex(i).objectReferenceValue = etiquettes[i];
                pp.GetArrayElementAtIndex(i).vector3Value = etiquettes[i].position;
            }
            sv.FindProperty("ageTexte").objectReferenceValue = GameObject.Find("Expedition/Belvedere/Age_Collision").GetComponent<TMP_Text>();
            sv.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Les deux plaques dans le ciel du paysage : l'Inde au sud (à droite du regard) pousse vers le nord,
        /// l'Eurasie au nord (à gauche). Grandes étiquettes lisibles depuis le belvédère.
        /// </summary>
        static void ConstruirePlaques(Transform p)
        {
            var groupe = Enfant(p, "Plaques");
            Plaque(groupe, "Plaque_Indienne", new Vector3(6500f, 2600f, 5200f),
                "<b>Plaque indienne</b>\n<size=70%>← pousse vers le nord, ~5 cm par an</size>", new Color(1f, 0.78f, 0.45f));
            Plaque(groupe, "Plaque_Eurasienne", new Vector3(-6500f, 2600f, 5200f),
                "<b>Plaque eurasienne</b>\n<size=70%>résiste : la croûte s'épaissit →</size>", new Color(0.62f, 0.82f, 1f));
        }

        static void Plaque(Transform p, string nom, Vector3 pos, string texte, Color couleur)
        {
            float taille = new Vector2(pos.x, pos.z).magnitude * 0.11f;
            var t = Texte(p, nom, texte, pos, Quaternion.LookRotation(new Vector3(pos.x, 0f, pos.z).normalized),
                taille, new Vector2(taille * 6f, taille * 0.9f), couleur);
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        static Renderer Relief(Transform p, string nom, Rect zone, float pas, Rect trou, Material mat, ShadowCastingMode ombres)
        {
            int nx = Mathf.FloorToInt(zone.width / pas) + 1, nz = Mathf.FloorToInt(zone.height / pas) + 1;
            var v = new Vector3[nx * nz];
            var uv = new Vector2[nx * nz];
            bool avecTrou = trou.width > 0f;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    float x = zone.xMin + i * pas, z = zone.yMin + j * pas;
                    float y = HauteurScene(x, z);
                    if (avecTrou && trou.Contains(new Vector2(x, z))) y -= 25f;
                    v[j * nx + i] = new Vector3(x, y, z);
                    uv[j * nx + i] = new Vector2((x - zone.xMin) / zone.width, (z - zone.yMin) / zone.height);
                }
            // Quads entièrement sous la zone proche : inutiles.
            Rect interieur = avecTrou ? new Rect(trou.x + pas, trou.y + pas, trou.width - 2f * pas, trou.height - 2f * pas) : Rect.zero;
            var tri = new List<int>();
            for (int j = 0; j < nz - 1; j++)
                for (int i = 0; i < nx - 1; i++)
                {
                    int a = j * nx + i, b = a + 1, c = a + nx, d = c + 1;
                    if (avecTrou && interieur.Contains(new Vector2(v[a].x, v[a].z)) && interieur.Contains(new Vector2(v[d].x, v[d].z))) continue;
                    tri.Add(a); tri.Add(c); tri.Add(d);
                    tri.Add(a); tri.Add(d); tri.Add(b);
                }
            var mesh = new Mesh { name = nom };
            if (v.Length > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = v;
            mesh.uv = uv;
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EnregistrerMesh(mesh);

            var go = new GameObject(nom, typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
            go.transform.SetParent(p, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ombres;
            go.GetComponent<MeshCollider>().sharedMesh = mesh;
            // Pas de batching statique : la transformation suit la collision (ReliefVivant).
            return r;
        }

        /// <summary>
        /// Texture de couleur calculée depuis le relief réel : neige selon l'altitude et la pente
        /// (limite des neiges ~5 500–5 900 m, plus haut seules les faces très raides restent rocheuses),
        /// moraines claires dans les fonds plats sous 5 400 m, roche ailleurs ; creux assombris (courbure).
        /// </summary>
        static Material MatRelief(string nom, Rect zone, int res, bool avecNeige)
        {
            const string dossier = "Assets/_Project/Textures/Expedition";
            Dossier(dossier);
            string chemin = dossier + "/T_" + nom + ".png";
            var tex = new Texture2D(res, res, TextureFormat.RGB24, false);
            var px = new Color32[res * res];
            Color roche = new Color(0.30f, 0.28f, 0.27f), rocheClaire = new Color(0.46f, 0.42f, 0.38f);
            Color moraine = new Color(0.58f, 0.54f, 0.49f), neige = new Color(0.93f, 0.95f, 0.98f), neigeOmbre = new Color(0.80f, 0.85f, 0.93f);
            const float d = 50f;
            for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                {
                    float x = zone.xMin + (i + 0.5f) / res * zone.width, z = zone.yMin + (j + 0.5f) / res * zone.height;
                    float h = _relief.Altitude(x, z);
                    float hx1 = _relief.Altitude(x + d, z), hx0 = _relief.Altitude(x - d, z);
                    float hz1 = _relief.Altitude(x, z + d), hz0 = _relief.Altitude(x, z - d);
                    float gx = (hx1 - hx0) / (2f * d), gz = (hz1 - hz0) / (2f * d);
                    float ny = 1f / Mathf.Sqrt(1f + gx * gx + gz * gz);
                    float courbure = (hx1 + hx0 + hz1 + hz0 - 4f * h) / (d * d);   // > 0 : creux
                    float bruit = Mathf.PerlinNoise(x * 0.004f + 31f, z * 0.004f + 17f);
                    float grain = Mathf.PerlinNoise(x * 0.05f, z * 0.05f);
                    float alt = h + (bruit - 0.5f) * 300f;

                    float pentePourNeige = Mathf.Lerp(0.78f, 0.55f, Mathf.InverseLerp(6000f, 7800f, alt));
                    float aNeige = !avecNeige ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5700f, 6200f, alt))
                                 * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pentePourNeige - 0.08f, pentePourNeige + 0.08f, ny));
                    float aMoraine = (1f - Mathf.InverseLerp(5200f, 5450f, alt)) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 0.96f, ny));
                    Color c = Color.Lerp(roche, rocheClaire, bruit * 0.6f + grain * 0.4f);
                    c = Color.Lerp(c, moraine, aMoraine);
                    c = Color.Lerp(c, Color.Lerp(neigeOmbre, neige, grain), aNeige);
                    float filon = Mathf.PerlinNoise(x*0.016f + 33f, z*0.012f + h*0.027f);
                    float rocheNue = (1f - aNeige) * (1f - aMoraine);
                    c *= 1f + (filon - 0.5f) * 0.46f * rocheNue;
                    c *= 1f - Mathf.Clamp01(courbure * 40f) * 0.32f;                 // creux plus sombres
                    px[j * res + i] = c;
                }
            tex.SetPixels32(px);
            System.IO.File.WriteAllBytes(chemin, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(chemin);
            var imp = (TextureImporter)AssetImporter.GetAtPath(chemin);
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.maxTextureSize = res;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 4;
            CompressionQuest(imp);
            imp.SaveAndReimport();

            var m = Mat(nom, Color.white, 0f, 0.1f);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(chemin));
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Étiquettes des sommets réels (lisibles de loin : taille ∝ distance), tournées vers le site.</summary>
        static List<Transform> ConstruireSommets(Transform p)
        {
            var groupe = Enfant(p, "Sommets");
            var etiquettes = new List<Transform>();
            var liste = new List<OutilsGeologue.Sommet>();
            foreach (var ligne in AssetDatabase.LoadAssetAtPath<TextAsset>(FichierSommets).text.Split('\n'))
            {
                var c = ligne.Trim().Split(';');
                if (c.Length < 4 || c[0] == "Kala Patthar") continue;
                float x = float.Parse(c[1], CultureInfo.InvariantCulture), z = float.Parse(c[2], CultureInfo.InvariantCulture);
                if (!_relief.Contient(x, z)) continue;
                int alt = int.Parse(c[3], CultureInfo.InvariantCulture);
                var sommet = new Vector3(x, HauteurScene(x, z), z);
                liste.Add(new OutilsGeologue.Sommet { nom = c[0], position = sommet, altitude = alt });
                // Texte de ~0,155 × taille de police de haut : ~1,5° vu du site, quelle que soit la distance.
                float taille = new Vector2(x, z).magnitude * 0.17f;
                var t = Texte(groupe, "Sommet_" + c[0], "<b>" + c[0] + "</b>\n<size=65%>" + alt + " m</size>",
                    sommet + Vector3.up * taille * 0.13f, Quaternion.LookRotation(new Vector3(x, 0f, z).normalized),
                    taille, new Vector2(taille * 2.6f, taille * 0.8f), Color.white);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                etiquettes.Add(t.transform);
            }
            _sommets = liste.ToArray();
            return etiquettes;
        }

        // ---------------------------------------------------------------- Téléportation
        static void ConstruireTeleportation(Transform p)
        {
            var interacteur = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>()
                .GetComponentInChildren<XRRayInteractor>(true);
            // Le premier XRRayInteractor du rig est le « Teleport Interactor ».
            foreach (var r in Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>().GetComponentsInChildren<XRRayInteractor>(true))
                if (r.name.Contains("Teleport")) { interacteur = r; break; }

            // Les mains seules ne disposent pas du stick de marche. Les points rapprochés
            // permettent de rejoindre le poste par le parcours existant dans les deux sens.
            foreach (string chemin in new[] { "Passerelle/Tablier", "Belvedere/Plateforme",
                         "Belvedere/Plancher_Verre", "PosteTerrain/Rampe_Belvedere" })
            {
                var sol = p.parent.Find(chemin).gameObject.AddComponent<TeleportationArea>();
                sol.matchOrientation = MatchOrientation.WorldSpaceUp;
                if (interacteur != null) sol.interactionLayers = interacteur.interactionLayers;
            }
            for (int i = 0; i < 6; i++)
            {
                var etape = Vector3.Lerp(new Vector3(18.6f,Plateau,5.65f),
                    new Vector3(37.8f,Plateau,10.8f),i/6f);
                Point(p, "Relais_" + i, etape, 0f, null, interacteur);
            }
            Point(p, "Point_Terrain", new Vector3(37.8f, Plateau, 10.8f), 0f, "Accès ascenseur", interacteur);
            Point(p, "Point_Depart", Depart, 180f, "Départ · Station", interacteur);
            Point(p, "Point_Poste", Poste, 0f, "Poste · Belvédère", interacteur);
        }

        static void Point(Transform p, string nom, Vector3 pos, float rotationEtiquette, string texte, XRRayInteractor interacteur)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(p, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.identity); // regard vers la vallée (+z)
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(1.4f, 0.1f, 1.4f);
            col.center = new Vector3(0f, 0.04f, 0f);
            var ancre = go.AddComponent<TeleportationAnchor>();
            ancre.matchOrientation = texte == null ? MatchOrientation.WorldSpaceUp : MatchOrientation.TargetUpAndForward;
            if (interacteur != null) ancre.interactionLayers = interacteur.interactionLayers;

            if (texte == null)
            {
                // Repère discret, sans panneau suspendu sur le chemin.
                col.size = new Vector3(1.2f, 0.03f, 1.2f);
                col.center = Vector3.zero;
                Cylindre(go.transform, "Relais", pos + Vector3.up * 0.012f,
                    new Vector3(0.7f, 0.009f, 0.7f), Mat("Ocre", Color.gray));
                return;
            }
            Cylindre(go.transform, "Disque", pos + Vector3.up * 0.012f, new Vector3(1.2f, 0.01f, 1.2f),
                Mat("Balise", new Color(0.95f, 0.70f, 0.30f), 0f, 0.3f, new Color(0.55f, 0.35f, 0.08f)));
            Cylindre(go.transform, "Fleche", pos + new Vector3(0f, 0.02f, 0.35f), new Vector3(0.18f, 0.012f, 0.18f), Mat("ArdoiseFoncee", Color.gray));
            // Deux faces pour que le nom reste lisible en revenant sur ses pas.
            var centre = pos + Vector3.up * 2.35f;
            Boite(go.transform, "FondRepere", centre, new Vector3(1.04f,0.16f,0.022f), Mat("ArdoiseFoncee", Color.gray));
            for (int face = 0; face < 2; face++)
            {
                var rot = Quaternion.Euler(0f, rotationEtiquette + face*180f, 0f);
                Texte(go.transform, "Etiquette", texte, centre - rot * Vector3.forward * 0.015f, rot,
                    0.62f, new Vector2(1f, 0.14f), new Color(0.96f, 0.85f, 0.6f));
            }
        }

        // ---------------------------------------------------------------- Console du poste
        static void DeplacerConsole()
        {
            var musee = GameObject.Find("Musee").transform;
            // Dans CollisionPlaquesVR, l'utilisateur se tenait 0,5 m derrière l'origine de « Musee ».
            // La console pivote de 40° vers la gauche autour du poste : la vue droit devant
            // (crête, puis racine en regardant vers le bas) reste dégagée sans changer de place.
            var rot = Quaternion.Euler(0f, -40f, 0f);
            musee.SetPositionAndRotation(Poste + rot * new Vector3(0f, 0f, 0.5f), rot);
            // Tableau de légende à sa place d'origine (au-dessus de la coupe).
            musee.Find("Panneau_Legende").SetLocalPositionAndRotation(new Vector3(0f, 1.58f, 1.52f), Quaternion.identity);
            musee.Find("Legende").SetLocalPositionAndRotation(new Vector3(0f, 1.58f, 1.50f), Quaternion.identity);
        }

        static void RelierConsole()
        {
            var panneau = Object.FindAnyObjectByType<PanneauProgression>();
            var so = new SerializedObject(panneau);
            so.FindProperty("vueInitialeSurface").boolValue = true;
            so.FindProperty("epaisseurReelleKm").floatValue = 35f;   // croûte continentale avant la collision
            Nettoyer(so.FindProperty("reperesSurface"));
            Nettoyer(so.FindProperty("reperesCoupe"));
            so.FindProperty("gabaritLegende").stringValue =
                "<b><size=86%>Himalaya · collision de l'Inde et de l'Eurasie</size></b>\n" +
                "<size=62%>Le rapprochement des continents épaissit la croûte : une crête monte, une racine s'enfonce.</size>\n" +
                "<size=74%>Coupe verticale · {etape}</size>\n" +
                "<size=64%><color=#D9B370>■</color> Croûte supérieure    <color=#B4553F>■</color> Croûte inférieure</size>\n" +
                "<size=56%><i>Croûte : 35 km avant la collision, jusqu'à 70 km sous le Tibet aujourd'hui.</i></size>";

            // Mesure du raccourcissement, au-dessus du relief (copie du style de Texte_Relief, créée une seule fois).
            // Bouton « Mémoriser l'instant A » sous la rangée de boutons ; la consigne descend et sert
            // aussi à afficher la comparaison des deux instants (copiés tels quels sur la console du poste).
            var console = panneau.transform;
            var ancienBouton = console.Find("BoutonMemoriser");
            if (ancienBouton != null) Object.DestroyImmediate(ancienBouton.gameObject);
            var memo = BoutonUI(console, "BoutonMemoriser", new Vector2(0f, -128f), out TMP_Text libMemo);
            ((RectTransform)memo.transform).sizeDelta = new Vector2(440f, 64f);
            ((RectTransform)libMemo.transform).sizeDelta = new Vector2(420f, 60f);
            libMemo.fontSize = 30f;
            libMemo.text = "Mémoriser l'instant A";
            var consigneConsole = (RectTransform)console.Find("Consigne");
            consigneConsole.anchoredPosition = new Vector2(0f, -218f);
            consigneConsole.sizeDelta = new Vector2(870f, 110f);
            var tc = consigneConsole.GetComponent<TMP_Text>();
            tc.fontSize = 25f;
            tc.enableAutoSizing = false;
            tc.textWrappingMode = TextWrappingModes.Normal;
            tc.text = "Mets en pause, mémorise l'instant A, puis avance :\ncompare la croûte sous le relief.";

            var relief = (TMP_Text)so.FindProperty("reliefTexte").objectReferenceValue;
            var existant = relief.transform.parent.Find("Texte_Raccourcissement");
            var raccourci = existant != null ? existant.gameObject : Object.Instantiate(relief.gameObject, relief.transform.parent);
            raccourci.name = "Texte_Raccourcissement";
            raccourci.transform.position = relief.transform.position + Vector3.up * 0.08f;
            raccourci.SetActive(true);
            so.FindProperty("raccourcissementTexte").objectReferenceValue = raccourci.GetComponent<TMP_Text>();
            so.ApplyModifiedPropertiesWithoutUndo();

            // Textes affichés hors mode Play : mêmes unités et légende qu'au démarrage.
            relief.text = "Relief : +0,0 km";
            raccourci.GetComponent<TMP_Text>().text = "Raccourcissement : 0 %";
            var racine = (TMP_Text)so.FindProperty("racineTexte").objectReferenceValue;
            if (racine != null) racine.text = "Racine : 0,0 km";
            var legende = (TMP_Text)so.FindProperty("legende").objectReferenceValue;
            if (legende != null) legende.text = so.FindProperty("gabaritLegende").stringValue.Replace("{etape}", "Avant le contact");
        }

        /// <summary>Retire les références perdues (objets de l'ancienne partie générée).</summary>
        static void Nettoyer(SerializedProperty tableau)
        {
            for (int i = tableau.arraySize - 1; i >= 0; i--)
                if (tableau.GetArrayElementAtIndex(i).objectReferenceValue == null) tableau.DeleteArrayElementAtIndex(i);
        }

        static void Ajouter(SerializedProperty tableau, Object valeur)
        {
            for (int i = 0; i < tableau.arraySize; i++)
                if (tableau.GetArrayElementAtIndex(i).objectReferenceValue == valeur) return;
            // Retire les références perdues lors d'une reconstruction précédente.
            for (int i = tableau.arraySize - 1; i >= 0; i--)
                if (tableau.GetArrayElementAtIndex(i).objectReferenceValue == null) tableau.DeleteArrayElementAtIndex(i);
            tableau.arraySize++;
            tableau.GetArrayElementAtIndex(tableau.arraySize - 1).objectReferenceValue = valeur;
        }

        // ---------------------------------------------------------------- Parcours à pied : barrières invisibles
        /// <summary>
        /// Colliders invisibles (1,5 m) le long des murs, garde-corps et bords existants :
        /// on ne peut ni sortir de la station par les baies, ni tomber de la passerelle ou du belvédère.
        /// </summary>
        static void ConstruireBarrieresParcours(Transform p)
        {
            // Station : fond, côtés, allèges avant (porte de 2 m au centre) — hauteur totale des murs (3 m).
            Barriere(p, new Vector3(-4f, 0f, -13.9f), new Vector3(4f, 0f, -13.9f), 3f);
            Barriere(p, new Vector3(-3.9f, 0f, -14f), new Vector3(-3.9f, 0f, -6f), 3f);
            Barriere(p, new Vector3(3.9f, 0f, -14f), new Vector3(3.9f, 0f, -6f), 3f);
            Barriere(p, new Vector3(-4f, 0f, -6.1f), new Vector3(-1f, 0f, -6.1f), 3f);
            Barriere(p, new Vector3(1f, 0f, -6.1f), new Vector3(4f, 0f, -6.1f), 3f);
            // Passerelle (2,2 m pour bloquer même la tête d'un visiteur grand).
            Barriere(p, new Vector3(-0.9f, 0f, -6.1f), new Vector3(-0.9f, 0f, 2.05f));
            Barriere(p, new Vector3(0.9f, 0f, -6.1f), new Vector3(0.9f, 0f, 2.05f));
            // Belvédère : arrière (de part et d'autre de la passerelle), gauche, avant, droite avec ouverture
            Barriere(p, new Vector3(-3.5f, 0f, 2.05f), new Vector3(-0.9f, 0f, 2.05f));
            Barriere(p, new Vector3(0.9f, 0f, 2.05f), new Vector3(3.5f, 0f, 2.05f));
            Barriere(p, new Vector3(-3.45f, 0f, 2f), new Vector3(-3.45f, 0f, 8f));
            Barriere(p, new Vector3(-3.5f, 0f, 7.95f), new Vector3(3.5f, 0f, 7.95f));
            Barriere(p, new Vector3(3.45f, 0f, 2f), new Vector3(3.45f, 0f, 4.6f));
            Barriere(p, new Vector3(3.45f, 0f, 6.4f), new Vector3(3.45f, 0f, 8f));
        }

        // ---------------------------------------------------------------- Poste de terrain
        // Plateau rocheux (sommet y = −4) relié au belvédère par une rampe ; au centre, une tranchée
        // avec rampe descendante longe une coupe de terrain (même modèle, même progression).
        const float Plateau = -4f;
        const float TerrainX = 40f;      // axe de la coupe de terrain
        const float FaceTerrainZ = 20f;  // face de la coupe de terrain

        static void ConstruirePosteTerrain(Transform p)
        {
            Material roche = Mat("Roche", Color.gray);
            Material sombre = Mat("ArdoiseFoncee", Color.gray);
            Material ocre = Mat("Ocre", Color.gray);
            Material manteau = SansOmbre("ManteauTerrain", new Color(0.15f,0.185f,0.22f));
            Material vallee = Mat("Vallee", Color.gray);

            // Rampe belvédère (y 0) → plateau (y −4), avec garde-corps.
            Rampe(p, "Rampe_Belvedere", new Vector3(3.4f, 0f, 5.5f), new Vector3(17.6f, Plateau, 5.5f), 1.8f, sombre);
            GardeCorps(p, new Vector3(3.4f, 0f, 4.6f), new Vector3(17.6f, Plateau, 4.6f));
            GardeCorps(p, new Vector3(3.4f, 0f, 6.4f), new Vector3(17.6f, Plateau, 6.4f));

            // Plateau en 4 blocs autour de la fosse (tranchée z 14 → 20, coupe z 20 → 40, x 25 → 55).
            float haut = 440f + Plateau, cy = (Plateau - 440f) * 0.5f;
            PaveSol(p, "Plateau_Avant", 17f, 64f, -10f, 14f, Plateau, cy, haut, vallee);
            PaveSol(p, "Plateau_Arriere", 17f, 64f, 40f, 50f, Plateau, cy, haut, vallee);
            PaveSol(p, "Plateau_Gauche", 17f, 25f, 14f, 40f, Plateau, cy, haut, vallee);
            PaveSol(p, "Plateau_Droite", 55f, 64f, 14f, 40f, Plateau, cy, haut, vallee);

            // Garde-corps : pourtour du plateau (entrée de la rampe à l'ouest) et bord de la fosse.
            GardeCorps(p, new Vector3(17.1f, Plateau, -10f), new Vector3(17.1f, Plateau, 4.6f));
            GardeCorps(p, new Vector3(17.1f, Plateau, 6.4f), new Vector3(17.1f, Plateau, 50f));
            GardeCorps(p, new Vector3(63.9f, Plateau, -10f), new Vector3(63.9f, Plateau, 50f));
            GardeCorps(p, new Vector3(17f, Plateau, -9.9f), new Vector3(64f, Plateau, -9.9f));
            GardeCorps(p, new Vector3(17f, Plateau, 49.9f), new Vector3(64f, Plateau, 49.9f));
            GardeCorps(p, new Vector3(25f, Plateau, 13.9f), new Vector3(55.1f, Plateau, 13.9f));
            GardeCorps(p, new Vector3(55.1f, Plateau, 16.5f), new Vector3(55.1f, Plateau, 40f));
            GardeCorps(p, new Vector3(25f, Plateau, 40.1f), new Vector3(55f, Plateau, 40.1f));
            GardeCorps(p, new Vector3(24.9f, Plateau, 14f), new Vector3(24.9f, Plateau, 40f));

            // Tranchée : rampe le long de la face (à ~4 m), palier bas, fond.
            Rampe(p, "Rampe_Tranchee", new Vector3(55.2f, Plateau, 15.2f), new Vector3(29f, -13f, 15.2f), 2.2f, sombre);
            GardeCorps(p, new Vector3(55.2f, Plateau, 16.35f), new Vector3(29f, -13f, 16.35f));
            Boite(p, "Palier_Bas", new Vector3(27.1f, -13.1f, 15.8f), new Vector3(4.2f, 0.2f, 3.6f), sombre, true);
            GardeCorps(p, new Vector3(25f, -13f, 17.6f), new Vector3(29.2f, -13f, 17.6f));
            GardeCorps(p, new Vector3(29.2f, -13f, 16.35f), new Vector3(29.2f, -13f, 17.6f));
            Boite(p, "Fond_Tranchee", new Vector3(TerrainX, -16.5f, 17f), new Vector3(30f, 1f, 6f), manteau, true);
            Boite(p, "Manteau_Terrain", new Vector3(TerrainX, -25f, FaceTerrainZ + 10.2f), new Vector3(30f, 31.52f, 19.6f), manteau, true);

            // Coupe de terrain : même composant que la crête panoramique, à l'échelle du marcheur.
            var go = new GameObject("Coupe_Terrain");
            go.transform.SetParent(p, false);
            go.transform.position = new Vector3(TerrainX, Plateau - 0.21f * 25f, FaceTerrainZ);
            var surf = MeshEnfant(go.transform, "Surface", Mat("RocheCrete", Color.gray));
            var sup = MeshEnfant(go.transform, "Face_CroûteSuperieure", Strates(true));
            var inf = MeshEnfant(go.transform, "Face_CroûteInferieure", Strates(false));
            var crete = go.AddComponent<CretePaysage>();
            var so = new SerializedObject(crete);
            so.FindProperty("coupe").objectReferenceValue = Object.FindAnyObjectByType<CoupeDeformation>();
            so.FindProperty("surface").objectReferenceValue = surf;
            so.FindProperty("faceSuperieure").objectReferenceValue = sup;
            so.FindProperty("faceInferieure").objectReferenceValue = inf;
            so.FindProperty("echelleX").floatValue = 20f;
            so.FindProperty("echelleY").floatValue = 25f;
            so.FindProperty("longueurCrete").floatValue = 20f;
            so.FindProperty("colonnesParPlaque").intValue = 64;
            so.FindProperty("rangees").intValue = 10;
            so.FindProperty("prefixeNom").stringValue = "CoupeTerrain";
            so.ApplyModifiedPropertiesWithoutUndo();
            crete.Construire(0.02f, 0.21f, 0.70f, false);
            foreach (var m in crete.Maillages) EnregistrerMesh(m);
            // Les faces sont dans l'ombre de la tranchée : on les garde éclairées pour lire couches et racine.
            sup.GetComponent<MeshRenderer>().receiveShadows = false;
            inf.GetComponent<MeshRenderer>().receiveShadows = false;

            // Étiquettes posées devant la face
            Color clair = new Color(1f, 0.93f, 0.78f);
            float zE = FaceTerrainZ - 0.05f;
            Texte(p, "Etiquette_Sup", "Croûte supérieure", new Vector3(TerrainX + 8f, Plateau - 0.9f, zE), Quaternion.identity, 2.4f, new Vector2(8f, 1f), new Color(0.12f,0.08f,0.04f));
            Texte(p, "Etiquette_Inf", "Croûte inférieure", new Vector3(TerrainX + 9f, Plateau - 3.6f, zE), Quaternion.identity, 2.4f, new Vector2(8f, 1f), clair);
            Texte(p, "Etiquette_Racine", "Manteau", new Vector3(TerrainX - 7f, Plateau - 6.6f, zE), Quaternion.identity, 2.2f, new Vector2(7f, 1f), clair);
            Texte(p, "Etiquette_Relief", "Relief ↑", new Vector3(TerrainX, Plateau + 2.4f, FaceTerrainZ + 1f), Quaternion.identity, 2.6f, new Vector2(6f, 1f), clair);

            Texte(p, "Moho", "Trait doré · limite croûte–manteau", new Vector3(TerrainX + 6.3f, Plateau - 5.9f, zE),
                Quaternion.identity, 1.75f, new Vector2(9f, 0.7f), new Color(1f,0.82f,0.5f));
            // Chemin visible (bandes ocre) : arrivée de la rampe → console → entrée de la tranchée.
            Bande(p, new Vector3(17.6f, Plateau, 5.5f), new Vector3(TerrainX, Plateau, 9.6f), ocre);
            Bande(p, new Vector3(TerrainX, Plateau, 9.6f), new Vector3(58f, Plateau, 11f), ocre);
            Bande(p, new Vector3(58f, Plateau, 11f), new Vector3(58f, Plateau, 15.2f), ocre);
            Bande(p, new Vector3(58f, Plateau, 15.2f), new Vector3(55.2f, Plateau, 15.2f), ocre);
            for (int i = 0; i < 4; i++) // cairns (modèle Blender : pierres plates empilées)
            {
                var cairn = Modele(p, "Cairn", "Cairn", new Vector3(21f + i * 9f, Plateau, 4.2f + i * 1.2f),
                    Quaternion.Euler(0f, 30f * i, 0f), Vector3.one * 1.1f, roche);
                cairn.gameObject.AddComponent<BoxCollider>();
            }
            Texte(p, "Titre_Poste", "<b>Poste de terrain</b>\n<size=70%>Ascenseur à gauche · Rampe à droite</size>",
                new Vector3(TerrainX, Plateau + 2.6f, 12.6f), Quaternion.identity, 0.6f, new Vector2(4f, 0.8f), new Color(0.96f, 0.85f, 0.6f));

            // Console relais : copie de la console du belvédère, pilotant la même simulation.
            var original = Object.FindAnyObjectByType<PanneauProgression>();
            var copie = Object.Instantiate(original.gameObject, p);
            copie.name = "Console_Terrain";
            Object.DestroyImmediate(copie.GetComponent<PanneauProgression>());
            copie.transform.SetPositionAndRotation(new Vector3(TerrainX, Plateau + 0.62f, 10.6f), Quaternion.Euler(36.5f, 0f, 0f));
            Boite(p, "Pupitre_Console", new Vector3(TerrainX, Plateau + 0.28f, 10.75f), new Vector3(1.1f, 0.56f, 0.4f), sombre, true);
            var consigne = copie.transform.Find("Consigne");
            if (consigne != null) consigne.GetComponent<TMP_Text>().text = "Même progression que la console du belvédère";
            var relais = copie.AddComponent<ConsoleRelais>();
            var sr = new SerializedObject(relais);
            sr.FindProperty("principal").objectReferenceValue = original;
            sr.FindProperty("coupe").objectReferenceValue = Object.FindAnyObjectByType<CoupeDeformation>();
            sr.FindProperty("curseur").objectReferenceValue = copie.GetComponentInChildren<UnityEngine.UI.Slider>(true);
            sr.FindProperty("valeurTexte").objectReferenceValue = copie.transform.Find("Valeur").GetComponent<TMP_Text>();
            sr.FindProperty("etapeTexte").objectReferenceValue = copie.transform.Find("Etape").GetComponent<TMP_Text>();
            sr.FindProperty("boutonLecture").objectReferenceValue = copie.transform.Find("BoutonLecture").GetComponent<UnityEngine.UI.Button>();
            sr.FindProperty("libelleLecture").objectReferenceValue = copie.transform.Find("BoutonLecture/Libelle").GetComponent<TMP_Text>();
            sr.FindProperty("boutonSurface").objectReferenceValue = copie.transform.Find("BoutonSurface").GetComponent<UnityEngine.UI.Button>();
            sr.FindProperty("boutonCoupe").objectReferenceValue = copie.transform.Find("BoutonCoupe").GetComponent<UnityEngine.UI.Button>();
            sr.FindProperty("boutonRecommencer").objectReferenceValue = copie.transform.Find("BoutonRecommencer").GetComponent<UnityEngine.UI.Button>();
            sr.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Comparaison de deux instants
        /// <summary>
        /// Démonstration « arrêter à deux instants » : bouton Mémoriser sur les deux consoles, contour bleu
        /// de l'instant A sur la maquette et sur la coupe de terrain, comparaison chiffrée sur les consoles.
        /// </summary>
        static void ConstruireComparaison()
        {
            var panneau = Object.FindAnyObjectByType<PanneauProgression>();
            var coupe = Object.FindAnyObjectByType<CoupeDeformation>();
            var ancien = panneau.GetComponent<ComparaisonInstants>();
            if (ancien != null) Object.DestroyImmediate(ancien);
            var relais = GameObject.Find("Expedition/PosteTerrain/Console_Terrain").transform;
            // La console relais est une copie de la console principale : elle ne garde pas son propre comparateur.
            foreach (var c in relais.GetComponents<ComparaisonInstants>()) Object.DestroyImmediate(c);
            var terrain = GameObject.Find("Expedition/PosteTerrain/Coupe_Terrain").transform;
            Color bleu = new Color(0.45f, 0.88f, 1f);

            var vieille = coupe.transform.Find("Etiquette_InstantA");
            if (vieille != null) Object.DestroyImmediate(vieille.gameObject);
            var etiqMaquette = Texte(coupe.transform, "Etiquette_InstantA", "A", coupe.transform.position, coupe.transform.rotation, 0.22f, new Vector2(0.4f, 0.06f), bleu);
            etiqMaquette.rectTransform.sizeDelta = new Vector2(0.22f, 0.055f);
            etiqMaquette.fontSize = 0.36f;
            var fondA = Boite(etiqMaquette.transform, "FondA", etiqMaquette.transform.position,
                new Vector3(0.215f,0.064f,0.004f), AssetDatabase.LoadAssetAtPath<Material>(DossierMat + "/M_Cartouche.mat"));
            fondA.localPosition = new Vector3(0,0,0.005f);
            GameObjectUtility.SetStaticEditorFlags(fondA.gameObject, 0);
            fondA.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            etiqMaquette.transform.localPosition = new Vector3(-0.05f, 0.312f, -0.285f);
            var etiqTerrain = Texte(terrain, "Etiquette_InstantA", "A", terrain.position, terrain.rotation, 2.2f, new Vector2(8f, 1f), bleu);
            etiqMaquette.gameObject.SetActive(false);
            etiqTerrain.gameObject.SetActive(false);

            var comp = panneau.gameObject.AddComponent<ComparaisonInstants>();
            var so = new SerializedObject(comp);
            so.FindProperty("coupe").objectReferenceValue = coupe;
            so.FindProperty("panneau").objectReferenceValue = panneau;
            so.FindProperty("epaisseurReelleKm").floatValue = 35f;
            so.FindProperty("materiauContour").objectReferenceValue = SansOmbre("BleuInstantA", new Color(0.11f,0.76f,1f));
            var pc = so.FindProperty("cibles");
            pc.arraySize = 2;
            void Cible(int i, Transform repere, Vector2 echelle, float z, float largeur, TMP_Text etiquette)
            {
                var e = pc.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("repere").objectReferenceValue = repere;
                e.FindPropertyRelative("echelle").vector2Value = echelle;
                e.FindPropertyRelative("z").floatValue = z;
                e.FindPropertyRelative("largeur").floatValue = largeur;
                e.FindPropertyRelative("etiquette").objectReferenceValue = etiquette;
                e.FindPropertyRelative("etiquetteFixe").boolValue = i == 0;
            }
            Cible(0, coupe.transform, Vector2.one, -0.255f, 0.004f, etiqMaquette);   // maquette : face avant en z = −0,25
            Cible(1, terrain, new Vector2(20f, 25f), -0.012f, 0.05f, etiqTerrain);     // coupe de terrain : face en z = 0
            void Tableau(string nom, params Object[] valeurs)
            {
                var t = so.FindProperty(nom);
                t.arraySize = valeurs.Length;
                for (int i = 0; i < valeurs.Length; i++) t.GetArrayElementAtIndex(i).objectReferenceValue = valeurs[i];
            }
            Tableau("boutons", panneau.transform.Find("BoutonMemoriser").GetComponent<UnityEngine.UI.Button>(),
                relais.Find("BoutonMemoriser").GetComponent<UnityEngine.UI.Button>());
            Tableau("libelles", panneau.transform.Find("BoutonMemoriser/Libelle").GetComponent<TMP_Text>(),
                relais.Find("BoutonMemoriser/Libelle").GetComponent<TMP_Text>());
            Tableau("textes", panneau.transform.Find("Consigne").GetComponent<TMP_Text>(),
                relais.Find("Consigne").GetComponent<TMP_Text>());
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Options de confort (station)
        /// Canvas monde (fond ardoise) pointable au rayon et touchable du doigt.
        static GameObject PanneauMonde(Transform p, string nom, Vector2 taille, Camera cam)
        {
            var go = new GameObject(nom, typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.GraphicRaycaster), typeof(UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster));
            go.transform.SetParent(p, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.GetComponent<Canvas>().worldCamera = cam;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = taille;
            rt.localScale = Vector3.one * 0.0015f;
            var fond = new GameObject("Fond", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            fond.transform.SetParent(go.transform, false);
            Etirer((RectTransform)fond.transform);
            fond.GetComponent<UnityEngine.UI.Image>().color = new Color(0.10f, 0.12f, 0.16f, 1f);
            fond.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            return go;
        }

        // ---------------------------------------------------------------- Son
        const string DossierAudio = "Assets/_Project/Audio";

        /// <summary>
        /// Vent d'altitude (2D, discret) et grondement de collision spatialisé près des deux coupes,
        /// dont le volume suit la vitesse de progression. Sons synthétisés ici : aucun fichier externe.
        /// </summary>
        static void ConstruireAudio(Transform racine)
        {
            Dossier(DossierAudio);
            var vent = SonSynthetise("Vent_Altitude", 8f, (t, bruit) =>
                bruit * (0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / 8f) * Mathf.Sin(2f * Mathf.PI * t / 4f)));
            var grondement = SonSynthetise("Grondement_Collision", 4f, (t, bruit) =>
                0.6f * bruit + 0.4f * Mathf.Sin(2f * Mathf.PI * 42f * t) * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * t)));

            var goVent = new GameObject("Ambiance_Vent", typeof(AudioSource));
            goVent.transform.SetParent(racine, false);
            var sv = goVent.GetComponent<AudioSource>();
            sv.clip = vent; sv.loop = true; sv.playOnAwake = true; sv.volume = 0.22f; sv.spatialBlend = 0f;

            var coupe = Object.FindAnyObjectByType<CoupeDeformation>();
            Grondement(racine, "Grondement_Belvedere", coupe.transform.position, grondement, coupe);
            Grondement(racine, "Grondement_Terrain", new Vector3(TerrainX, Plateau - 4f, FaceTerrainZ), grondement, coupe);
        }

        static void Grondement(Transform p, string nom, Vector3 pos, AudioClip clip, CoupeDeformation coupe)
        {
            var go = new GameObject(nom, typeof(AudioSource));
            go.transform.SetParent(p, false);
            go.transform.position = pos;
            var s = go.GetComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.playOnAwake = false;
            s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 2f; s.maxDistance = 45f;
            var a = go.AddComponent<AmbianceCollision>();
            var so = new SerializedObject(a);
            so.FindProperty("coupe").objectReferenceValue = coupe;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// Écrit un WAV mono 16 bits (22 050 Hz) bouclable si absent : bruit filtré passe-bas mis en forme par f(t, bruit).
        static AudioClip SonSynthetise(string nom, float duree, System.Func<float, float, float> forme)
        {
            string chemin = DossierAudio + "/" + nom + ".wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(chemin);
            if (clip != null) return clip;

            const int frequence = 22050;
            int n = Mathf.RoundToInt(duree * frequence), fondu = frequence / 2;
            var brut = new float[n + fondu];
            var rnd = new System.Random(nom.Length * 31);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < brut.Length; i++)
            {
                float blanc = (float)rnd.NextDouble() * 2f - 1f;
                lp1 += 0.05f * (blanc - lp1);
                lp2 += 0.05f * (lp1 - lp2);             // passe-bas d'ordre 2 : souffle grave
                brut[i] = forme((float)i / frequence % duree, lp2 * 6f);
            }
            // Boucle sans clic : la fin se fond dans le début.
            for (int i = 0; i < fondu; i++)
            {
                float a = (float)i / fondu;
                brut[i] = brut[i] * a + brut[n + i] * (1f - a);
            }
            float max = 1e-4f;
            for (int i = 0; i < n; i++) max = Mathf.Max(max, Mathf.Abs(brut[i]));

            using (var f = new System.IO.FileStream(chemin, System.IO.FileMode.Create))
            using (var w = new System.IO.BinaryWriter(f))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(frequence); w.Write(frequence * 2); w.Write((short)2); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
                for (int i = 0; i < n; i++) w.Write((short)(brut[i] / max * 0.85f * short.MaxValue));
            }
            AssetDatabase.ImportAsset(chemin);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(chemin);
        }

        // ---------------------------------------------------------------- Vignette de confort
        const string PrefabVignette = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/TunnelingVignette/TunnelingVignette.prefab";

        /// Vignette XRI sous la caméra : rétrécit le champ de vision pendant la marche et la rotation douce.
        static GameObject ConstruireVignette()
        {
            var origine = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            var cam = origine.Camera.transform;
            var ancienne = cam.Find("TunnelingVignette");
            if (ancienne != null) Object.DestroyImmediate(ancienne.gameObject);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabVignette), cam);
            go.name = "TunnelingVignette";
            var ctrl = go.GetComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort.TunnelingVignetteController>();
            ctrl.locomotionVignetteProviders.Clear();
            foreach (var fournisseur in new UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider[]
                     { origine.GetComponentInChildren<DynamicMoveProvider>(true),
                       origine.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.ContinuousTurnProvider>(true) })
                ctrl.locomotionVignetteProviders.Add(new UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort.LocomotionVignetteProvider
                    { locomotionProvider = fournisseur, enabled = true });
            EditorUtility.SetDirty(ctrl);
            return go;
        }

        static void ConstruireConfort(Transform station, GameObject vignette)
        {
            var origine = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            ControllerInputActionManager droite = null;
            foreach (var c in origine.GetComponentsInChildren<ControllerInputActionManager>(true))
                if (c.name.StartsWith("Right")) droite = c;
            var marche = origine.GetComponentInChildren<DynamicMoveProvider>(true);

            var go = new GameObject("Panneau_Confort", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.GraphicRaycaster), typeof(UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster));
            go.transform.SetParent(station, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.GetComponent<Canvas>().worldCamera = origine.Camera;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(700f, 600f);
            rt.localScale = Vector3.one * 0.0015f;
            rt.SetPositionAndRotation(new Vector3(-2.9f, 1.4f, -8.6f), Quaternion.Euler(0f, -60f, 0f));
            var fond = new GameObject("Fond", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            fond.transform.SetParent(go.transform, false);
            Etirer((RectTransform)fond.transform);
            fond.GetComponent<UnityEngine.UI.Image>().color = new Color(0.10f, 0.12f, 0.16f, 1f);
            fond.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            TexteUI(go.transform, "Titre", "<b>Confort</b>  ·  Gâchette ou toucher", new Vector2(0f, 250f), new Vector2(660f, 70f), 30f);
            var rot = BoutonUI(go.transform, "BoutonRotation", new Vector2(0f, 150f), out TMP_Text libRot);
            var vit = BoutonUI(go.transform, "BoutonVitesse", new Vector2(0f, 40f), out TMP_Text libVit);
            var vig = BoutonUI(go.transform, "BoutonVignette", new Vector2(0f, -70f), out TMP_Text libVig);
            var son = BoutonUI(go.transform, "BoutonSon", new Vector2(0f, -180f), out TMP_Text libSon);
            libVig.text = "Vignette : active";
            libSon.text = "Son : fort";

            var opt = go.AddComponent<OptionsConfort>();
            var so = new SerializedObject(opt);
            so.FindProperty("mainDroite").objectReferenceValue = droite;
            so.FindProperty("marche").objectReferenceValue = marche;
            so.FindProperty("boutonRotation").objectReferenceValue = rot;
            so.FindProperty("libelleRotation").objectReferenceValue = libRot;
            so.FindProperty("boutonVitesse").objectReferenceValue = vit;
            so.FindProperty("libelleVitesse").objectReferenceValue = libVit;
            so.FindProperty("vignette").objectReferenceValue = vignette;
            so.FindProperty("boutonVignette").objectReferenceValue = vig;
            so.FindProperty("libelleVignette").objectReferenceValue = libVig;
            so.FindProperty("boutonSon").objectReferenceValue = son;
            so.FindProperty("libelleSon").objectReferenceValue = libSon;
            so.ApplyModifiedPropertiesWithoutUndo();
            libRot.text = "Rotation : douce";
            libVit.text = "Vitesse : normale";
        }

        static UnityEngine.UI.Button BoutonUI(Transform p, string nom, Vector2 pos, out TMP_Text libelle)
        {
            var go = new GameObject(nom, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            go.transform.SetParent(p, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(560f, 100f);
            rt.anchoredPosition = pos;
            go.GetComponent<UnityEngine.UI.Image>().color = new Color(0.30f, 0.33f, 0.38f, 1f);
            var b = go.GetComponent<UnityEngine.UI.Button>();
            var cb = b.colors;
            cb.highlightedColor = new Color(0.96f, 0.82f, 0.47f, 1f);
            cb.pressedColor = new Color(0.75f, 0.62f, 0.35f, 1f);
            b.colors = cb;
            libelle = TexteUI(go.transform, "Libelle", "", Vector2.zero, new Vector2(540f, 90f), 40f);
            return b;
        }

        static TMP_Text TexteUI(Transform p, string nom, string texte, Vector2 pos, Vector2 taille, float police)
        {
            var go = new GameObject(nom, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(p, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = taille;
            rt.anchoredPosition = pos;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.font = _police;
            t.text = texte;
            t.fontSize = police;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        // ---------------------------------------------------------------- Outils de géologue (manettes)
        /// <summary>
        /// Tablette sur la manette gauche, visée par la manette droite (outils inspirés de
        /// StructuralQueryToolkit) : altimètre, profil topographique, boussole direction / pendage.
        /// </summary>
        static void ConstruireOutils(Transform racine)
        {
            var origine = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            var gauche = origine.transform.Find("Camera Offset/Left Controller");
            var droite = origine.transform.Find("Camera Offset/Right Controller");
            var ancienne = gauche.Find("Tablette_Geologue");
            if (ancienne != null) Object.DestroyImmediate(ancienne.gameObject);

            // Racine (composant) + écran rangé au démarrage : la vue reste dégagée, bouton X pour l'afficher.
            var go = new GameObject("Tablette_Geologue");
            go.transform.SetParent(gauche, false);
            go.transform.localPosition = new Vector3(0f, 0.05f, 0.05f);
            go.transform.localRotation = Quaternion.Euler(40f, 0f, 0f);
            var ecran = PanneauMonde(go.transform, "Ecran", new Vector2(200f, 130f), origine.Camera);
            ((RectTransform)ecran.transform).localScale = Vector3.one * 0.0008f;   // 16 × 10 cm
            var titre = TexteUI(ecran.transform, "Titre", "Altimètre", new Vector2(0f, 50f), new Vector2(190f, 24f), 15f);
            var mesure = TexteUI(ecran.transform, "Mesure", "", new Vector2(0f, 8f), new Vector2(190f, 60f), 13f);
            TexteUI(ecran.transform, "Aide", "X : ranger · B : outil · gâchette : mesurer", new Vector2(0f, -55f), new Vector2(190f, 16f), 9f);
            ecran.SetActive(false);

            Material jaune = Mat("Balise", new Color(0.95f, 0.70f, 0.30f), 0f, 0.3f, new Color(0.55f, 0.35f, 0.08f));
            var courbe = Ligne(ecran.transform, "Courbe_Profil", 0.0015f, jaune);
            var laser = Ligne(droite, "Laser_Visee", 0.003f, jaune);
            laser.useWorldSpace = true;
            laser.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f));

            var groupe = Enfant(racine, "Mesures_Geologue");
            var a = Sphere(groupe, "Marqueur_A", jaune);
            var b = Sphere(groupe, "Marqueur_B", jaune);
            var disque = Cylindre(groupe, "Plan_Mesure", Vector3.zero, Vector3.one, Mat("PlanMesure", new Color(0.30f, 0.75f, 0.95f), 0f, 0.3f, new Color(0.10f, 0.35f, 0.50f)));
            GameObjectUtility.SetStaticEditorFlags(disque.gameObject, 0); // déplacé à chaque mesure
            disque.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            disque.gameObject.SetActive(false);

            var outils = go.AddComponent<OutilsGeologue>();
            var so = new SerializedObject(outils);
            so.FindProperty("grilleRelief").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(FichierRelief);
            so.FindProperty("altitudeY0").floatValue = AltitudeY0;
            so.FindProperty("vivant").objectReferenceValue = Object.FindAnyObjectByType<ReliefVivant>();
            so.FindProperty("ecran").objectReferenceValue = ecran;
            var ps = so.FindProperty("sommets");
            ps.arraySize = _sommets.Length;
            for (int i = 0; i < _sommets.Length; i++)
            {
                var e = ps.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("nom").stringValue = _sommets[i].nom;
                e.FindPropertyRelative("position").vector3Value = _sommets[i].position;
                e.FindPropertyRelative("altitude").intValue = _sommets[i].altitude;
            }
            so.FindProperty("viseur").objectReferenceValue = droite;
            so.FindProperty("tete").objectReferenceValue = origine.Camera.transform;
            so.FindProperty("couches").intValue = Physics.DefaultRaycastLayers & ~(1 << 2);
            so.FindProperty("titre").objectReferenceValue = titre;
            so.FindProperty("mesure").objectReferenceValue = mesure;
            so.FindProperty("laser").objectReferenceValue = laser;
            so.FindProperty("courbe").objectReferenceValue = courbe;
            so.FindProperty("tailleCourbe").vector2Value = new Vector2(170f, 34f);
            so.FindProperty("origineCourbe").vector3Value = new Vector3(-85f, -44f, -1f);
            so.FindProperty("marqueurA").objectReferenceValue = a;
            so.FindProperty("marqueurB").objectReferenceValue = b;
            so.FindProperty("disque").objectReferenceValue = disque;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static LineRenderer Ligne(Transform p, string nom, float largeur, Material mat)
        {
            var ancienne = p.Find(nom);
            if (ancienne != null) Object.DestroyImmediate(ancienne.gameObject);
            var go = new GameObject(nom, typeof(LineRenderer));
            go.transform.SetParent(p, false);
            var l = go.GetComponent<LineRenderer>();
            l.useWorldSpace = false;
            l.positionCount = 0;
            l.widthMultiplier = largeur;
            l.sharedMaterial = mat;
            l.shadowCastingMode = ShadowCastingMode.Off;
            l.receiveShadows = false;
            return l;
        }

        static Transform Sphere(Transform p, string nom, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = nom;
            go.transform.SetParent(p, false);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            go.SetActive(false);
            return go.transform;
        }

        static void Etirer(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        // ---------------------------------------------------------------- Aides du parcours
        /// <summary>Mur invisible entre a et b (au niveau du sol de a) : bloque le corps sans arrêter les rayons d'outils.</summary>
        static void Barriere(Transform p, Vector3 a, Vector3 b, float hauteur = 2.2f, float epaisseur = 0.2f)
        {
            var go = new GameObject("Barriere") { layer = 2 }; // Ignore Raycast : la visée des outils passe au travers
            go.transform.SetParent(p, false);
            Vector3 d = b - a;
            go.transform.position = (a + b) * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(new Vector3(d.x, 0f, d.z).normalized, Vector3.up)
                * Quaternion.Euler(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, 0f, 0f);
            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(epaisseur, hauteur, d.magnitude);
            col.center = new Vector3(0f, hauteur * 0.5f, 0f);
        }

        /// <summary>Garde-corps visible (main courante + montants solides) doublé d'une barrière invisible.</summary>
        static void GardeCorps(Transform p, Vector3 a, Vector3 b)
        {
            Material metal = Mat("Metal", Color.gray);
            Vector3 d = b - a;
            float l = d.magnitude;
            var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            Boite(p, "MainCourante", (a + b) * 0.5f + Vector3.up * 1.05f, new Vector3(0.06f, 0.06f, l), metal, true).rotation = rot;
            int n = Mathf.Max(1, Mathf.RoundToInt(l / 2f));
            for (int i = 0; i <= n; i++)
                Boite(p, "Montant", Vector3.Lerp(a, b, (float)i / n) + Vector3.up * 0.52f, new Vector3(0.05f, 1.05f, 0.05f), metal, true);
            Barriere(p, a, b);
        }

        static void ConstruireCollisionCorps(Transform racine)
        {
            var origine = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            var ascenseur = racine.Find("PosteTerrain/Ascenseur")?.GetComponent<AscenseurGeologique>();
            var cabine = racine.Find("PosteTerrain/Ascenseur/Cabine");
            var collision = racine.gameObject.AddComponent<CollisionCorpsVR>();
            var so = new SerializedObject(collision);
            so.FindProperty("origine").objectReferenceValue = origine;
            so.FindProperty("ascenseur").objectReferenceValue = ascenseur;
            so.FindProperty("cabine").objectReferenceValue = cabine;
            so.FindProperty("couches").intValue = (1 << 0) | (1 << 2); // Default + Ignore Raycast (barrières invisibles)
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Rampe praticable (collider) dont la surface relie exactement a à b.</summary>
        static void Rampe(Transform p, string nom, Vector3 a, Vector3 b, float largeur, Material mat)
        {
            Vector3 d = b - a;
            var rot = Quaternion.LookRotation(d.normalized, Vector3.up);
            var t = Boite(p, nom, (a + b) * 0.5f - rot * Vector3.up * 0.1f, new Vector3(largeur, 0.2f, d.magnitude + 0.3f), mat, true);
            t.rotation = rot;
        }

        /// <summary>Bloc de plateau : sol praticable (collider) et falaise jusqu'au manteau.</summary>
        static void PaveSol(Transform p, string nom, float x0, float x1, float z0, float z1, float haut, float cy, float h, Material mat)
        {
            Boite(p, nom, new Vector3((x0 + x1) * 0.5f, cy, (z0 + z1) * 0.5f), new Vector3(x1 - x0, h, z1 - z0), mat, true);
        }

        /// <summary>Bande de chemin ocre (visuelle) posée sur le sol.</summary>
        static void Bande(Transform p, Vector3 a, Vector3 b, Material mat)
        {
            Vector3 d = b - a;
            var t = Boite(p, "Chemin", (a + b) * 0.5f + Vector3.up * 0.012f, new Vector3(1.2f, 0.02f, d.magnitude + 1.2f), mat);
            t.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }

        // ---------------------------------------------------------------- Lumière rasante, ciel, brume
        static void Eclairage()
        {
            var soleil = GameObject.Find("Directional Light").GetComponent<Light>();
            soleil.transform.rotation = Quaternion.Euler(34f, 58f, 0f); // début d'après-midi, soleil derrière à gauche
            soleil.color = new Color(1f, 0.95f, 0.88f);
            soleil.intensity = 1.6f;
            soleil.shadows = LightShadows.None;
            RenderSettings.sun = soleil;

            string cheminCiel = DossierMat + "/M_Ciel_Himalaya.mat";
            var ciel = AssetDatabase.LoadAssetAtPath<Material>(cheminCiel);
            if (ciel == null)
            {
                ciel = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(ciel, cheminCiel);
            }
            ciel.SetFloat("_SunSize", 0.035f);
            ciel.SetFloat("_AtmosphereThickness", 0.75f);
            ciel.SetColor("_SkyTint", new Color(0.45f, 0.55f, 0.72f));
            ciel.SetColor("_GroundColor", new Color(0.33f, 0.33f, 0.36f));
            ciel.SetFloat("_Exposure", 1.15f);
            EditorUtility.SetDirty(ciel);
            RenderSettings.skybox = ciel;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.44f, 0.52f, 0.64f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.45f, 0.46f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.17f, 0.16f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.70f, 0.76f, 0.85f);
            RenderSettings.fogStartDistance = 2500f;
            RenderSettings.fogEndDistance = 69000f;
        }

        // ---------------------------------------------------------------- Utilitaires
        static Material Mat(string nom, Color couleur, float metal = 0f, float lisse = 0.15f, Color? emission = null)
        {
            if (_mats.TryGetValue(nom, out var dejaVu)) return dejaVu;
            string chemin = DossierMat + "/M_" + nom + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, chemin);
            }
            m.enableInstancing = true;
            if (m.shader.name == "Expedition/ReliefAltitude")
                m.shader = Shader.Find("Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", couleur);
            m.SetFloat("_Metallic", metal);
            m.SetFloat("_Smoothness", lisse);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(m);
            _mats[nom] = m;
            return m;
        }

        /// <summary>Verre URP transparent (un seul matériau, réutilisé).</summary>
        static Material Verre()
        {
            var m = Mat("Verre", new Color(0.70f, 0.84f, 0.95f, 0.10f), 0f, 0.6f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        static Transform Boite(Transform p, string nom, Vector3 centre, Vector3 taille, Material mat, bool collider = false)
            => Primitive(PrimitiveType.Cube, p, nom, centre, taille, mat, collider);

        const string DossierModeles = "Assets/_Project/Models/Expedition";

        /// Modèle Blender (Assets/_Project/Models/Expedition/<fichier>.fbx) teinté par un matériau de la palette.
        static Transform Modele(Transform p, string nom, string fichier, Vector3 pos, Quaternion rot, Vector3 echelle, Material mat)
        {
            Mesh mesh = null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(DossierModeles + "/" + fichier + ".fbx"))
                if (a is Mesh m) { mesh = m; break; }
            var mf = MeshEnfant(p, nom, mat);
            mf.sharedMesh = mesh;
            mf.transform.SetPositionAndRotation(pos, rot);
            mf.transform.localScale = echelle;
            GameObjectUtility.SetStaticEditorFlags(mf.gameObject, StaticEditorFlags.BatchingStatic);
            return mf.transform;
        }

        /// <summary>
        /// Bloc aux arêtes biseautées (ProBuilder) à la taille exacte : le biseau accroche la lumière
        /// rasante. Le maillage est enregistré une fois par taille puis réutilisé ; aucun ProBuilder à l'exécution.
        /// </summary>
        static Transform BoiteBiseautee(Transform p, string nom, Vector3 centre, Vector3 taille, Material mat, float biseau = 0.03f, bool collider = false)
        {
            string chemin = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0}/PB_{1:0.###}x{2:0.###}x{3:0.###}.asset", DossierMesh, taille.x, taille.y, taille.z);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (mesh == null)
            {
                var pb = UnityEngine.ProBuilder.ShapeGenerator.GenerateCube(UnityEngine.ProBuilder.PivotLocation.Center, taille);
                var aretes = new List<UnityEngine.ProBuilder.Edge>();
                foreach (var f in pb.faces) aretes.AddRange(f.edges);
                float b = Mathf.Min(biseau, 0.45f * Mathf.Min(taille.x, Mathf.Min(taille.y, taille.z)));
                UnityEngine.ProBuilder.MeshOperations.Bevel.BevelEdges(pb, aretes, b);
                pb.ToMesh();
                pb.Refresh();
                mesh = Object.Instantiate(pb.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(pb.gameObject);
                AssetDatabase.CreateAsset(mesh, chemin);
            }
            var mf = MeshEnfant(p, nom, mat);
            mf.sharedMesh = mesh;
            mf.transform.position = centre;
            if (collider) mf.gameObject.AddComponent<BoxCollider>().size = taille;
            GameObjectUtility.SetStaticEditorFlags(mf.gameObject, StaticEditorFlags.BatchingStatic);
            return mf.transform;
        }

        static Transform Cylindre(Transform p, string nom, Vector3 centre, Vector3 taille, Material mat)
            => Primitive(PrimitiveType.Cylinder, p, nom, centre, taille, mat, false);

        static Transform Primitive(PrimitiveType type, Transform p, string nom, Vector3 centre, Vector3 taille, Material mat, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = nom;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(p, false);
            go.transform.position = centre;
            go.transform.localScale = taille;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!collider) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return go.transform;
        }

        static TextMeshPro Texte(Transform p, string nom, string texte, Vector3 pos, Quaternion rot, float taille, Vector2 cadre, Color couleur)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(p, false);
            var t = go.AddComponent<TextMeshPro>();
            t.font = _police;
            t.text = texte;
            t.fontSize = taille;
            t.color = couleur;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = cadre;
            go.transform.SetPositionAndRotation(pos, rot);
            return t;
        }

        static MeshFilter MeshEnfant(Transform p, string nom, Material mat)
        {
            var go = new GameObject(nom, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(p, false);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.GetComponent<MeshFilter>();
        }

        static Transform Enfant(Transform p, string nom)
        {
            var t = new GameObject(nom).transform;
            t.SetParent(p, false);
            return t;
        }

        static void EnregistrerMesh(Mesh m)
        {
            string chemin = DossierMesh + "/" + m.name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(chemin) != null) AssetDatabase.DeleteAsset(chemin);
            AssetDatabase.CreateAsset(m, chemin);
        }

        static void Dossier(string chemin)
        {
            if (AssetDatabase.IsValidFolder(chemin)) return;
            int i = chemin.LastIndexOf('/');
            Dossier(chemin.Substring(0, i));
            AssetDatabase.CreateFolder(chemin.Substring(0, i), chemin.Substring(i + 1));
        }
    }
}
