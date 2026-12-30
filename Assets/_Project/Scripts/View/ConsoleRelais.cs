using CollisionPlaques.Simulation;
using TMPro;
using UnityEngine;

namespace CollisionPlaques.View
{
    /// <summary>
    /// Console secondaire (poste de terrain) : ses commandes pilotent la console principale,
    /// et elle recopie l'état de la simulation (curseur, pourcentage, étape, Lecture/Pause).
    /// Une seule progression pour la coupe, la crête panoramique et la coupe de terrain.
    /// LateUpdate sans allocation : chaque texte n'est réécrit que s'il change.
    /// </summary>
    public sealed class ConsoleRelais : MonoBehaviour
    {
        [SerializeField] PanneauProgression principal;
        [SerializeField] CoupeDeformation coupe;
        [SerializeField] UnityEngine.UI.Slider curseur;
        [SerializeField] TMP_Text valeurTexte;
        [SerializeField] TMP_Text etapeTexte;
        [SerializeField] UnityEngine.UI.Button boutonLecture;
        [SerializeField] TMP_Text libelleLecture;
        [SerializeField] UnityEngine.UI.Button boutonSurface;
        [SerializeField] UnityEngine.UI.Button boutonCoupe;
        [SerializeField] UnityEngine.UI.Button boutonRecommencer;

        readonly char[] _tampon = new char[16];
        int _pourcentAffiche = -1;
        string _etapeAffichee;
        int _lectureAffichee = -1;

        void Awake()
        {
            if (principal == null) principal = FindAnyObjectByType<PanneauProgression>();
            if (coupe == null) coupe = FindAnyObjectByType<CoupeDeformation>();
            curseur.onValueChanged.AddListener(principal.PlacerProgression);
            boutonLecture.onClick.AddListener(principal.BasculerLecture);
            boutonSurface.onClick.AddListener(principal.ChoisirSurface);
            boutonCoupe.onClick.AddListener(principal.ChoisirCoupe);
            boutonRecommencer.onClick.AddListener(principal.Recommencer);
        }

        void OnDestroy()
        {
            if (principal == null) return;
            curseur.onValueChanged.RemoveListener(principal.PlacerProgression);
            boutonLecture.onClick.RemoveListener(principal.BasculerLecture);
            boutonSurface.onClick.RemoveListener(principal.ChoisirSurface);
            boutonCoupe.onClick.RemoveListener(principal.ChoisirCoupe);
            boutonRecommencer.onClick.RemoveListener(principal.Recommencer);
        }

        void LateUpdate()
        {
            float p = coupe.ProgressionPourcent;
            if (curseur.value != p) curseur.SetValueWithoutNotify(p);

            int pourcent = Mathf.RoundToInt(p);
            if (pourcent != _pourcentAffiche && valeurTexte != null)
            {
                _pourcentAffiche = pourcent;
                int n = TexteNombre.EcrireNombre(_tampon, 0, pourcent, 0);
                n = TexteNombre.EcrireTexte(_tampon, n, " %");
                valeurTexte.SetCharArray(_tampon, 0, n);
            }

            string etape = principal.EtapeCourante;
            if (!ReferenceEquals(etape, _etapeAffichee) && etapeTexte != null)
            {
                _etapeAffichee = etape;
                etapeTexte.text = etape;
            }

            int lecture = principal.EnLecture ? 1 : 0;
            if (lecture != _lectureAffichee && libelleLecture != null)
            {
                _lectureAffichee = lecture;
                libelleLecture.text = lecture == 1 ? "Pause" : "Lecture";
            }
        }
    }
}
