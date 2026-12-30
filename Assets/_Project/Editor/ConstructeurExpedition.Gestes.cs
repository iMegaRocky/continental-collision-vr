using CollisionPlaques.Interaction;
using CollisionPlaques.Simulation;
using CollisionPlaques.View;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;

namespace CollisionPlaques.EditorOutils
{
    public static partial class ConstructeurExpedition
    {
        static void ConstruireGestes(Transform racine)
        {
            var musee = GameObject.Find("Musee").transform;
            var ancien = musee.Find("Convergence");
            if (ancien) Object.DestroyImmediate(ancien.gameObject);
            var rail = Enfant(musee, "Convergence");
            rail.localPosition = new Vector3(0f, 0.90f, 0.18f);
            var repos = Mat("Balise", Color.yellow);
            var saisie = SansOmbre("PriseActive", new Color(0.23f, 0.93f, 0.94f));
            var ardoise = Mat("ArdoiseFoncee", Color.gray);
            var metal = Mat("Metal", Color.gray);
            Transform Poignee(string nom, float signe)
            {
                var t = Cylindre(rail, nom, rail.position, new Vector3(0.065f, 0.06f, 0.065f), repos);
                t.localPosition = Vector3.right * (signe * ConvergenceManuelle.DemiEcartInitial);
                return t;
            }
            Boite(rail, "Glissière", rail.TransformPoint(0, -0.074f, 0), new Vector3(0.96f, 0.032f, 0.07f), metal);
            var etiquette = rail.TransformPoint(0, -0.111f, -0.025f);
            var inclinaison = rail.rotation * Quaternion.Euler(38f, 0f, 0f);
            Boite(rail, "Support", etiquette, new Vector3(0.95f, 0.066f, 0.01f), ardoise).rotation = inclinaison;
            Texte(rail, "Mode d'emploi", "Pince ou appuie sur le bouton latéral · Rapproche ou écarte",
                etiquette - inclinaison * Vector3.forward * 0.006f, inclinaison, 0.275f,
                new Vector2(0.94f, 0.06f), Color.white);

            var rig = Object.FindAnyObjectByType<XROrigin>().transform.Find("Camera Offset");
            var gauche = rig.Find("Left Controller");
            var droite = rig.Find("Right Controller");
            var pinceG = rig.Find("Left Hand/Pinch Grab Pose");
            var pinceD = rig.Find("Right Hand/Pinch Grab Pose");
            var poignees = rail.gameObject.AddComponent<PoigneesPlaques>();
            Lier(poignees, ("panneau", Object.FindAnyObjectByType<PanneauProgression>()),
                ("poigneeGauche", Poignee("Poignée gauche", -1f)), ("poigneeDroite", Poignee("Poignée droite", 1f)),
                ("pinceGauche", pinceG), ("pinceDroite", pinceD), ("manetteGauche", gauche), ("manetteDroite", droite),
                ("repos", repos), ("saisie", saisie));
            // La glissière accompagne les changements de taille et de pose du musée sur table.
            foreach (var r in rail.GetComponentsInChildren<MeshRenderer>())
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);

            // Le gestionnaire de modalités XR désactive entièrement les manettes en mode mains.
            var outils = gauche.Find("Tablette_Geologue").GetComponent<OutilsGeologue>();
            var groupe = racine.Find("Mesures_Geologue");
            outils.transform.SetParent(groupe, true);
            var laser = droite.Find("Laser_Visee").GetComponent<LineRenderer>();
            laser.transform.SetParent(groupe, true);
            laser.positionCount = 2;
            laser.enabled = false;
            Lier(outils, ("manetteGauche", gauche), ("mainGauche", pinceG),
                ("viseurMain", rig.Find("Right Hand/Aim Pose")), ("poignees", poignees),
                ("aide", outils.transform.Find("Ecran/Aide").GetComponent<TMP_Text>()));
        }
    }
}
