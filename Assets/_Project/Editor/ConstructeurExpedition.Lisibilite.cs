using CollisionPlaques.View;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CollisionPlaques.EditorOutils
{
    public static partial class ConstructeurExpedition
    {
        static void CompressionQuest(TextureImporter importeur)
        {
            var android = importeur.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = importeur.maxTextureSize;
            android.format = TextureImporterFormat.ASTC_6x6;
            importeur.SetPlatformTextureSettings(android);
        }

        static Material SansOmbre(string nom, Color couleur, Texture carte = null, bool maquette = false)
        {
            string chemin = DossierMat + "/M_" + nom + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            var shader = Shader.Find(maquette ? "Expedition/CouchesMaquette" : "Universal Render Pipeline/Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, chemin);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", couleur);
            if (!maquette) mat.SetTexture("_BaseMap", carte);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void LisibiliteMaquette()
        {
            var panneau = Object.FindAnyObjectByType<PanneauProgression>();
            var so = new SerializedObject(panneau);
            so.FindProperty("attenuationSurface").floatValue = 0.76f;
            so.ApplyModifiedPropertiesWithoutUndo();
            var sable = SansOmbre("SableMaquette", new Color(0.91f,0.69f,0.39f), maquette: true);
            var brique = SansOmbre("BriqueMaquette", new Color(0.78f,0.335f,0.215f), maquette: true);
            // Préserver une marge au titre même quand la valeur atteint trois chiffres.
            var titre = panneau.transform.Find("Titre").GetComponent<TMP_Text>();
            titre.rectTransform.anchoredPosition = new Vector2(-85f,220f);
            titre.rectTransform.sizeDelta = new Vector2(590f,60f);
            titre.fontSize = 37f;
            var curseur = panneau.GetComponentInChildren<Slider>(true);
            curseur.transform.Find("Background").GetComponent<Image>().color = new Color(0.23f,0.30f,0.36f);
            curseur.fillRect.GetComponent<Image>().color = new Color(0.26f,0.69f,0.79f);
            curseur.handleRect.GetComponent<Image>().color = new Color(1f,0.76f,0.29f);
            curseur.handleRect.sizeDelta = new Vector2(34f,6f);
            var coupe = Object.FindAnyObjectByType<CoupeDeformation>();
            var coupeSO = new SerializedObject(coupe);
            coupeSO.FindProperty("segments").intValue = 64;
            coupeSO.ApplyModifiedPropertiesWithoutUndo();
            var couches = coupeSO.FindProperty("couches");
            for (int i = 0; i < couches.arraySize; i++)
            {
                var filtre = (MeshFilter)couches.GetArrayElementAtIndex(i).objectReferenceValue;
                var r = filtre.GetComponent<MeshRenderer>();
                r.sharedMaterial = filtre.name == "Couche_Superieure" ? sable : brique;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            var fond = SansOmbre("Cartouche", new Color(0.055f,0.105f,0.145f));
            void Mesure(string champ, float x, float y, float largeur, float police)
            {
                var t = (TMP_Text)so.FindProperty(champ).objectReferenceValue;
                t.transform.localPosition = new Vector3(x,y,0.815f);
                t.rectTransform.sizeDelta = new Vector2(largeur,0.073f);
                t.fontSize = police;
                t.enableAutoSizing = false;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.color = Color.white;
                var ancien = t.transform.Find("FondMesure");
                if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
                var f = Boite(t.transform,"FondMesure",t.transform.position,
                    new Vector3(largeur,0.077f,0.006f),fond);
                f.localPosition = new Vector3(0,0,0.006f);
                f.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(f.gameObject, 0);
            }
            // Laisser l'axe du relief au contour bleu et à sa légende.
            Mesure("reliefTexte",-0.49f,1.212f,0.46f,0.50f);
            Mesure("raccourcissementTexte",0.447f,1.212f,0.586f,0.435f);
            Mesure("racineTexte",0,0.645f,0.54f,0.5f);
            var legende = (TMP_Text)so.FindProperty("legende").objectReferenceValue;
            legende.fontSize = 0.59f;
            legende.transform.localPosition = new Vector3(0,1.74f,1.50f);
            GameObject.Find("Musee/Panneau_Legende").transform.localPosition = new Vector3(0,1.74f,1.52f);
        }

        // Couleur et strates précalculées une fois dans l'éditeur. Le bord inférieur clair
        // de la couche brique dessine la limite avec le manteau sur toute la coupe.
        static Material Strates(bool superieure)
        {
            const int largeur = 1024, hauteur = 512;
            string nom = superieure ? "StratesSable" : "StratesBrique";
            string chemin = "Assets/_Project/Textures/Expedition/T_" + nom + ".png";
            var texture = new Texture2D(largeur, hauteur, TextureFormat.RGB24, false);
            var pixels = new Color32[largeur*hauteur];
            Color baseRoche = superieure ? new Color(0.87f,0.65f,0.39f) : new Color(0.68f,0.295f,0.18f);
            for (int j = 0; j < hauteur; j++)
            for (int i = 0; i < largeur; i++)
            {
                float x = 8f * i / largeur;
                float y = (superieure ? 1.75f : 3.5f) * j / hauteur;
                float pli = 0.11f * Mathf.PerlinNoise(x*0.83f,y) + 0.03f * Mathf.PerlinNoise(x*3f,y*2f);
                float lit = Mathf.PerlinNoise(x*0.32f, (y+pli)*10f);
                float veine = Mathf.PerlinNoise(x*1.2f, (y+pli)*33f);
                float grain = Mathf.PerlinNoise(x*40f,y*46f);
                float f = 0.72f + 0.32f*lit + 0.13f*veine + 0.12f*grain;
                if (veine < 0.21f) f *= 0.80f;
                Color c = baseRoche * f;
                if (!superieure && j < 5) c = new Color(1f,0.825f,0.51f);
                pixels[j*largeur+i] = c;
            }
            texture.SetPixels32(pixels);
            System.IO.File.WriteAllBytes(chemin, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(chemin);
            var imp = (TextureImporter)AssetImporter.GetAtPath(chemin);
            imp.wrapModeU = TextureWrapMode.Mirror;
            imp.wrapModeV = TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.maxTextureSize = largeur;
            CompressionQuest(imp);
            imp.SaveAndReimport();
            return SansOmbre(nom,Color.white,AssetDatabase.LoadAssetAtPath<Texture2D>(chemin));
        }
    }
}
