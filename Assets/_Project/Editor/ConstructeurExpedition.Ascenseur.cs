using CollisionPlaques.Interaction;
using CollisionPlaques.View;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;

namespace CollisionPlaques.EditorOutils
{
    public static partial class ConstructeurExpedition
    {
        static void Lier(Component composant, params (string champ, Object objet)[] references)
        {
            var so = new SerializedObject(composant);
            foreach (var r in references)
                so.FindProperty(r.champ).objectReferenceValue = r.objet;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Button Touche(Transform parent, string nom, string texte, float x, float y,
            float largeur, float hauteur, out TMP_Text libelle, float taille = 26f)
        {
            var bouton = BoutonUI(parent, nom, new Vector2(x, y), out libelle);
            ((RectTransform)bouton.transform).sizeDelta = new Vector2(largeur, hauteur);
            libelle.rectTransform.sizeDelta = new Vector2(largeur - 6f, hauteur - 4f);
            libelle.fontSize = taille;
            libelle.text = texte;
            bouton.image.color = new Color(0.16f, 0.29f, 0.35f);
            return bouton;
        }

        static void ConstruireAscenseur(Transform poste, GameObject vignette)
        {
            var origine = Object.FindAnyObjectByType<XROrigin>();
            var terrain = poste.Find("Coupe_Terrain").GetComponent<CretePaysage>();
            var principal = Object.FindAnyObjectByType<PanneauProgression>();
            var comparaison = principal.GetComponent<ComparaisonInstants>();
            var ensemble = Enfant(poste, "Ascenseur");
            var cabine = Enfant(ensemble, "Cabine");
            var sortie = Enfant(ensemble, "Retour_plateau");
            sortie.position = new Vector3(37.8f, Plateau, 12.1f);
            var metal = Mat("Metal", Color.gray);
            var sombre = Mat("ArdoiseFoncee", Color.gray);
            var or = Mat("Balise", Color.yellow);
            var verre = Verre();

            // La tranchée s'étend jusqu'à z = 20. La rampe et sa rambarde s'arrêtent à z = 16,35.
            // Construire à l'origine puis placer toute la cabine, sans batching des pièces mobiles.
            void Piece(string nom, Vector3 pos, Vector3 taille, Material mat, bool solide = false)
            {
                var piece = Boite(cabine, nom, pos, taille, mat, solide);
                GameObjectUtility.SetStaticEditorFlags(piece.gameObject, 0);
                var rendu = piece.GetComponent<Renderer>();
                rendu.shadowCastingMode = ShadowCastingMode.Off;
                rendu.receiveShadows = false;
            }
            Piece("Plancher vitré", new Vector3(0,-0.05f,0), new Vector3(2.2f,0.1f,2f), verre, true);
            Piece("Seuil", new Vector3(0,-0.045f,0), new Vector3(0.8f,0.09f,0.68f), sombre);
            for (int i = -1; i <= 1; i += 2)
            {
                Piece("Cadre", new Vector3(0,-0.05f,i*0.96f), new Vector3(2.22f,0.14f,0.08f), metal, true);
                Piece("Longeron", new Vector3(i*1.06f,-0.05f,0), new Vector3(0.08f,0.14f,2f), metal, true);
                Piece("Vitre", new Vector3(i*1.06f,0.51f,0), new Vector3(0.025f,1.02f,1.92f), verre, true);
                Piece("Appui", new Vector3(i*1.06f,1.04f,0), new Vector3(0.06f,0.06f,1.98f), metal, true);
                Piece("Garde-corps", new Vector3(0,0.84f,i*0.96f), new Vector3(2.12f,0.045f,0.05f), sombre, true);
                Piece("Niveau de mesure", new Vector3(i*0.90f,AscenseurGeologique.HauteurRepere,0.96f),
                    new Vector3(0.36f,0.018f,0.04f), or);
                for (int j = -1; j <= 1; j += 2)
                    Piece("Montant", new Vector3(i*1.06f,1.1f,j*0.96f), new Vector3(0.055f,2.2f,0.055f), sombre, true);
                Boite(ensemble, "Rail", new Vector3(TerrainX+i*1.19f,-8.5f,18.1f),
                    new Vector3(0.09f,13.5f,0.12f), metal, true);
            }
            cabine.position = new Vector3(TerrainX, Plateau - AscenseurGeologique.HauteurRepere, 18.1f);

            // Accès volontaire par téléportation depuis le plateau, sans ouvrir la rambarde sur la fosse.
            var accueil = PanneauMonde(ensemble, "Accès", new Vector2(580,245), origine.Camera).transform;
            accueil.position = new Vector3(37.8f,Plateau+1.37f,13.12f);
            Boite(ensemble, "Pied", new Vector3(37.8f,Plateau+0.6f,13.19f), new Vector3(0.10f,1.2f,0.10f), metal, true);
            TexteUI(accueil, "Titre", "<b>Ascenseur géologique</b>", new Vector2(0,76), new Vector2(560,54), 37).color =
                new Color(1f,0.8f,0.44f);
            TexteUI(accueil, "Aide", "Descente lente ou directe · Retour à tout moment",
                new Vector2(0,23), new Vector2(564,44), 22);
            var entrer = Touche(accueil,"Entrer","Entrer dans la cabine",0,-52,492,80,out _,32);
            var ui = PanneauMonde(cabine, "Commandes", new Vector2(760,580), origine.Camera).transform;
            ui.localScale = Vector3.one * 0.00095f;
            ui.SetLocalPositionAndRotation(new Vector3(-0.52f,1.27f,0.5f),Quaternion.Euler(15,-46,0));
            var profondeur = TexteUI(ui,"Profondeur","Profondeur   0,0 km",new Vector2(0,244),new Vector2(740,60),39);
            profondeur.color = new Color(1f,0.8f,0.44f);
            var etat = TexteUI(ui,"Niveau","Surface",new Vector2(0,193),new Vector2(730,42),27);
            var surface = Touche(ui,"Surface","Surface", -246,130,234,69,out _);
            var limite = Touche(ui,"Limite","Entre couches",0,130,234,69,out _);
            var racine = Touche(ui,"Racine","Base / racine",246,130,234,69,out _);
            var mode = Touche(ui,"Mode","Mode lent",-246,48,234,69,out var libMode);
            var arret = Touche(ui,"Arret","ARRÊT",0,48,234,69,out _,31);
            arret.image.color = new Color(0.70f,0.18f,0.10f);
            var quitter = Touche(ui,"Quitter","Sortir au poste",246,48,234,69,out _);
            var progression = TexteUI(ui,"Progression","Avant le contact",new Vector2(0,-37),new Vector2(730,56),30);
            var curseur = Object.Instantiate(principal.GetComponentInChildren<Slider>(true),ui,false);
            var rect = (RectTransform)curseur.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f,0.5f);
            rect.anchoredPosition = new Vector2(0,-105);
            rect.sizeDelta = new Vector2(662,58);
            var lecture = Touche(ui,"Lecture","Lecture",-184,-190,356,70,out var libLecture);
            var memoire = Touche(ui,"Memoire","Mémoriser A",184,-190,356,70,out var libMemoire);
            TexteUI(ui,"Aide","Trait doré = niveau mesuré depuis la surface actuelle",
                new Vector2(0,-254),new Vector2(744,42),24);

            var mouvement = ensemble.gameObject.AddComponent<LocomotionCabine>();
            mouvement.mediator = origine.GetComponentInChildren<LocomotionMediator>(true);
            var ctrl = vignette.GetComponent<TunnelingVignetteController>();
            ctrl.locomotionVignetteProviders.Add(new LocomotionVignetteProvider
                { locomotionProvider = mouvement, enabled = true });
            EditorUtility.SetDirty(ctrl);
            var asc = ensemble.gameObject.AddComponent<AscenseurGeologique>();
            Lier(asc, ("origine",origine), ("terrain",terrain), ("principal",principal), ("cabine",cabine),
                ("sortie",sortie), ("entrer",entrer), ("quitter",quitter), ("surface",surface), ("limite",limite),
                ("racine",racine), ("arret",arret), ("mode",mode), ("curseur",curseur), ("lecture",lecture),
                ("memoire",memoire), ("comparaison",comparaison));
            Lier(ui.gameObject.AddComponent<TableauAscenseur>(), ("ascenseur",asc), ("principal",principal),
                ("comparaison",comparaison), ("profondeur",profondeur), ("progression",progression),
                ("etat",etat), ("mode",libMode), ("lecture",libLecture), ("memoire",libMemoire), ("curseur",curseur));
            ui.gameObject.SetActive(false);
        }
    }
}
