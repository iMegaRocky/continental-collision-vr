using CollisionPlaques.Simulation;
using CollisionPlaques.View;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace CollisionPlaques.Interaction
{
    /// <summary>Le trait doré de la cabine indique le niveau mesuré. Le casque reste libre.</summary>
    public sealed class AscenseurGeologique : MonoBehaviour
    {
        public const float HauteurRepere = 1.25f;
        [SerializeField] XROrigin origine;
        [SerializeField] CretePaysage terrain;
        [SerializeField] PanneauProgression principal;
        [SerializeField] Transform cabine, sortie;
        [SerializeField] Button entrer, quitter, surface, limite, racine, arret, mode, lecture, memoire;
        [SerializeField] ComparaisonInstants comparaison;
        [SerializeField] Slider curseur;
        [SerializeField, Min(0.1f)] float vitesse = 0.45f;

        LocomotionProvider[] _fournisseurs;
        bool[] _actifs;
        CharacterController _corps;
        bool _corpsActif;
        LocomotionCabine _mouvement;
        TrajetVertical _trajet;
        float _progressionDepart;
        public bool Occupe { get; private set; }
        public bool Direct { get; private set; }
        public bool EnMouvement => _trajet.EnMouvement;
        public float Niveau => _trajet.Niveau;
        public ProfilAscenseur Profil => terrain.Profil(principal.EpaisseurKm);
        public float Profondeur => Profil.ProfondeurKm(Niveau);

        void Awake()
        {
            _corps = origine.GetComponent<CharacterController>();
            _mouvement = GetComponent<LocomotionCabine>();
            _fournisseurs = origine.GetComponentsInChildren<LocomotionProvider>(true);
            _actifs = new bool[_fournisseurs.Length];
        }

        void OnEnable()
        {
            entrer.onClick.AddListener(Embarquer);
            quitter.onClick.AddListener(Sortir);
            surface.onClick.AddListener(Surface);
            limite.onClick.AddListener(Limite);
            racine.onClick.AddListener(Racine);
            arret.onClick.AddListener(Arreter);
            mode.onClick.AddListener(BasculerMode);
            lecture.onClick.AddListener(Lire);
            memoire.onClick.AddListener(comparaison.Basculer);
            curseur.onValueChanged.AddListener(ChangerProgression);
            principal.Reinitialise += Arreter;
        }

        void OnDisable()
        {
            if (Occupe && origine && sortie) Sortir();
            entrer.onClick.RemoveListener(Embarquer);
            quitter.onClick.RemoveListener(Sortir);
            surface.onClick.RemoveListener(Surface);
            limite.onClick.RemoveListener(Limite);
            racine.onClick.RemoveListener(Racine);
            arret.onClick.RemoveListener(Arreter);
            mode.onClick.RemoveListener(BasculerMode);
            lecture.onClick.RemoveListener(Lire);
            memoire.onClick.RemoveListener(comparaison.Basculer);
            curseur.onValueChanged.RemoveListener(ChangerProgression);
            principal.Reinitialise -= Arreter;
        }

        public void Embarquer()
        {
            if (Occupe) return;
            Occupe = true;
            // Suspendre les déplacements concurrents, y compris la gravité et la téléportation.
            // Les interacteurs des mains et manettes restent actifs.
            for (int i = 0; i < _fournisseurs.Length; i++)
            {
                _actifs[i] = _fournisseurs[i].enabled;
                _fournisseurs[i].enabled = false;
            }
            _corpsActif = _corps && _corps.enabled;
            if (_corpsActif) _corps.enabled = false;
            _trajet.Aller(Profil.Surface, true);
            PlacerCabine();
            PlacerVisiteur(cabine.position);
            quitter.transform.parent.gameObject.SetActive(true);
            entrer.transform.parent.gameObject.SetActive(false);
        }

        public void Sortir()
        {
            if (!Occupe) return;
            Arreter();
            Occupe = false;
            PlacerVisiteur(sortie.position);
            if (_corpsActif) _corps.enabled = true;
            for (int i = 0; i < _fournisseurs.Length; i++)
                if (_fournisseurs[i]) _fournisseurs[i].enabled = _actifs[i];
            quitter.transform.parent.gameObject.SetActive(false);
            entrer.transform.parent.gameObject.SetActive(true);
            _trajet.Aller(Profil.Surface, true);
            PlacerCabine();
        }

        void PlacerVisiteur(Vector3 sol)
        {
            // Tenir compte du décalage physique du casque dans la zone de jeu.
            origine.MatchOriginUpCameraForward(Vector3.up, Vector3.forward);
            Vector3 decalage = origine.Camera.transform.position - origine.transform.position;
            origine.transform.position = sol - new Vector3(decalage.x, 0f, decalage.z);
        }

        void PlacerCabine()
        {
            var pos = cabine.position;
            pos.y = terrain.transform.position.y + Niveau - HauteurRepere;
            cabine.position = pos;
            if (Occupe)
            {
                var rig = origine.transform.position;
                rig.y = pos.y;
                origine.transform.position = rig;
            }
        }

        void ChangerProgression(float p)
        {
            Arreter();
            principal.PlacerProgression(p);
        }

        void Lire()
        {
            Arreter();
            principal.BasculerLecture();
        }

        void Surface() => Aller(ArretGeologique.Surface);
        void Limite() => Aller(ArretGeologique.Limite);
        void Racine() => Aller(ArretGeologique.Racine);

        public void BasculerMode()
        {
            Arreter();
            Direct = !Direct;
        }

        public void Aller(ArretGeologique destination) => AllerAuNiveau(Profil.Niveau(destination));

        // L'origine verticale de la coupe est la base de la croûte au premier contact.
        public void AllerBaseInitiale() => AllerAuNiveau(0f);

        void AllerAuNiveau(float cible)
        {
            if (!Occupe) return;
            if (principal.EnLecture) principal.BasculerLecture();
            _progressionDepart = principal.Progression;
            if (Direct || Mathf.Abs(cible - Niveau) < 0.0001f)
            {
                Arreter();
                _trajet.Aller(cible, true);
                PlacerCabine();
                return;
            }
            if (!EnMouvement && !_mouvement.Demarrer()) return;
            _trajet.Aller(cible, false);
        }

        public void Arreter()
        {
            if (!EnMouvement) return;
            _trajet.Arreter();
            _mouvement.Terminer();
        }

        void OnApplicationPause(bool pause) { if (pause) Arreter(); }
        void OnApplicationFocus(bool actif) { if (!actif) Arreter(); }

        void LateUpdate()
        {
            if (!Occupe || !EnMouvement) return;
            if (principal.Progression != _progressionDepart) { Arreter(); return; }
            // Après une interruption du casque, ne jamais rattraper le temps perdu d'un coup.
            _trajet.Avancer(vitesse, Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            PlacerCabine();
            if (!EnMouvement) _mouvement.Terminer();
        }
    }
}
