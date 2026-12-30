using CollisionPlaques.Simulation;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace CollisionPlaques.Interaction
{
    /// <summary>
    /// Empêche la tête et le corps du visiteur de traverser les murs, garde-corps,
    /// mobiliers et vitres de cabine lors des déplacements physiques en casque (Quest 3)
    /// ou avec la caméra simulée (W/A/S/D dans XR Interaction Simulator).
    /// Bloque la pénétration tout en permettant de glisser le long des parois. Zéro allocation dans LateUpdate.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class CollisionCorpsVR : MonoBehaviour
    {
        [SerializeField] XROrigin origine;
        [SerializeField] AscenseurGeologique ascenseur;
        [SerializeField] Transform cabine;
        [Tooltip("Demi-dimensions intérieures (x, z) de la cabine d'ascenseur en mètres")]
        [SerializeField] Vector2 demiTailleCabine = new Vector2(1.02f, 0.92f);
        [Tooltip("Rayon physique du corps/tête pour rester devant les parois (m)")]
        [SerializeField, Min(0.1f)] float rayon = 0.24f;
        [Tooltip("Garde au sol sous la capsule pour ignorer les rampes et les seuils (m)")]
        [SerializeField, Min(0.05f)] float margeSol = 0.35f;
        [SerializeField, Min(0f)] float margeContact = 0.01f;
        [Tooltip("Au-delà de ce déplacement du rig en une frame, on considère qu'il s'agit d'une téléportation")]
        [SerializeField, Min(0.3f)] float sautReset = 1.2f;
        [Tooltip("Seuil vertical au-delà duquel une normale est traitée comme sol/pente ou plafond")]
        [SerializeField, Range(0.3f, 0.9f)] float seuilVertical = 0.65f;
        [SerializeField] LayerMask couches = (1 << 0) | (1 << 2);

        const int MaxHits = 24;
        const int MaxIterations = 6;

        readonly RaycastHit[] _hits = new RaycastHit[MaxHits];
        readonly Collider[] _chevauchements = new Collider[MaxHits];

        CharacterController _corps;
        TeleportationProvider _teleport;
        CapsuleCollider _sonde;
        Vector3 _derniereTete;
        Vector3 _dernierRig;
        bool _initialise;
        bool _etaitDansCabine;
        bool _teleportEnAttente;

        void Awake()
        {
            if (origine == null) origine = FindAnyObjectByType<XROrigin>();
            if (origine == null) return;
            _corps = origine.GetComponent<CharacterController>();
            _teleport = origine.GetComponentInChildren<TeleportationProvider>(true);
            CreerSonde();
        }

        void OnEnable()
        {
            _initialise = false;
            if (_teleport != null) _teleport.locomotionEnded += SurFinTeleportation;
        }

        void OnDisable()
        {
            if (_teleport != null) _teleport.locomotionEnded -= SurFinTeleportation;
        }

        void OnDestroy()
        {
            if (_sonde != null) Destroy(_sonde.gameObject);
        }

        void CreerSonde()
        {
            var go = new GameObject("SondeCorps") { layer = 2 };
            go.transform.SetParent(transform, false);
            _sonde = go.AddComponent<CapsuleCollider>();
            _sonde.isTrigger = true;
            _sonde.direction = 1;
            _sonde.radius = rayon;
            _sonde.height = 1.2f;
            if (_corps != null) Physics.IgnoreCollision(_corps, _sonde, true);
        }

        void SurFinTeleportation(UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider _)
            => _teleportEnAttente = true;

        /// <summary>Réinitialise le suivi après un déplacement brusque (téléportation, sortie d'ascenseur).</summary>
        public void ReinitialiserPosition() => _initialise = false;

        void LateUpdate()
        {
            if (origine == null || origine.Camera == null || _sonde == null) return;

            Transform cam = origine.Camera.transform;
            Vector3 tete = cam.position;
            Vector3 rig = origine.transform.position;
            bool dansCabine = ascenseur != null && ascenseur.Occupe && cabine != null;

            if (dansCabine)
            {
                Vector3 corrCabine = CollisionCorpsMath.CorrigerDansCabine(
                    tete, cabine.position, cabine.rotation, demiTailleCabine, rayon);
                if (corrCabine.sqrMagnitude > 1e-8f)
                    DecalerRig(corrCabine);
                _derniereTete = cam.position;
                _dernierRig = origine.transform.position;
                _etaitDansCabine = true;
                _initialise = true;
                _teleportEnAttente = false;
                return;
            }

            if (!_initialise || _etaitDansCabine || _teleportEnAttente ||
                HorizontalSqr(rig - _dernierRig) > sautReset * sautReset)
            {
                _derniereTete = tete;
                _dernierRig = rig;
                _etaitDansCabine = false;
                _teleportEnAttente = false;
                _initialise = true;
                CorrigerPenetrations(cam);
                _derniereTete = cam.position;
                _dernierRig = origine.transform.position;
                return;
            }

            // 1. Balayage anti-tunneling entre la dernière tête valide et la position actuelle.
            // Tant que le rig ne s'est pas téléporté, même un grand mouvement de tête ne doit pas traverser une paroi fine.
            Vector3 deplXZ = new Vector3(tete.x - _derniereTete.x, 0f, tete.z - _derniereTete.z);
            float dist = deplXZ.magnitude;
            if (dist > 1e-4f)
            {
                CalculerCapsule(_derniereTete, rig.y, out Vector3 p0, out Vector3 p1);
                Vector3 dir = deplXZ / dist;
                int n = Physics.CapsuleCastNonAlloc(
                    p0, p1, rayon, dir, _hits, dist + margeContact, couches, QueryTriggerInteraction.Ignore);

                float meilleur = float.MaxValue;
                Vector3 normale = Vector3.zero;
                for (int i = 0; i < n; i++)
                {
                    var h = _hits[i];
                    if (EstIgnore(h.collider) || h.distance <= 0f) continue;
                    if (CollisionCorpsMath.EstSolOuPente(h.normal, seuilVertical)) continue;
                    if (h.distance < meilleur)
                    {
                        meilleur = h.distance;
                        normale = h.normal;
                    }
                }

                if (meilleur < float.MaxValue)
                {
                    Vector3 autorise = CollisionCorpsMath.GlisserSurMur(deplXZ, normale, meilleur, margeContact);
                    Vector3 corr = autorise - deplXZ;
                    corr.y = 0f;
                    if (corr.sqrMagnitude > 1e-8f) DecalerRig(corr);
                }
            }

            // 2. Séparation précise pour les coins et les contacts prolongés contre une paroi.
            CorrigerPenetrations(cam);

            _derniereTete = cam.position;
            _dernierRig = origine.transform.position;
        }

        void CorrigerPenetrations(Transform cam)
        {
            float rigY = origine.transform.position.y;
            for (int it = 0; it < MaxIterations; it++)
            {
                CalculerCapsule(cam.position, rigY, out Vector3 p0, out Vector3 p1);
                int n = Physics.OverlapCapsuleNonAlloc(
                    p0, p1, rayon, _chevauchements, couches, QueryTriggerInteraction.Ignore);
                if (n == 0) return;

                bool sondeSynchronisee = false;
                Vector3 meilleureCorrection = Vector3.zero;
                float meilleurCarre = 0f;

                for (int i = 0; i < n; i++)
                {
                    Collider autre = _chevauchements[i];
                    // ComputePenetration n'accepte pas les MeshColliders concaves (relief lointain).
                    if (EstIgnore(autre) || (autre is MeshCollider mc && !mc.convex)) continue;

                    if (!sondeSynchronisee)
                    {
                        _sonde.transform.SetPositionAndRotation((p0 + p1) * 0.5f, Quaternion.identity);
                        _sonde.radius = rayon;
                        _sonde.height = (p1.y - p0.y) + 2f * rayon;
                        Physics.SyncTransforms();
                        sondeSynchronisee = true;
                    }

                    if (!Physics.ComputePenetration(
                            _sonde, _sonde.transform.position, _sonde.transform.rotation,
                            autre, autre.transform.position, autre.transform.rotation,
                            out Vector3 direction, out float distance))
                        continue;

                    Vector3 corr = CollisionCorpsMath.CorrectionHorizontale(direction, distance, seuilVertical);
                    float carre = corr.sqrMagnitude;
                    if (carre > meilleurCarre)
                    {
                        meilleurCarre = carre;
                        meilleureCorrection = corr;
                    }
                }

                if (meilleurCarre <= 1e-8f) return;
                DecalerRig(meilleureCorrection);
            }
        }

        void CalculerCapsule(Vector3 posTete, float rigY, out Vector3 p0, out Vector3 p1)
        {
            float bas = rigY + margeSol + rayon;
            float haut = Mathf.Max(posTete.y, bas + 0.05f);
            p0 = new Vector3(posTete.x, bas, posTete.z);
            p1 = new Vector3(posTete.x, haut, posTete.z);
        }

        void DecalerRig(Vector3 deltaXZ)
        {
            deltaXZ.y = 0f;
            bool actif = _corps != null && _corps.enabled;
            // Désactiver brièvement le CharacterController pour éviter tout conflit avec la translation directe.
            if (actif) _corps.enabled = false;
            origine.transform.position += deltaXZ;
            if (actif) _corps.enabled = true;
        }

        bool EstIgnore(Collider col)
            => col == null || col == _sonde || col.transform.IsChildOf(origine.transform);

        static float HorizontalSqr(Vector3 v) => v.x * v.x + v.z * v.z;
    }
}
