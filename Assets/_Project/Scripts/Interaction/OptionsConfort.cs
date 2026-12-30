using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace CollisionPlaques.Interaction
{
    /// <summary>
    /// Options de confort (panneau de la station) :
    /// rotation douce ou par crans (stick droit), vitesse de marche (stick gauche),
    /// vignette de confort pendant les déplacements et volume du son.
    /// </summary>
    public sealed class OptionsConfort : MonoBehaviour
    {
        [Tooltip("Gestionnaire d'entrées de la main droite (stick droit : rotation + téléportation)")]
        [SerializeField] ControllerInputActionManager mainDroite;
        [SerializeField] ContinuousMoveProvider marche;
        [SerializeField] UnityEngine.UI.Button boutonRotation;
        [SerializeField] TMP_Text libelleRotation;
        [SerializeField] UnityEngine.UI.Button boutonVitesse;
        [SerializeField] TMP_Text libelleVitesse;
        [Tooltip("Vitesses de marche proposées (m/s)")]
        [SerializeField] float[] vitesses = { 1.0f, 1.6f, 2.4f };
        [SerializeField] string[] nomsVitesses = { "Vitesse : lente", "Vitesse : normale", "Vitesse : rapide" };
        [SerializeField] int vitesseInitiale = 1;

        [Header("Vignette de confort (optionnel)")]
        [SerializeField] GameObject vignette;
        [SerializeField] UnityEngine.UI.Button boutonVignette;
        [SerializeField] TMP_Text libelleVignette;

        [Header("Son (optionnel)")]
        [SerializeField] UnityEngine.UI.Button boutonSon;
        [SerializeField] TMP_Text libelleSon;
        [SerializeField] float[] volumes = { 1f, 0.5f, 0f };
        [SerializeField] string[] nomsVolumes = { "Son : fort", "Son : doux", "Son : coupé" };

        int _vitesse, _volume;

        void Awake()
        {
            boutonRotation.onClick.AddListener(BasculerRotation);
            boutonVitesse.onClick.AddListener(VitesseSuivante);
            if (boutonVignette != null) boutonVignette.onClick.AddListener(BasculerVignette);
            if (boutonSon != null) boutonSon.onClick.AddListener(VolumeSuivant);
            _vitesse = Mathf.Clamp(vitesseInitiale, 0, vitesses.Length - 1);
        }

        void Start()
        {
            AppliquerVitesse();
            AfficherRotation();
            AfficherVignette();
            AppliquerVolume();
        }

        void OnDestroy()
        {
            if (boutonRotation != null) boutonRotation.onClick.RemoveListener(BasculerRotation);
            if (boutonVitesse != null) boutonVitesse.onClick.RemoveListener(VitesseSuivante);
            if (boutonVignette != null) boutonVignette.onClick.RemoveListener(BasculerVignette);
            if (boutonSon != null) boutonSon.onClick.RemoveListener(VolumeSuivant);
        }

        /// <summary>Alterne rotation douce / rotation par crans.</summary>
        public void BasculerRotation()
        {
            mainDroite.smoothTurnEnabled = !mainDroite.smoothTurnEnabled;
            AfficherRotation();
        }

        /// <summary>Passe à la vitesse de marche suivante.</summary>
        public void VitesseSuivante()
        {
            _vitesse = (_vitesse + 1) % vitesses.Length;
            AppliquerVitesse();
        }

        /// <summary>Active / coupe la vignette qui rétrécit le champ de vision pendant la marche et la rotation douce.</summary>
        public void BasculerVignette()
        {
            if (vignette == null) return;
            vignette.SetActive(!vignette.activeSelf);
            AfficherVignette();
        }

        /// <summary>Volume suivant : fort → doux → coupé.</summary>
        public void VolumeSuivant()
        {
            _volume = (_volume + 1) % volumes.Length;
            AppliquerVolume();
        }

        void AppliquerVitesse()
        {
            marche.moveSpeed = vitesses[_vitesse];
            libelleVitesse.text = nomsVitesses[_vitesse];
        }

        void AfficherRotation()
        {
            libelleRotation.text = mainDroite.smoothTurnEnabled ? "Rotation : douce" : "Rotation : par crans";
        }

        void AfficherVignette()
        {
            if (libelleVignette != null && vignette != null)
                libelleVignette.text = vignette.activeSelf ? "Vignette : active" : "Vignette : coupée";
        }

        void AppliquerVolume()
        {
            AudioListener.volume = volumes[_volume];
            if (libelleSon != null) libelleSon.text = nomsVolumes[_volume];
        }
    }
}
