using CollisionPlaques.View;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;

namespace CollisionPlaques.EditorOutils
{
    public static partial class ConstructeurExpedition
    {
        static void ConstruireIsostasie(Transform racine)
        {
            var parent = racine.Find("Belvedere");
            var principal = Object.FindAnyObjectByType<PanneauProgression>();
            var go = PanneauMonde(parent, "Laboratoire_Isostasie", new Vector2(1380, 910),
                Object.FindAnyObjectByType<XROrigin>().Camera);
            var p = go.transform;
            p.SetPositionAndRotation(new Vector3(-3.29f, 1.4f, 3.27f), Quaternion.Euler(0, -90, 0));
            p.localScale = Vector3.one * 0.00132f;
            Boite(parent, "Cadre_Isostasie", p.position + p.forward * 0.035f,
                new Vector3(1.87f, 1.25f, 0.055f), Mat("ArdoiseFoncee", Color.gray), true).rotation = p.rotation;

            Color32 nuit = new Color32(16,34,47,255), or = new Color32(255,202,110,255),
                bleu = new Color32(117,224,248,255), roche = new Color32(199,118,78,255),
                manteau = new Color32(101,133,154,255);
            p.Find("Fond").GetComponent<Image>().color = nuit;

            RectTransform Bloc(string nom, float x, float y, float l, float h, Color teinte)
            {
                var image = new GameObject(nom, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(p, false);
                image.color = teinte;
                image.raycastTarget = false;
                image.rectTransform.anchoredPosition = new Vector2(x, y);
                image.rectTransform.sizeDelta = new Vector2(l, h);
                return image.rectTransform;
            }

            TMP_Text Texte(string nom, string contenu, float x, float y, float l, float h = 48, float taille = 31)
                => TexteUI(p, nom, contenu, new Vector2(x, y), new Vector2(l, h), taille);

            Bloc("Liseré", 0, 451, 1380, 8, or);
            Texte("Titre", "<b>Isostasie</b>   ·   Le modèle d’Airy", -314, 409, 700, 60, 39).color = or;
            Texte("Aide", "Toucher ou viser et presser la gâchette", 344, 409, 630, 48, 27);
            var equilibre = Touche(p, "Equilibre", "Équilibre", -498, 326, 316, 83, out _, 33);
            var densites = Touche(p, "Densites", "Densités", -166, 326, 316, 83, out _, 33);
            var collisions = Touche(p, "Collisions", "Collisions", 166, 326, 316, 83, out _, 33);
            var erosion = Touche(p, "Erosion", "Érosion", 498, 326, 316, 83, out _, 33);

            // Une même échelle pour les deux colonnes, du haut du relief au niveau de compensation.
            RectTransform Colonne(string nom, float x)
            {
                Texte("Repère_" + nom, nom, x, 235, 149, 48, 34);
                var fond = Bloc(nom, x, 52, 149, 300, nuit);
                foreach (var couche in new[] { ("Manteau", manteau), ("Racine", bleu), ("Croûte", roche), ("Relief", or) })
                {
                    var r = Bloc(couche.Item1, 0, 0, 149, 0, couche.Item2);
                    r.SetParent(fond, false);
                    r.anchorMin = r.anchorMax = new Vector2(0.5f, 0);
                    r.pivot = new Vector2(0.5f, 0);
                }
                return fond;
            }
            var a = Colonne("A", -579);
            var b = Colonne("B", -405);
            Bloc("Compensation", -492, -100, 351, 4, Color.white);
            void Legende(string nom, float y, Color teinte)
            {
                Bloc("Clé_" + nom, -282, y, 25, 25, teinte);
                Texte(nom, nom, -171, y, 169).alignment = TextAlignmentOptions.Left;
            }
            Legende("Relief", 155, or);
            Legende("Croûte", 89, roche);
            Legende("Racine", 23, bleu);
            Legende("Manteau", -43, manteau);
            Bloc("Séparation", -83, 75, 3, 350, manteau);
            var lignes = Texte("Grandeurs", "", 100, 79, 298, 366);
            lignes.alignment = TextAlignmentOptions.Left;
            var donneesA = Texte("Données_A", "", 350, 79, 202, 366);
            var donneesB = Texte("Données_B", "", 561, 79, 202, 366);
            var conseil = Texte("Observation", "", 0, -146, 1320, 62, 31);
            conseil.color = bleu;

            var valeur = Texte("Valeur", "", 0, -211, 1290, 53, 35);
            valeur.color = or;
            var moins = Touche(p, "Moins", "−", -584, -281, 144, 85, out _, 52);
            var plus = Touche(p, "Plus", "+", 584, -281, 144, 85, out _, 52);
            var curseur = Object.Instantiate(principal.GetComponentInChildren<Slider>(true), p, false);
            curseur.name = "Réglage";
            var rt = (RectTransform)curseur.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, -281);
            rt.sizeDelta = new Vector2(956, 79);
            curseur.handleRect.sizeDelta = new Vector2(55, 6);
            curseur.wholeNumbers = false;
            curseur.minValue = 0;
            curseur.maxValue = 1;
            curseur.onValueChanged = new Slider.SliderEvent();
            var option = Touche(p, "Action", "Équilibrer", -243, -385, 826, 89, out var action, 33);
            option.image.color = or;
            action.color = nuit;
            action.fontStyle = FontStyles.Bold;
            var reset = Touche(p, "Reinitialiser", "Réinitialiser", 422, -385, 468, 89, out _, 32);

            Lier(go.AddComponent<TableauIsostasie>(), ("principal", principal),
                ("coupe", Object.FindAnyObjectByType<CoupeDeformation>()), ("colonneA", a), ("colonneB", b),
                ("lignes", lignes), ("donneesA", donneesA), ("donneesB", donneesB), ("conseil", conseil),
                ("valeur", valeur), ("action", action), ("equilibre", equilibre), ("densites", densites),
                ("collisions", collisions), ("erosion", erosion), ("curseur", curseur), ("moins", moins),
                ("plus", plus), ("option", option), ("reset", reset));
        }
    }
}
