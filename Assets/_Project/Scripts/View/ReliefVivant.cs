using CollisionPlaques.Simulation;
using TMPro;
using UnityEngine;

namespace CollisionPlaques.View
{
    /// <summary>
    /// Fait vivre le relief réel de l'Everest avec la progression de la collision :
    /// les montagnes montent (échelle verticale autour du site) et la région se raccourcit
    /// du nord au sud (échelle x). Aucun recalcul de maillage : seule la transformation change,
    /// et seulement quand la progression change. Aucune allocation dans Update.
    /// </summary>
    public sealed class ReliefVivant : MonoBehaviour
    {
        [SerializeField] CoupeDeformation coupe;
        [Tooltip("Parent des maillages du relief (sommets en coordonnées réelles d'aujourd'hui)")]
        [SerializeField] Transform relief;
        [Tooltip("Niveau y du site (terrasse), qui reste fixe pendant la croissance")]
        [SerializeField] float niveauSite = -15f;
        [Tooltip("Altitude réelle actuelle du site (m)")]
        [SerializeField] float altitudeSite = 5551f;

        [Header("Étiquettes des sommets")]
        [SerializeField] Transform[] etiquettes;
        [Tooltip("Position de chaque étiquette aujourd'hui (relief réel)")]
        [SerializeField] Vector3[] positionsReelles;

        [Header("Âge et hauteur affichés")]
        [SerializeField] TMP_Text ageTexte;
        [SerializeField] string nomSommet = "Everest";
        [SerializeField] int altitudeSommet = 8849;

        float _reliefFinal, _raccourciFinal, _appliquee = -1f;
        readonly char[] _tampon = new char[96];

        /// <summary>Part de la hauteur actuelle déjà construite (0,03 … 1).</summary>
        public float Facteur { get; private set; } = 1f;
        /// <summary>Étirement nord–sud par rapport à aujourd'hui (≥ 1).</summary>
        public float EchelleX { get; private set; } = 1f;

        /// <summary>Altitude (m) à l'instant affiché d'un point de la scène.</summary>
        public float AltitudeAffichee(float yScene) => altitudeSite * Facteur + (yScene - niveauSite);

        /// <summary>Point de la scène → coordonnées du relief réel d'aujourd'hui (x, z).</summary>
        public Vector3 VersReel(Vector3 pointScene) => relief.InverseTransformPoint(pointScene);

        void Start()
        {
            // Valeurs du modèle en fin de collision (aujourd'hui), puis retour à l'état courant.
            var m = coupe.Modele;
            float avant = Mathf.Max(0f, m.Progression);
            m.Preparer(1f);
            _reliefFinal = m.ReliefAuContact;
            _raccourciFinal = m.Raccourcissement;
            m.Preparer(avant);
            Appliquer();
        }

        void Update()
        {
            if (coupe.ProgressionPourcent != _appliquee) Appliquer();
        }

        void Appliquer()
        {
            float p = coupe.ProgressionPourcent;
            _appliquee = p;
            Facteur = CroissanceRelief.FacteurHauteur(coupe.Modele.ReliefAuContact, _reliefFinal);
            EchelleX = CroissanceRelief.EchelleNordSud(coupe.Modele.Raccourcissement, _raccourciFinal);

            // Échelle autour du site : y' = site + (y − site)·f, x' = x·échelle.
            relief.localScale = new Vector3(EchelleX, Facteur, 1f);
            relief.localPosition = new Vector3(0f, niveauSite * (1f - Facteur), 0f);

            for (int i = 0; i < etiquettes.Length; i++)
            {
                Vector3 r = positionsReelles[i];
                etiquettes[i].position = new Vector3(r.x * EchelleX, niveauSite + (r.y - niveauSite) * Facteur, r.z);
            }

            if (ageTexte == null) return;
            float age = CroissanceRelief.AgeMa(p, coupe.ContactPourcent);
            int n;
            if (age < 0.5f) n = TexteNombre.EcrireTexte(_tampon, 0, "<b>Aujourd'hui</b>");
            else
            {
                n = TexteNombre.EcrireTexte(_tampon, 0, "<b>Illustration · il y a ");
                n = TexteNombre.EcrireNombre(_tampon, n, Mathf.Round(age), 0);
                n = TexteNombre.EcrireTexte(_tampon, n, " millions d'années</b>");
            }
            n = TexteNombre.EcrireTexte(_tampon, n, "\n<size=80%>");
            n = TexteNombre.EcrireTexte(_tampon, n, nomSommet);
            n = TexteNombre.EcrireTexte(_tampon, n, " : ");
            float h = Facteur >= 0.999f ? altitudeSommet : Mathf.Round(CroissanceRelief.Altitude(altitudeSommet, 0f, Facteur) / 10f) * 10f;
            n = TexteNombre.EcrireNombre(_tampon, n, h, 0);
            n = TexteNombre.EcrireTexte(_tampon, n, " m</size>");
            ageTexte.SetCharArray(_tampon, 0, n);
        }
    }
}
