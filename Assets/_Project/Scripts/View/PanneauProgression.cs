using CollisionPlaques.Simulation;
using TMPro;
using UnityEngine;

namespace CollisionPlaques.View
{
    /// <summary>
    /// Panneau de commande uGUI : curseur de progression, pourcentage, étape du contact,
    /// Lecture / Pause, bascule Surface / Coupe et bouton Recommencer.
    /// Update() ne travaille que pendant la lecture, sans allocation (textes via tampon de caractères).
    /// </summary>
    public sealed class PanneauProgression : MonoBehaviour
    {
        [Header("Référence de simulation")]
        [SerializeField] CoupeDeformation coupe;

        [Header("Commandes")]
        [SerializeField] UnityEngine.UI.Slider curseur;
        [SerializeField] TMP_Text valeurTexte;
        [SerializeField] TMP_Text etapeTexte;
        [SerializeField] UnityEngine.UI.Button boutonLecture;
        [SerializeField] TMP_Text libelleLecture;
        [Tooltip("Durée d'une lecture complète de 0 à 100 % (secondes)")]
        [SerializeField, Min(1f)] float dureeLectureSecondes = 15f;
        [SerializeField] UnityEngine.UI.Button boutonSurface;
        [SerializeField] UnityEngine.UI.Button boutonCoupe;
        [SerializeField] UnityEngine.UI.Button boutonRecommencer;

        [Header("Légende (texte 3D)")]
        [SerializeField] TMP_Text legende;
        [Tooltip("Texte de la légende ; le marqueur {etape} est remplacé par l'étape courante")]
        [SerializeField, TextArea(3, 6)] string gabaritLegende;

        [Header("Couches de la coupe")]
        [Tooltip("Couches inférieures (croûte rouge terre), atténuées en vue Surface")]
        [SerializeField] MeshRenderer[] couchesInferieures;
        [SerializeField, Range(0f, 1f)] float attenuationSurface = 0.35f;
        [Tooltip("Vue au démarrage et après Recommencer : Surface (coché) ou Coupe")]
        [SerializeField] bool vueInitialeSurface = false;

        [Header("Repères visuels")]
        [Tooltip("Affichés en vue Surface (niveau initial de la surface, valeur du relief)")]
        [SerializeField] GameObject[] reperesSurface;
        [Tooltip("Affichés en vue Coupe (base initiale de la croûte, profondeur de la racine)")]
        [SerializeField] GameObject[] reperesCoupe;
        [SerializeField] TMP_Text reliefTexte;
        [SerializeField] TMP_Text racineTexte;
        [Tooltip("Raccourcissement horizontal de la zone déformée, en % (optionnel)")]
        [SerializeField] TMP_Text raccourcissementTexte;
        [Tooltip("Épaisseur réelle de la croûte avant la collision (km). Si > 0, relief et racine sont affichés en km réels ; sinon en cm de maquette.")]
        [SerializeField, Min(0f)] float epaisseurReelleKm = 0f;

        static readonly Color CouleurActive = new Color(0.96f, 0.82f, 0.47f, 1f);
        static readonly Color CouleurInactive = new Color(0.30f, 0.33f, 0.38f, 1f);
        static readonly Color CouleurTexteActif = new Color(0.13f, 0.13f, 0.15f, 1f);

        static readonly string[] NomsEtapes = { "Avant le contact", "Contact", "Collision" };

        Color[] _couleursOrigine;
        MaterialPropertyBlock _bloc;
        LecteurProgression _lecteur;
        string[] _legendes;                       // légende pré-calculée pour chaque étape
        readonly char[] _tampon = new char[64];   // texte écrit sans allocation
        int _pourcentAffiche = -1, _etapeAffichee = -1;
        int _reliefAffiche = int.MinValue, _racineAffiche = int.MinValue, _raccourcissementAffiche = int.MinValue;

        void Awake()
        {
            if (coupe == null) coupe = FindAnyObjectByType<CoupeDeformation>();

            _bloc = new MaterialPropertyBlock();
            _couleursOrigine = new Color[couchesInferieures.Length];
            for (int i = 0; i < couchesInferieures.Length; i++)
                _couleursOrigine[i] = couchesInferieures[i].sharedMaterial.GetColor("_BaseColor");

            _lecteur = new LecteurProgression(dureeLectureSecondes);
            if (!string.IsNullOrEmpty(gabaritLegende))
            {
                _legendes = new string[NomsEtapes.Length];
                for (int i = 0; i < NomsEtapes.Length; i++)
                    _legendes[i] = gabaritLegende.Replace("{etape}", NomsEtapes[i]);
            }

            curseur.onValueChanged.AddListener(SurCurseur);
            if (boutonLecture != null) boutonLecture.onClick.AddListener(BasculerLecture);
            boutonSurface.onClick.AddListener(ChoisirSurface);
            boutonCoupe.onClick.AddListener(ChoisirCoupe);
            boutonRecommencer.onClick.AddListener(Recommencer);
        }

        void OnDestroy()
        {
            if (curseur != null) curseur.onValueChanged.RemoveListener(SurCurseur);
            if (boutonLecture != null) boutonLecture.onClick.RemoveListener(BasculerLecture);
            if (boutonSurface != null) boutonSurface.onClick.RemoveListener(ChoisirSurface);
            if (boutonCoupe != null) boutonCoupe.onClick.RemoveListener(ChoisirCoupe);
            if (boutonRecommencer != null) boutonRecommencer.onClick.RemoveListener(Recommencer);
        }

        void Start()
        {
            // Synchronise l'affichage avec l'état réel de la coupe au démarrage.
            _lecteur.Placer(coupe.ProgressionPourcent);
            curseur.SetValueWithoutNotify(coupe.ProgressionPourcent);
            AppliquerVue(vueInitialeSurface);
            MettreAJourLecture();
            Rafraichir();
        }

        void Update()
        {
            // Ne fait rien hors lecture ; aucune allocation pendant la lecture.
            if (!_lecteur.Avancer(Time.deltaTime)) return;
            coupe.DefinirProgression(_lecteur.Pourcent);
            curseur.SetValueWithoutNotify(_lecteur.Pourcent);
            Rafraichir();
            if (!_lecteur.EnLecture) MettreAJourLecture(); // fin atteinte : retour à « Lecture »
        }

        void SurCurseur(float valeur)
        {
            // Saisir le curseur met la lecture en pause.
            bool enLecture = _lecteur.EnLecture;
            _lecteur.Placer(valeur);
            coupe.DefinirProgression(valeur);
            Rafraichir();
            if (enLecture) MettreAJourLecture();
        }

        // --- Commandes publiques : utilisées aussi par une console relais (poste de terrain) ---

        /// <summary>Lecture en cours (pour les consoles relais).</summary>
        public float EpaisseurKm => epaisseurReelleKm;
        public float Progression => coupe.ProgressionPourcent;
        public bool EnLecture => _lecteur != null && _lecteur.EnLecture;

        /// <summary>Nom de l'étape affichée (« Avant le contact », « Contact », « Collision »).</summary>
        public string EtapeCourante => NomsEtapes[Mathf.Max(0, _etapeAffichee)];

        /// <summary>Place la progression (0–100) comme si l'on déplaçait le curseur principal.</summary>
        public void PlacerProgression(float valeur)
        {
            curseur.SetValueWithoutNotify(valeur);
            SurCurseur(valeur);
        }

        public void BasculerLecture()
        {
            _lecteur.Basculer();
            MettreAJourLecture();
        }

        public void ChoisirSurface() => AppliquerVue(true);

        public void ChoisirCoupe() => AppliquerVue(false);

        /// <summary>Signalé après chaque retour à l'état initial (ex. : effacer l'instant mémorisé).</summary>
        public event System.Action Reinitialise;

        public void Recommencer()
        {
            _lecteur.Placer(0f);
            coupe.DefinirProgression(0f);
            curseur.SetValueWithoutNotify(0f);
            AppliquerVue(vueInitialeSurface);
            MettreAJourLecture();
            Rafraichir();
            Reinitialise?.Invoke();
        }

        /// <summary>Libellé et couleur du bouton : « Pause » (surligné) pendant la lecture, sinon « Lecture ».</summary>
        void MettreAJourLecture()
        {
            if (boutonLecture == null) return;
            if (libelleLecture != null) libelleLecture.text = _lecteur.EnLecture ? "Pause" : "Lecture";
            MettreEnEvidence(boutonLecture, _lecteur.EnLecture);
        }

        /// <summary>
        /// Met à jour le pourcentage, l'étape, la légende et les mesures.
        /// Chaque texte n'est réécrit que si sa valeur affichée change.
        /// </summary>
        void Rafraichir()
        {
            float p = coupe.ProgressionPourcent;

            int pourcent = Mathf.RoundToInt(p);
            if (valeurTexte != null && pourcent != _pourcentAffiche)
            {
                _pourcentAffiche = pourcent;
                int n = TexteNombre.EcrireNombre(_tampon, 0, pourcent, 0);
                n = TexteNombre.EcrireTexte(_tampon, n, " %");
                valeurTexte.SetCharArray(_tampon, 0, n);
            }

            int etape = Etape(p);
            if (etape != _etapeAffichee)
            {
                _etapeAffichee = etape;
                if (etapeTexte != null) etapeTexte.text = NomsEtapes[etape];
                if (legende != null && _legendes != null) legende.text = _legendes[etape];
            }

            // Valeurs du modèle au contact : en km réels (croûte de epaisseurReelleKm au départ) ou en cm de maquette.
            EcrireMesure(reliefTexte, "Relief : +", coupe.Modele.ReliefAuContact, ref _reliefAffiche);
            EcrireMesure(racineTexte, "Racine : ", coupe.Modele.RacineAuContact, ref _racineAffiche);

            // Raccourcissement en % entier : la largeur perdue devient de l'épaisseur.
            int raccourci = Mathf.RoundToInt(coupe.Modele.Raccourcissement * 100f);
            if (raccourcissementTexte != null && raccourci != _raccourcissementAffiche)
            {
                _raccourcissementAffiche = raccourci;
                int n = TexteNombre.EcrireTexte(_tampon, 0, "Raccourcissement : ");
                n = TexteNombre.EcrireNombre(_tampon, n, raccourci, 0);
                n = TexteNombre.EcrireTexte(_tampon, n, " %");
                raccourcissementTexte.SetCharArray(_tampon, 0, n);
            }
        }

        /// <summary>Écrit « préfixe + valeur (1 décimale) + unité » (km réels ou cm de maquette) si le dixième affiché a changé.</summary>
        void EcrireMesure(TMP_Text cible, string prefixe, float metres, ref int dernier)
        {
            if (cible == null) return;
            bool reel = epaisseurReelleKm > 0f;
            float valeur = reel ? metres / coupe.Modele.EpaisseurInitiale * epaisseurReelleKm : metres * 100f;
            int cle = Mathf.RoundToInt(valeur * 10f);
            if (cle == dernier) return;
            dernier = cle;
            int n = TexteNombre.EcrireTexte(_tampon, 0, prefixe);
            n = TexteNombre.EcrireNombre(_tampon, n, valeur, 1);
            n = TexteNombre.EcrireTexte(_tampon, n, reel ? " km" : " cm");
            cible.SetCharArray(_tampon, 0, n);
        }

        /// <summary>Index de l'étape (0 avant le contact, 1 contact, 2 collision) selon ContactPourcent.</summary>
        int Etape(float p)
        {
            float contact = coupe.ContactPourcent;
            if (p < contact - 0.5f) return 0;
            if (p <= contact + 0.5f) return 1;
            return 2;
        }

        /// <summary>
        /// Vue Surface : les couches rouges sont atténuées pour faire ressortir le relief.
        /// Vue Coupe : toutes les couches ont leur couleur d'origine (croûte et racine).
        /// </summary>
        void AppliquerVue(bool surface)
        {
            for (int i = 0; i < couchesInferieures.Length; i++)
            {
                float facteur = surface ? attenuationSurface : 1f;
                Color c = _couleursOrigine[i] * facteur;
                c.a = 1f;
                _bloc.SetColor("_BaseColor", c);
                couchesInferieures[i].SetPropertyBlock(_bloc);
            }
            for (int i = 0; i < reperesSurface.Length; i++)
                if (reperesSurface[i] != null) reperesSurface[i].SetActive(surface);
            for (int i = 0; i < reperesCoupe.Length; i++)
                if (reperesCoupe[i] != null) reperesCoupe[i].SetActive(!surface);
            MettreEnEvidence(boutonSurface, surface);
            MettreEnEvidence(boutonCoupe, !surface);
        }

        static void MettreEnEvidence(UnityEngine.UI.Button bouton, bool actif)
        {
            Color c = actif ? CouleurActive : CouleurInactive;
            UnityEngine.UI.ColorBlock cb = bouton.colors;
            cb.normalColor = c;
            cb.selectedColor = c;
            cb.highlightedColor = Color.Lerp(c, Color.white, 0.35f);
            cb.pressedColor = c * 0.8f;
            bouton.colors = cb;

            // Texte foncé sur fond ocre (actif), blanc sur fond ardoise (inactif) : meilleur contraste.
            TMP_Text libelle = bouton.GetComponentInChildren<TMP_Text>(true);
            if (libelle != null) libelle.color = actif ? CouleurTexteActif : Color.white;
        }
    }
}
