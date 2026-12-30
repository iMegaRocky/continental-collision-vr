using CollisionPlaques.Simulation;
using CollisionPlaques.View;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CollisionPlaques.EditorOutils
{
    public static partial class ConstructeurExpedition
    {
        static void ConstruireScanner(Transform racine)
        {
            var p = Enfant(racine, "Scanner");
            var origine = new Vector3(2.35f, 1.33f, 3.64f);
            var rotation = Quaternion.Euler(0, 82, 0);
            var panneau = PanneauMonde(p, "Scanner géologique", new Vector2(1220, 840),
                Object.FindAnyObjectByType<XROrigin>().Camera);
            var ui = panneau.transform;
            ui.SetPositionAndRotation(origine, rotation);
            ui.localScale = Vector3.one * 0.00125f;
            var mat = Mat("ArdoiseFoncee", Color.gray);
            Boite(p, "Cadre", origine + ui.forward * 0.029f, new Vector3(1.56f, 1.09f, 0.05f), mat, true)
                .rotation = rotation;
            Boite(p, "Pied", new Vector3(origine.x, 0.4f, origine.z) + ui.forward * 0.04f,
                new Vector3(0.15f, 0.80f, 0.13f), mat, true).rotation = rotation;

            var nuit = new Color32(15, 33, 46, 255);
            var acier = new Color32(29, 57, 72, 255);
            var or = TraceScanner.Relief;
            var bleu = TraceScanner.Racine;
            ui.Find("Fond").GetComponent<Image>().color = nuit;
            RectTransform Fond(Transform parent, string nom, float x, float y, float w, float h, Color c)
            {
                var im = new GameObject(nom, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                im.transform.SetParent(parent, false);
                im.rectTransform.anchoredPosition = new Vector2(x, y);
                im.rectTransform.sizeDelta = new Vector2(w, h);
                im.color = c;
                im.raycastTarget = false;
                return im.rectTransform;
            }

            TraceScanner Trace(string nom, float x, float largeur)
            {
                var t = new GameObject(nom, typeof(RectTransform), typeof(CanvasRenderer), typeof(TraceScanner))
                    .GetComponent<TraceScanner>();
                t.transform.SetParent(ui, false);
                t.rectTransform.sizeDelta = new Vector2(largeur, 220);
                t.rectTransform.anchoredPosition = new Vector2(x, 150);
                t.color = acier;
                return t;
            }

            var principal = Object.FindAnyObjectByType<PanneauProgression>();
            var coupe = Object.FindAnyObjectByType<CoupeDeformation>();
            var vue = panneau.AddComponent<ScannerGeologique>();
            Fond(ui, "Liseré", 0, 416, 1220, 8, or);
            TexteUI(ui, "Titre", "<b>Scanner géologique</b>", new Vector2(-335, 367),
                new Vector2(540, 64), 45).color = or;
            TexteUI(ui, "Geste", "Touche ou vise et fais glisser le repère blanc.",
                new Vector2(248, 366), new Vector2(685, 64), 29);
            TexteUI(ui, "Coupe", "Déplace la sonde", new Vector2(-420, 303), new Vector2(320, 47), 31);
            var position = TexteUI(ui, "Position", "", new Vector2(-126, 303), new Vector2(265, 47), 30);
            TexteUI(ui, "Courbes", "Choisis un instant", new Vector2(188, 303), new Vector2(320, 47), 31);
            var progression = TexteUI(ui, "Instant", "", new Vector2(460, 303), new Vector2(265, 47), 30);
            var section = Trace("Sonde", -293, 570);
            var graphique = Trace("Évolution", 328, 494);
            TexteUI(ui, "Repère", "Eurasie     ·     <color=#6ADFF7>Base initiale</color>     ·     Inde",
                new Vector2(-293, 8), new Vector2(570, 42), 25);
            var maximum = TexteUI(ui, "Maximum", "", new Vector2(45, 260), new Vector2(68, 40), 23);
            TexteUI(ui, "Unité", "km", new Vector2(45, 150), new Vector2(68, 40), 23);
            TexteUI(ui, "Zéro", "0", new Vector2(45, 40), new Vector2(68, 40), 23);
            TexteUI(ui, "Début", "0 %", new Vector2(97, 8), new Vector2(90, 42), 24);
            TexteUI(ui, "Contact", "Contact", new Vector2(81 + 494 * coupe.ContactPourcent / 100, 8),
                new Vector2(142, 42), 24);
            TexteUI(ui, "Fin", "100 %", new Vector2(547, 8), new Vector2(105, 42), 24);

            var relief = TexteUI(ui, "Relief", "", new Vector2(-390, -45), new Vector2(360, 48), 32);
            var racineKm = TexteUI(ui, "Racine", "", new Vector2(0, -45), new Vector2(360, 48), 32);
            var epaisseur = TexteUI(ui, "Épaisseur", "", new Vector2(390, -45), new Vector2(385, 48), 32);
            relief.color = or;
            racineKm.color = bleu;
            epaisseur.color = TraceScanner.Epaisseur;
            var gauche = Touche(ui, "Gauche", "Flanc G", -490, -117, 176, 75, out _, 30);
            var centre = Touche(ui, "Centre", "Centre", -293, -117, 176, 75, out _, 30);
            var droite = Touche(ui, "Droite", "Flanc D", -96, -117, 176, 75, out _, 30);
            var lecture = Touche(ui, "Lecture", "Lecture", 170, -117, 240, 75, out var libelle, 30);
            var prelever = Touche(ui, "Carottage", "Prélever", 446, -117, 265, 75, out var action, 31);
            prelever.image.color = or;
            action.color = nuit;
            TexteUI(ui, "Plateau", "Trois dernières carottes   ·   couches supérieure et inférieure en km",
                new Vector2(-105, -206), new Vector2(952, 54), 28);
            var vider = Touche(ui, "Vider", "Vider", 490, -206, 176, 62, out _, 28);

            Lier(vue, ("principal", principal), ("coupe", coupe), ("section", section), ("graphique", graphique),
                ("position", position), ("progression", progression), ("maximum", maximum), ("relief", relief),
                ("racine", racineKm), ("epaisseur", epaisseur), ("lecture", lecture), ("libelleLecture", libelle),
                ("gauche", gauche), ("centre", centre), ("droite", droite), ("prelever", prelever), ("vider", vider));
            var so = new SerializedObject(vue);
            so.FindProperty("limiteCouches").floatValue =
                new SerializedObject(principal.GetComponent<ComparaisonInstants>()).FindProperty("limiteCouches").floatValue;
            var fiches = so.FindProperty("fiches");
            var tubes = so.FindProperty("tubes");
            fiches.arraySize = tubes.arraySize = PlateauCarottes.Capacite;
            for (int i = 0; i < PlateauCarottes.Capacite; i++)
            {
                var carte = Fond(ui, "Carotte " + (i + 1), (i - 1) * 392, -323, 372, 145, acier);
                fiches.GetArrayElementAtIndex(i).objectReferenceValue = TexteUI(carte, "Mesures",
                    "Sans prélèvement", new Vector2(23, 0), new Vector2(320, 140), 27);
                var tube = Fond(carte, "Tube", -154, 0, 32, 120, nuit);
                var inf = Fond(tube, "Inférieure", 0, 0, 0, 0, new Color32(177, 83, 71, 255));
                Etirer(inf);
                Etirer(Fond(inf, "Supérieure", 0, 0, 0, 0, new Color32(240, 173, 109, 255)));
                inf.gameObject.SetActive(false);
                tubes.GetArrayElementAtIndex(i).objectReferenceValue = inf;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
