using System;
using CollisionPlaques.Simulation;
using CollisionPlaques.View;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Hands;

namespace CollisionPlaques.Interaction
{
    /// <summary>
    /// Tablette de géologue à gauche, visée à droite (mains ou manettes)
    /// (outils inspirés de StructuralQueryToolkit, UW Reality Lab, licence MIT) :
    /// - Altimètre : ton altitude réelle et celle du point visé (nom du sommet s'il est proche) ;
    /// - Profil : deux visées (gâchette) → profil topographique réel entre les deux points ;
    /// - Boussole : une visée → direction et pendage de la surface visée.
    /// Bouton X (manette gauche) : afficher / ranger la tablette. Bouton B : outil suivant.
    /// Mains nues : pincer le majeur gauche pour la tablette, le droit pour l'outil et l'index droit pour mesurer.
    /// Les altitudes suivent l'instant affiché de la collision (ReliefVivant). Aucune allocation dans Update.
    /// </summary>
    public sealed class OutilsGeologue : MonoBehaviour
    {
        public enum Outil { Altimetre, Profil, Boussole }

        [Serializable]
        public struct Sommet
        {
            public string nom;
            public Vector3 position;
            public int altitude;
        }

        [Header("Relief réel")]
        [SerializeField] TextAsset grilleRelief;
        [Tooltip("Altitude réelle (m) correspondant à y = 0 dans la scène")]
        [SerializeField] float altitudeY0 = 5566f;
        [SerializeField] Sommet[] sommets;
        [Tooltip("Distance horizontale (m) sous laquelle un point visé est attribué à un sommet")]
        [SerializeField] float rayonSommet = 700f;
        [Tooltip("Relief qui grandit avec la collision (optionnel) : altitudes de l'instant affiché")]
        [SerializeField] ReliefVivant vivant;

        [Header("Visée")]
        [SerializeField] Transform viseur;
        [SerializeField] Transform tete;
        [SerializeField] Transform manetteGauche, mainGauche, viseurMain;
        [SerializeField] PoigneesPlaques poignees;
        [SerializeField] float portee = 40000f;
        [SerializeField] LayerMask couches = ~0;
        [SerializeField] InputAction gachette = new InputAction("Mesurer", InputActionType.Button, "<XRController>{RightHand}/{TriggerButton}");
        [SerializeField] InputAction boutonOutil = new InputAction("Outil suivant", InputActionType.Button, "<XRController>{RightHand}/{SecondaryButton}");
        [SerializeField] InputAction boutonTablette = new InputAction("Tablette", InputActionType.Button, "<XRController>{LeftHand}/{PrimaryButton}");

        [Header("Affichage")]
        [Tooltip("Écran de la tablette, rangé au démarrage pour laisser la vue dégagée")]
        [SerializeField] GameObject ecran;
        [SerializeField] TMP_Text titre;
        [SerializeField] TMP_Text mesure;
        [SerializeField] TMP_Text aide;
        [SerializeField] LineRenderer laser;
        [Tooltip("Courbe du profil, en coordonnées locales de la tablette")]
        [SerializeField] LineRenderer courbe;
        [SerializeField] Vector2 tailleCourbe = new Vector2(0.22f, 0.06f);
        [SerializeField] Vector3 origineCourbe = new Vector3(-0.11f, -0.07f, -0.002f);
        [SerializeField] Transform marqueurA, marqueurB, disque;

        static readonly string[] Titres = { "Altimètre", "Profil topographique", "Boussole · direction et pendage" };
        const int Echantillons = 64;

        Outil _outil;
        ReliefReel _relief;
        readonly float[] _profil = new float[Echantillons];
        readonly Vector3[] _points = new Vector3[Echantillons];
        readonly Vector3[] _rayon = new Vector3[2];
        readonly char[] _tampon = new char[160];
        bool _aPose, _bPose;
        int _altJoueur = int.MinValue, _altVisee = int.MinValue, _sommetVise = -2;

        public Outil OutilActif => _outil;

        void Awake()
        {
            if (laser != null) { laser.positionCount = 2; laser.enabled = false; }
            if (grilleRelief != null) _relief = new ReliefReel(grilleRelief.bytes);
            if (courbe != null) { courbe.positionCount = 0; courbe.useWorldSpace = false; }
            Afficher(marqueurA, false); Afficher(marqueurB, false); Afficher(disque, false);
        }

        void OnEnable() { gachette.Enable(); boutonOutil.Enable(); boutonTablette.Enable(); ChoisirOutil(_outil); }
        void OnDisable() { gachette.Disable(); boutonOutil.Disable(); boutonTablette.Disable(); if (laser != null) laser.enabled = false; }

        public bool Visible => ecran == null || ecran.activeSelf;

        /// <summary>Affiche ou range la tablette (et son laser).</summary>
        public void BasculerTablette()
        {
            if (ecran == null) return;
            ecran.SetActive(!ecran.activeSelf);
            if (!ecran.activeSelf)
            {
                if (laser != null) laser.enabled = false;
                Afficher(marqueurA, false); Afficher(marqueurB, false); Afficher(disque, false);
            }
            else ChoisirOutil(_outil);
        }

        /// <summary>Change d'outil (bouton B ou appel externe) et efface les mesures affichées.</summary>
        public void ChoisirOutil(Outil outil)
        {
            _outil = outil;
            _aPose = _bPose = false;
            _altJoueur = _altVisee = int.MinValue; _sommetVise = -2;
            if (titre != null) titre.text = Titres[(int)outil];
            if (mesure != null) mesure.text = outil == Outil.Altimetre ? "" :
                outil == Outil.Profil ? "Vise le premier point" : "Vise une pente ou la coupe";
            if (courbe != null) courbe.positionCount = 0;
            Afficher(marqueurA, false); Afficher(marqueurB, false); Afficher(disque, false);
        }

        public void OutilSuivant() => ChoisirOutil((Outil)(((int)_outil + 1) % 3));

        void LateUpdate()
        {
            var gauche = MetaAimHand.left;
            var droite = MetaAimHand.right;
            bool mainG = PoigneesPlaques.MainSuivie(gauche, mainGauche);
            bool mainD = PoigneesPlaques.MainSuivie(droite, viseurMain);
            if (poignees && poignees.EnMain)
            {
                if (Visible) BasculerTablette();
                return;
            }
            if (boutonTablette.WasPressedThisFrame() || (mainG && gauche.middlePressed.wasPressedThisFrame))
                BasculerTablette();
            if (!Visible) return;

            if (mainG)
            {
                var centre = mainGauche.position + Vector3.up * 0.11f;
                transform.SetPositionAndRotation(centre, Quaternion.LookRotation(centre - tete.position, Vector3.up));
            }
            else if (manetteGauche)
            {
                if (!manetteGauche.gameObject.activeInHierarchy)
                {
                    BasculerTablette();
                    return;
                }
                transform.SetPositionAndRotation(manetteGauche.TransformPoint(0f, 0.05f, 0.05f),
                    manetteGauche.rotation * Quaternion.Euler(40f, 0f, 0f));
            }
            if (aide) aide.text = mainG || mainD
                ? "Majeur G · ranger    D · outil    Index D · mesurer"
                : "X · ranger    B · outil    Gâchette · mesurer";
            var cible = mainD ? viseurMain : viseur;
            if (!cible || !cible.gameObject.activeInHierarchy)
            {
                if (laser) laser.enabled = false;
                return;
            }
            bool changer = boutonOutil.WasPressedThisFrame() || (mainD && droite.middlePressed.wasPressedThisFrame);
            if (changer) OutilSuivant();
            bool valider = !changer && (gachette.WasPressedThisFrame() || (mainD && droite.indexPressed.wasPressedThisFrame));

            bool touche = Physics.Raycast(cible.position, cible.forward, out RaycastHit hit, portee, couches, QueryTriggerInteraction.Ignore);
            if (laser != null)
            {
                laser.enabled = true;
                _rayon[0] = cible.position;
                _rayon[1] = touche ? hit.point : cible.position + cible.forward * 30f;
                laser.SetPositions(_rayon);
            }

            switch (_outil)
            {
                case Outil.Altimetre: Altimetre(touche, hit); break;
                case Outil.Profil: if (touche && valider) PoserProfil(hit); break;
                case Outil.Boussole: if (touche && valider) Boussole(hit); break;
            }
        }

        // ------------------------------------------------------------ Altimètre
        void Altimetre(bool touche, RaycastHit hit)
        {
            int joueur = Mathf.RoundToInt(Altitude(tete.position.y));
            int visee = touche ? Mathf.RoundToInt(Altitude(hit.point.y)) : int.MinValue;
            int sommet = touche ? SommetProche(hit.point) : -1;
            if (joueur == _altJoueur && visee == _altVisee && sommet == _sommetVise) return;
            _altJoueur = joueur; _altVisee = visee; _sommetVise = sommet;

            int n = TexteNombre.EcrireTexte(_tampon, 0, "Toi : ");
            n = TexteNombre.EcrireNombre(_tampon, n, joueur, 0);
            n = TexteNombre.EcrireTexte(_tampon, n, " m\nVisée : ");
            if (touche)
            {
                n = TexteNombre.EcrireNombre(_tampon, n, visee, 0);
                n = TexteNombre.EcrireTexte(_tampon, n, " m · ");
                n = TexteNombre.EcrireNombre(_tampon, n, Horizontal(tete.position, hit.point) / 1000f, 1);
                n = TexteNombre.EcrireTexte(_tampon, n, " km");
                if (sommet >= 0)
                {
                    n = TexteNombre.EcrireTexte(_tampon, n, "\n<b>");
                    n = TexteNombre.EcrireTexte(_tampon, n, sommets[sommet].nom);
                    n = TexteNombre.EcrireTexte(_tampon, n, "</b> (");
                    n = TexteNombre.EcrireNombre(_tampon, n, sommets[sommet].altitude, 0);
                    n = TexteNombre.EcrireTexte(_tampon, n, " m)");
                }
            }
            else n = TexteNombre.EcrireTexte(_tampon, n, "ciel");
            mesure.SetCharArray(_tampon, 0, n);
        }

        /// <summary>Altitude de l'instant affiché (relief vivant) ou d'aujourd'hui.</summary>
        float Altitude(float yScene) => vivant != null ? vivant.AltitudeAffichee(yScene) : yScene + altitudeY0;

        Vector3 Reel(Vector3 pointScene) => vivant != null ? vivant.VersReel(pointScene) : pointScene;

        int SommetProche(Vector3 pointScene)
        {
            Vector3 p = Reel(pointScene);
            int meilleur = -1;
            float d2 = rayonSommet * rayonSommet;
            for (int i = 0; i < sommets.Length; i++)
            {
                float dx = sommets[i].position.x - p.x, dz = sommets[i].position.z - p.z;
                float d = dx * dx + dz * dz;
                if (d < d2) { d2 = d; meilleur = i; }
            }
            return meilleur;
        }

        // ------------------------------------------------------------ Profil topographique
        void PoserProfil(RaycastHit hit)
        {
            if (!_aPose || _bPose)
            {
                _aPose = true; _bPose = false;
                Poser(marqueurA, hit.point);
                Afficher(marqueurB, false);
                if (courbe != null) courbe.positionCount = 0;
                mesure.text = "Vise le second point";
                return;
            }
            _bPose = true;
            Poser(marqueurB, hit.point);
            if (_relief == null) return;

            Vector3 a = Reel(marqueurA.position), b = Reel(hit.point);
            _relief.Profil(new Vector2(a.x, a.z), new Vector2(b.x, b.z), _profil, out float min, out float max);
            // Altitudes et distance de l'instant affiché (montagnes plus basses, région plus large avant).
            float f = vivant != null ? vivant.Facteur : 1f;
            for (int i = 0; i < Echantillons; i++) _profil[i] = CroissanceRelief.Altitude(_profil[i], 0f, f);
            min *= f; max *= f;
            float d = Horizontal(marqueurA.position, hit.point);
            float plage = Mathf.Max(1f, max - min);
            for (int i = 0; i < Echantillons; i++)
                _points[i] = origineCourbe + new Vector3(tailleCourbe.x * i / (Echantillons - 1), tailleCourbe.y * (_profil[i] - min) / plage, 0f);
            courbe.positionCount = Echantillons;
            courbe.SetPositions(_points);

            int n = TexteNombre.EcrireTexte(_tampon, 0, "A → B : ");
            n = TexteNombre.EcrireNombre(_tampon, n, d / 1000f, 1);
            n = TexteNombre.EcrireTexte(_tampon, n, " km · dénivelé ");
            float deniv = _profil[Echantillons - 1] - _profil[0];
            n = TexteNombre.EcrireTexte(_tampon, n, deniv >= 0f ? "+" : "");
            n = TexteNombre.EcrireNombre(_tampon, n, deniv, 0);
            n = TexteNombre.EcrireTexte(_tampon, n, " m\nmin ");
            n = TexteNombre.EcrireNombre(_tampon, n, min, 0);
            n = TexteNombre.EcrireTexte(_tampon, n, " m · max ");
            n = TexteNombre.EcrireNombre(_tampon, n, max, 0);
            n = TexteNombre.EcrireTexte(_tampon, n, " m");
            mesure.SetCharArray(_tampon, 0, n);
        }

        // ------------------------------------------------------------ Boussole
        void Boussole(RaycastHit hit)
        {
            MesureStructurale.DirectionPendage(hit.normal, out float dir, out float pendage, out float az);
            if (disque != null)
            {
                disque.SetPositionAndRotation(hit.point + hit.normal * 0.02f, Quaternion.FromToRotation(Vector3.up, hit.normal));
                float e = Echelle(hit.point) * 4f;
                disque.localScale = new Vector3(e, e * 0.02f, e);
                disque.gameObject.SetActive(true);
            }
            int n = TexteNombre.EcrireTexte(_tampon, 0, "Direction : N ");
            n = TexteNombre.EcrireNombre(_tampon, n, Mathf.Round(dir), 0);
            n = TexteNombre.EcrireTexte(_tampon, n, "°\nPendage : ");
            n = TexteNombre.EcrireNombre(_tampon, n, Mathf.Round(pendage), 0);
            n = TexteNombre.EcrireTexte(_tampon, n, "° vers ");
            n = TexteNombre.EcrireTexte(_tampon, n, MesureStructurale.PointCardinal(az));
            mesure.SetCharArray(_tampon, 0, n);
        }

        // ------------------------------------------------------------ Utilitaires
        void Poser(Transform marqueur, Vector3 p)
        {
            if (marqueur == null) return;
            marqueur.position = p;
            marqueur.localScale = Vector3.one * Echelle(p);
            marqueur.gameObject.SetActive(true);
        }

        /// <summary>Taille visible à toute distance : ~1 % de la distance, 0,15 m au minimum.</summary>
        float Echelle(Vector3 p) => Mathf.Max(0.15f, Vector3.Distance(tete.position, p) * 0.01f);

        static float Horizontal(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static void Afficher(Transform t, bool visible) { if (t != null) t.gameObject.SetActive(visible); }
    }
}
