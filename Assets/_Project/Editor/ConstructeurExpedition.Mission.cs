using CollisionPlaques.Interaction;
using CollisionPlaques.View;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CollisionPlaques.EditorOutils
{
    public static partial class ConstructeurExpedition
    {
        // Une mission et deux vues. La seconde accompagne la cabine sans toucher à ses commandes.
        static void ConstruireMission(Transform p)
        {
            var principal = Object.FindAnyObjectByType<PanneauProgression>();
            var ascenseur = p.Find("Ascenseur").GetComponent<AscenseurGeologique>();
            var commande = p.gameObject.AddComponent<CommandeMission>();
            Lier(commande, ("principal", principal), ("coupe", Object.FindAnyObjectByType<CoupeDeformation>()),
                ("comparaison", principal.GetComponent<ComparaisonInstants>()), ("ascenseur", ascenseur));

            var camera = Object.FindAnyObjectByType<XROrigin>().Camera;
            var modele = principal.GetComponentInChildren<Slider>(true);
            var taille = new Vector2(1000f, 670f);
            var poste = PanneauMonde(p, "Mission", taille, camera);
            var angle = Quaternion.Euler(0, 28, 0);
            var centre = new Vector3(TerrainX + 2.7f, Plateau + 1.39f, 11.3f);
            poste.transform.SetPositionAndRotation(centre, angle);
            poste.transform.localScale = Vector3.one * 0.00142f;
            var ardoise = Mat("ArdoiseFoncee", Color.gray);
            Boite(p, "Cadre_Mission", centre + poste.transform.forward * 0.027f,
                new Vector3(1.46f, 0.99f, 0.048f), ardoise, true).rotation = angle;
            Boite(p, "Pied_Mission", new Vector3(centre.x, Plateau + 0.46f, centre.z + 0.04f),
                new Vector3(0.14f, 0.92f, 0.12f), ardoise, true).rotation = angle;
            HabillerMission(poste, commande, ascenseur, modele, false);

            var cabine = ascenseur.transform.Find("Cabine");
            var guide = PanneauMonde(cabine, "Guide_Mission", taille, camera);
            guide.transform.localScale = Vector3.one * 0.00069f;
            guide.transform.SetLocalPositionAndRotation(new Vector3(0.52f, 1.27f, 0.5f),
                Quaternion.Euler(15, 46, 0));
            HabillerMission(guide, commande, ascenseur, modele, true);
            guide.SetActive(false);
        }

        static void HabillerMission(GameObject panneau, CommandeMission commande,
            AscenseurGeologique ascenseur, Slider modele, bool enCabine)
        {
            var racine = panneau.transform;
            Color32 nuit = new Color32(16, 34, 47, 255), ocre = new Color32(255, 202, 110, 255),
                bleu = new Color32(117, 224, 248, 255), gris = new Color32(191, 213, 221, 255),
                acier = new Color32(48, 77, 92, 255);
            racine.Find("Fond").GetComponent<Image>().color = nuit;
            RectTransform Groupe(string nom)
            {
                var rt = new GameObject(nom, typeof(RectTransform)).GetComponent<RectTransform>();
                rt.SetParent(racine, false);
                Etirer(rt);
                return rt;
            }
            RectTransform Trait(Transform parent, string nom, float x, float y, float l, float h, Color couleur)
            {
                var image = new GameObject(nom, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(parent, false);
                image.raycastTarget = false;
                image.color = couleur;
                image.rectTransform.anchoredPosition = new Vector2(x, y);
                image.rectTransform.sizeDelta = new Vector2(l, h);
                return image.rectTransform;
            }

            Trait(racine, "Liseré", 0, 331, 1000, 8, ocre);
            var etape = TexteUI(racine, "Etape", "MISSION DE TERRAIN", new Vector2(0, 283),
                new Vector2(930, 44), 26);
            etape.color = ocre;
            etape.characterSpacing = 6f;
            TexteUI(racine, "Titre", "<b>Les cinq montagnes invisibles</b>", new Vector2(0, 225),
                new Vector2(955, 68), 46);
            Trait(racine, "Filet", 0, 180, 916, 3, acier);
            var consigne = TexteUI(racine, "Consigne", "Jusqu’où la montagne plonge-t-elle sous la base initiale de la croûte ?",
                new Vector2(0, 112), new Vector2(915, 125), 34);

            // Deux profils stylisés séparés par la base initiale. La réponse reste masquée.
            var accueil = Groupe("Profil");
            void Profil(Color couleur, params Vector2[] points)
            {
                for (int i = 1; i < points.Length; i++)
                {
                    Vector2 d = points[i] - points[i - 1], pos = (points[i] + points[i - 1]) * 0.5f;
                    Trait(accueil, "Contour", pos.x, pos.y, d.magnitude + 2, 6, couleur)
                        .localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                }
            }
            Profil(ocre, new Vector2(-280,-42), new Vector2(-213,-34), new Vector2(-147,10),
                new Vector2(-95,-13), new Vector2(-24,40), new Vector2(41,-18), new Vector2(90,11),
                new Vector2(165,-26), new Vector2(245,-41), new Vector2(281,-42));
            Trait(accueil, "Base", 0, -65, 562, 3, acier);
            Profil(bleu, new Vector2(-281,-65), new Vector2(-190,-70), new Vector2(-113,-104), new Vector2(-56,-146));
            Profil(bleu, new Vector2(281,-65), new Vector2(190,-70), new Vector2(113,-104), new Vector2(56,-146));
            TexteUI(accueil, "Inconnue", "<b>?</b>", new Vector2(0, -119), new Vector2(90, 90), 66).color = bleu;
            TexteUI(accueil, "Relief", "Relief", new Vector2(-370, -23), new Vector2(175, 54), 32).color = ocre;
            TexteUI(accueil, "Racine", "Racine", new Vector2(370, -104), new Vector2(175, 54), 32).color = bleu;

            var prediction = Groupe("Prediction");
            var estimation = TexteUI(prediction, "Estimation", "", new Vector2(0, 4), new Vector2(900, 76), 52);
            estimation.color = bleu;
            var curseur = Object.Instantiate(modele, prediction, false);
            curseur.name = "RacineKm";
            var rt = (RectTransform)curseur.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0, -81);
            rt.sizeDelta = new Vector2(835, 75);
            curseur.handleRect.sizeDelta = new Vector2(51, 6);
            TexteUI(prediction, "Minimum", "0 km", new Vector2(-404, -150), new Vector2(140, 44), 29).color = gris;
            var maximum = TexteUI(prediction, "Maximum", "", new Vector2(404, -150), new Vector2(155, 44), 29);
            maximum.color = gris;
            prediction.gameObject.SetActive(false);

            var mesures = TexteUI(racine, "Relevés", "", new Vector2(0, -55), new Vector2(915, 211), 37);
            mesures.gameObject.SetActive(false);
            var bilan = Groupe("Bilan");
            var rapport = TexteUI(bilan, "Rapport", "", new Vector2(0, 20), new Vector2(925, 49), 35);
            // Même longueur pour l'unité de relief et pour chaque segment de racine.
            Trait(bilan, "Unité", -376, -27, 138, 30, ocre);
            var segments = new RectTransform[5];
            for (int i = 0; i < segments.Length; i++)
            {
                var segment = Trait(bilan, "Segment_" + (i + 1), -277 + 146 * i, -27, 138, 30, bleu);
                segment.pivot = new Vector2(0, 0.5f);
                segment.gameObject.SetActive(false);
                segments[i] = segment;
            }
            var resultat = TexteUI(bilan, "Mesures", "", new Vector2(0, -110), new Vector2(934, 122), 31);
            bilan.gameObject.SetActive(false);

            var action = Touche(racine, "Action", "Démarrer", 0, -251, 916, 99, out var libelle, 35);
            action.image.color = ocre;
            libelle.color = nuit;
            libelle.fontStyle = FontStyles.Bold;
            libelle.rectTransform.sizeDelta = new Vector2(588, 87);
            var quitter = Touche(racine, "Quitter", "Mode libre", 311, -251, 294, 99, out _, 32);
            quitter.image.color = acier;
            quitter.gameObject.SetActive(false);

            // Le pilote de la vue cabine reste actif quand son panneau est masqué.
            var vue = (enCabine ? racine.parent.gameObject : panneau).AddComponent<TableauMission>();
            Lier(vue, ("commande", commande), ("ascenseur", ascenseur), ("guideCabine", enCabine ? panneau : null),
                ("etape", etape), ("consigne", consigne), ("accueil", accueil.gameObject),
                ("prediction", prediction.gameObject), ("estimation", estimation), ("curseur", curseur),
                ("maximum", maximum), ("mesures", mesures), ("bilan", bilan.gameObject), ("rapport", rapport),
                ("resultat", resultat), ("action", action), ("libelle", libelle), ("quitter", quitter));
            var so = new SerializedObject(vue);
            var traits = so.FindProperty("segments");
            traits.arraySize = segments.Length;
            for (int i = 0; i < segments.Length; i++) traits.GetArrayElementAtIndex(i).objectReferenceValue = segments[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
