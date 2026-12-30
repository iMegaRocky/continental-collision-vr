using CollisionPlaques.Simulation;
using CollisionPlaques.View;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Hands;

namespace CollisionPlaques.Interaction
{
    /// <summary>Prise de proximité sur la glissière, sans déplacer le joueur ni le rig XR.</summary>
    public sealed class PoigneesPlaques : MonoBehaviour
    {
        [SerializeField] PanneauProgression panneau;
        [SerializeField] Transform poigneeGauche, poigneeDroite;
        [SerializeField] Transform pinceGauche, pinceDroite, manetteGauche, manetteDroite;
        [SerializeField] Material repos, saisie;

        readonly InputAction _gripG = new InputAction("Plaque gauche", InputActionType.Button, "<XRController>{LeftHand}/{GripButton}");
        readonly InputAction _gripD = new InputAction("Plaque droite", InputActionType.Button, "<XRController>{RightHand}/{GripButton}");
        readonly ConvergenceManuelle _geste = new ConvergenceManuelle();
        Transform _priseG, _priseD;

        public bool EnMain => _priseG || _priseD;

        internal static bool MainSuivie(MetaAimHand main, Transform pose)
        {
            if (main == null || !main.added || !main.isTracked.isPressed || !pose || !pose.gameObject.activeInHierarchy)
                return false;
            var drapeaux = (MetaAimFlags)main.aimFlags.ReadValue();
            return (drapeaux & (MetaAimFlags.Valid | MetaAimFlags.SystemGesture)) == MetaAimFlags.Valid;
        }

        void OnEnable()
        {
            _gripG.Enable();
            _gripD.Enable();
            panneau.Reinitialise += Relacher;
        }

        void OnDisable()
        {
            _gripG.Disable();
            _gripD.Disable();
            if (panneau) panneau.Reinitialise -= Relacher;
            Relacher();
        }

        void OnDestroy()
        {
            _gripG.Dispose();
            _gripD.Dispose();
        }

        void Relacher()
        {
            _priseG = _priseD = null;
            _geste.Relacher();
            if (poigneeGauche) poigneeGauche.GetComponent<Renderer>().sharedMaterial = repos;
            if (poigneeDroite) poigneeDroite.GetComponent<Renderer>().sharedMaterial = repos;
        }

        float Lire(Transform poignee, Transform pince, MetaAimHand main, Transform manette, InputAction grip, ref Transform prise)
        {
            bool doigts = MainSuivie(main, pince) && main.indexPressed.isPressed;
            bool bouton = manette.gameObject.activeInHierarchy && grip.IsPressed()
                && grip.activeControl?.device is TrackedDevice appareil && appareil.isTracked.isPressed;
            Transform source = doigts ? pince : bouton ? manette : null;
            // Pas de reprise intempestive après perte de suivi, changement de mode ou téléportation.
            bool debut = source && (doigts ? main.indexPressed.wasPressedThisFrame : grip.WasPressedThisFrame());
            float rayon = prise ? 0.35f : 0.13f;
            if (!source || (source != prise && !debut)
                || (source.position - poignee.position).sqrMagnitude > rayon * rayon) source = null;
            if (prise != source)
            {
                prise = source;
                poignee.GetComponent<Renderer>().sharedMaterial = prise ? saisie : repos;
            }
            return prise ? transform.InverseTransformPoint(prise.position).x : 0f;
        }

        void Update()
        {
            float g = Lire(poigneeGauche, pinceGauche, MetaAimHand.left, manetteGauche, _gripG, ref _priseG);
            float d = Lire(poigneeDroite, pinceDroite, MetaAimHand.right, manetteDroite, _gripD, ref _priseD);
            float p = _geste.Calculer(panneau.Progression, _priseG, g, _priseD, d);
            if (EnMain && (panneau.EnLecture || p != panneau.Progression)) panneau.PlacerProgression(p);
        }

        void LateUpdate()
        {
            float x = ConvergenceManuelle.DemiEcart(panneau.Progression);
            poigneeGauche.localPosition = Vector3.left * x;
            poigneeDroite.localPosition = Vector3.right * x;
        }
    }
}
