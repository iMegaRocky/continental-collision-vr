using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CollisionPlaques.EditorOutils
{
    public static partial class ConstructeurExpedition
    {
        static void Finitions(Transform racine)
        {
            var station = racine.Find("Station");
            var belvedere = racine.Find("Belvedere");
            var metal = Mat("Metal", Color.gray);
            var ardoise = Mat("ArdoiseFoncee", Color.gray);
            var or = Mat("Balise", Color.yellow);
            var bois = Mat("Lattes", new Color(0.59f,0.36f,0.20f));
            var lumiere = SansOmbre("Diffuseur", new Color(1f,0.89f,0.70f));
            var atelier = Enfant(station, "Menuiserie");
            var pont = Enfant(belvedere, "Assemblages");
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float z = -12f + 2f*i;
                    Boite(atelier,"Montant de baie",new Vector3(s*3.83f,1.70f,z),new Vector3(0.10f,1.4f,0.07f),metal);
                    Boite(atelier,"Solive",new Vector3(s*1.9f,2.90f,z),new Vector3(3.8f,0.18f,0.11f),ardoise);
                }
                Boite(atelier,"Appui de fenêtre",new Vector3(s*3.76f,1f,-10f),new Vector3(0.28f,0.06f,7.6f),bois);
                for (int i = 0; i < 5; i++)
                    Boite(atelier,"Latte",new Vector3(s*(2.85f+0.174f*i),0.52f,-11f),new Vector3(0.16f,0.05f,2.32f),bois);
                Boite(atelier,"Luminaire",new Vector3(s*1.55f,2.79f,-10f),new Vector3(0.18f,0.045f,4.7f),lumiere);
                EclairageFixe(station,new Vector3(s*1.55f,2.59f,-10f),5.3f,3.2f);
                for (int i = 0; i <= 6; i++)
                {
                    float z = 4.41f + 0.57f*i;
                    Boite(pont,"Bride",new Vector3(s*2.53f,0.012f,z),new Vector3(0.14f,0.024f,0.15f),metal);
                    Cylindre(pont,"Boulon",new Vector3(s*2.55f,0.03f,z),new Vector3(0.052f,0.009f,0.052f),ardoise);
                }
                Boite(pont,"Balise",new Vector3(s*2.64f,0.012f,6.14f),new Vector3(0.032f,0.024f,3.58f),or);
                Boite(pont,"Contrefort",new Vector3(s*3.04f,-0.93f,5.57f),new Vector3(0.19f,0.22f,3.97f),metal)
                    .rotation = Quaternion.Euler(-24,0,0);
                EclairageFixe(belvedere,new Vector3(s*3f,0.91f,6f),2.6f,1.6f);
            }
            Boite(belvedere,"Fond altimètre",new Vector3(2.2f,1.25f,7.965f),new Vector3(1.5f,0.29f,0.035f),ardoise);
            foreach (var zone in new[] { atelier, pont })
            {
                var details = zone.GetComponentsInChildren<Renderer>();
                var lod = zone.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.19f, details) });
                lod.RecalculateBounds();
            }

            // Seuls les volumes architecturaux opaques reçoivent une carte de lumière.
            foreach (var zone in new[] { station, belvedere })
            foreach (var r in zone.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.transform.parent != zone || r.GetComponent<TMPro.TMP_Text>() ||
                    r.sharedMaterial == null || r.sharedMaterial.renderQueue >= 3000 ||
                    r.bounds.size.y > 20f || r.bounds.size.sqrMagnitude < 0.5f) continue;
                var filtre = r.GetComponent<MeshFilter>();
                if (!filtre || !filtre.sharedMesh) continue;
                var mesh = filtre.sharedMesh;
                if (AssetDatabase.GetAssetPath(mesh).StartsWith(DossierMesh + "/PB_") &&
                    !mesh.HasVertexAttribute(VertexAttribute.TexCoord1))
                {
                    Unwrapping.GenerateSecondaryUVSet(mesh);
                    EditorUtility.SetDirty(mesh);
                }
                GameObjectUtility.SetStaticEditorFlags(r.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI);
                r.receiveGI = ReceiveGI.Lightmaps;
            }

            const string chemin = "Assets/Scenes/ExpeditionHimalayaVR.lighting";
            var reglages = AssetDatabase.LoadAssetAtPath<LightingSettings>(chemin);
            if (reglages == null)
            {
                reglages = new LightingSettings();
                AssetDatabase.CreateAsset(reglages, chemin);
            }
            reglages.bakedGI = true;
            reglages.lightmapResolution = 12;
            reglages.lightmapMaxSize = 1024;
            reglages.directionalityMode = LightmapsMode.NonDirectional;
            reglages.directSampleCount = 24;
            reglages.indirectSampleCount = 64;
            reglages.environmentSampleCount = 32;
            EditorUtility.SetDirty(reglages);
            Lightmapping.lightingSettings = reglages;
        }

        static void EclairageFixe(Transform p, Vector3 position, float portee, float intensite)
        {
            var t = Enfant(p, "Lumière précalculée");
            t.position = position;
            var lampe = t.gameObject.AddComponent<Light>();
            lampe.type = LightType.Point;
            lampe.lightmapBakeType = LightmapBakeType.Baked;
            lampe.range = portee;
            lampe.color = new Color(1f,0.82f,0.63f);
            lampe.intensity = intensite;
        }

        [MenuItem("Outils/Expédition Himalaya/Calculer l'éclairage")]
        public static void CalculerEclairage()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != SceneCible || SceneManager.sceneCount != 1)
                throw new System.InvalidOperationException("Ouvrir uniquement ExpeditionHimalayaVR avant le calcul.");
            if (!Lightmapping.Bake() || LightmapSettings.lightmaps.Length == 0)
                throw new System.InvalidOperationException("Le calcul de la lumière n'a généré aucune carte.");
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Outils/Expédition Himalaya/Construire la scène")]
        public static void ConstruireEtEclairer()
        {
            Construire();
            CalculerEclairage();
        }

        [MenuItem("Outils/Expédition Himalaya/Compiler l'APK Quest de développement")]
        public static void CompilerQuest()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new System.InvalidOperationException("Sélectionner Android dans les profils de compilation.");
            const string dossier = "Builds/Android/";
            System.IO.Directory.CreateDirectory(dossier);
            string fichier = dossier + "ExpeditionAscenseur_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".apk";
            var rapport = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { SceneCible },
                target = BuildTarget.Android,
                locationPathName = fichier,
                options = BuildOptions.Development
            });
            if (rapport.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.InvalidOperationException("Échec de la compilation Android. Voir la console Unity.");
            Debug.Log("[Expédition] APK de développement enregistré dans " + fichier);
        }

        static void SceneDeDemarrage()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == SceneCible);
            scenes.Insert(0,new EditorBuildSettingsScene(SceneCible,true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
