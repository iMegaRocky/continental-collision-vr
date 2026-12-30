using System;
using CollisionPlaques.Simulation;
using TMPro;
using UnityEngine;

namespace CollisionPlaques.View
{
    /// <summary>
    /// « Arrêter la simulation à deux instants » : le bouton mémorise l'instant A, dont le contour
    /// (surface, limite des couches, base) reste dessiné sur les coupes pendant que la simulation avance.
    /// Les consoles affichent relief, racine et épaisseur de croûte de l'instant A et de l'instant actuel.
    /// Recommencer efface l'instant A. Update sans allocation (textes via tampon, réécrits s'ils changent).
    /// </summary>
    public sealed class ComparaisonInstants : MonoBehaviour
    {
        [Serializable]
        public sealed class Cible
        {
            [Tooltip("Repère de la coupe (contact en x = 0, base en y = 0)")]
            public Transform repere;
            [Tooltip("Mètres de scène par mètre de maquette (x, y)")]
            public Vector2 echelle = Vector2.one;
            [Tooltip("Position z du contour dans le repère (devant la face de coupe)")]
            public float z = -0.26f;
            public float largeur = 0.004f;
            [Tooltip("Étiquette « A » posée au sommet du relief mémorisé (optionnelle)")]
            public TMP_Text etiquette;
            public bool etiquetteFixe;
            [NonSerialized] public LineRenderer[] lignes;
        }

        [SerializeField] CoupeDeformation coupe;
        [SerializeField] PanneauProgression panneau;
        [Tooltip("Hauteur de la limite entre croûte supérieure et inférieure (m de maquette)")]
        [SerializeField] float limiteCouches = 0.14f;
        [Tooltip("Épaisseur réelle de la croûte initiale (km) ; 0 = valeurs en cm de maquette")]
        [SerializeField] float epaisseurReelleKm = 35f;
        [SerializeField] Material materiauContour;
        [SerializeField] Cible[] cibles = new Cible[0];

        [Header("Consoles")]
        [SerializeField] UnityEngine.UI.Button[] boutons = new UnityEngine.UI.Button[0];
        [SerializeField] TMP_Text[] libelles = new TMP_Text[0];
        [SerializeField] TMP_Text[] textes = new TMP_Text[0];
        [SerializeField, TextArea(2, 4)] string consigne =
            "Mets en pause, mémorise l'instant A, puis avance :\ncompare la croûte sous le relief.";

        const int Points = 65;
        static readonly Color CouleurA = new Color(0.45f, 0.88f, 1f, 1f);

        readonly InstantMemorise _a = new InstantMemorise();
        readonly Vector2[] _ligne = new Vector2[Points];
        readonly Vector3[] _ligne3 = new Vector3[Points];
        readonly char[] _tampon = new char[320];
        float _affiche = -1f;

        public bool InstantActif => _a.Actif;
        public float PourcentA => _a.Pourcent;
        bool _mesuresMasquees;

        // Pendant l'enquête, le tracé A reste visible sans donner la réponse sur les consoles.
        public void MasquerMesures(bool masquer)
        {
            if (_mesuresMasquees == masquer) return;
            _mesuresMasquees = masquer;
            _affiche = -1f;
        }

        void Awake()
        {
            if (coupe == null) coupe = FindAnyObjectByType<CoupeDeformation>();
            // Contours : 3 limites × 2 plaques par coupe, créés une fois.
            foreach (var c in cibles)
            {
                c.lignes = new LineRenderer[6];
                for (int i = 0; i < 6; i++)
                {
                    var go = new GameObject("Contour_A_" + i, typeof(LineRenderer));
                    go.transform.SetParent(c.repere, false);
                    var l = go.GetComponent<LineRenderer>();
                    l.useWorldSpace = false;
                    l.positionCount = Points;
                    l.widthMultiplier = c.largeur;
                    l.sharedMaterial = materiauContour;
                    l.startColor = l.endColor = CouleurA;
                    l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    l.receiveShadows = false;
                    l.enabled = false;
                    c.lignes[i] = l;
                }
                if (c.etiquette != null) c.etiquette.gameObject.SetActive(false);
            }
        }

        void OnEnable()
        {
            foreach (var b in boutons) if (b != null) b.onClick.AddListener(Basculer);
            if (panneau != null) panneau.Reinitialise += Effacer;
            MettreAJourLibelles();
            _affiche = -1f;
        }

        void OnDisable()
        {
            foreach (var b in boutons) if (b != null) b.onClick.RemoveListener(Basculer);
            if (panneau != null) panneau.Reinitialise -= Effacer;
        }

        /// <summary>Mémorise l'instant affiché, ou efface l'instant A s'il existe déjà.</summary>
        public void Basculer()
        {
            if (_a.Actif) Effacer();
            else Memoriser();
        }

        public void Memoriser()
        {
            var m = coupe.Modele;
            _a.Memoriser(m, coupe.ProgressionPourcent);

            foreach (var c in cibles)
            {
                int k = 0;
                for (int cote = -1; cote <= 1; cote += 2)
                    for (int n = 0; n < 3; n++)
                    {
                        ContourCoupe.Ligne(m, cote, n == 0 ? 0f : n == 1 ? limiteCouches : m.EpaisseurInitiale, _ligne);
                        for (int i = 0; i < Points; i++)
                            _ligne3[i] = new Vector3(_ligne[i].x * c.echelle.x, _ligne[i].y * c.echelle.y, c.z);
                        c.lignes[k].SetPositions(_ligne3);
                        c.lignes[k].enabled = true;
                        k++;
                    }
                if (c.etiquette != null)
                {
                    // Au-dessus du point le plus haut (contact), côté gauche du contour.
                    float h = m.EpaisseurInitiale + m.ReliefAuContact;
                    if (!c.etiquetteFixe)
                        c.etiquette.transform.localPosition = new Vector3(0f, (h + 0.04f) * c.echelle.y, c.z);
                    int n = TexteNombre.EcrireTexte(_tampon, 0, "A · ");
                    n = TexteNombre.EcrireNombre(_tampon, n, Mathf.Round(_a.Pourcent), 0);
                    n = TexteNombre.EcrireTexte(_tampon, n, " %");
                    c.etiquette.SetCharArray(_tampon, 0, n);
                    c.etiquette.gameObject.SetActive(true);
                }
            }
            MettreAJourLibelles();
            _affiche = -1f;
        }

        public void Effacer()
        {
            _a.Effacer();
            foreach (var c in cibles)
            {
                if (c.lignes != null) foreach (var l in c.lignes) l.enabled = false;
                if (c.etiquette != null) c.etiquette.gameObject.SetActive(false);
            }
            MettreAJourLibelles();
            _affiche = -1f;
        }

        void LateUpdate()
        {
            float p = coupe.ProgressionPourcent;
            if (p == _affiche) return;
            _affiche = p;
            if (!_a.Actif || _mesuresMasquees)
            {
                string aide = _mesuresMasquees ? "Suis les étapes de la mission pour comparer les deux bases." : consigne;
                foreach (var t in textes) if (t != null) t.text = aide;
                return;
            }
            var m = coupe.Modele;
            int n = Ligne(0, "<color=#73E0FF><b>A</b> ", _a.Pourcent, _a.Relief, _a.Racine, _a.Croute);
            n = TexteNombre.EcrireTexte(_tampon, n, "</color>\n");
            n = Ligne(n, "<b>Maintenant</b> ", p, m.ReliefAuContact, m.RacineAuContact, InstantMemorise.EpaisseurSousRelief(m));
            foreach (var t in textes) if (t != null) t.SetCharArray(_tampon, 0, n);
        }

        /// <summary>« titre NN % · relief +x km · racine y km · croûte z km ».</summary>
        int Ligne(int n, string titre, float pourcent, float relief, float racine, float croute)
        {
            float h0 = coupe.Modele.EpaisseurInitiale;
            bool km = epaisseurReelleKm > 0f;
            string unite = km ? " km" : " cm";
            n = TexteNombre.EcrireTexte(_tampon, n, titre);
            n = TexteNombre.EcrireNombre(_tampon, n, Mathf.Round(pourcent), 0);
            n = TexteNombre.EcrireTexte(_tampon, n, " % · relief +");
            n = TexteNombre.EcrireNombre(_tampon, n, InstantMemorise.EnUnites(relief, h0, epaisseurReelleKm), 1);
            n = TexteNombre.EcrireTexte(_tampon, n, unite);
            n = TexteNombre.EcrireTexte(_tampon, n, " · racine ");
            n = TexteNombre.EcrireNombre(_tampon, n, InstantMemorise.EnUnites(racine, h0, epaisseurReelleKm), 1);
            n = TexteNombre.EcrireTexte(_tampon, n, unite);
            n = TexteNombre.EcrireTexte(_tampon, n, " · croûte ");
            n = TexteNombre.EcrireNombre(_tampon, n, InstantMemorise.EnUnites(croute, h0, epaisseurReelleKm), 1);
            n = TexteNombre.EcrireTexte(_tampon, n, unite);
            return n;
        }

        void MettreAJourLibelles()
        {
            foreach (var l in libelles)
                if (l != null) l.text = _a.Actif ? "Effacer l'instant A" : "Mémoriser l'instant A";
        }
    }
}
