using Unity.XR.CoreUtils;
using UnityEngine;

namespace CollisionPlaques.Interaction
{
    /// <summary>
    /// Filet de sécurité : si le joueur passe sous une altitude limite (chute dans la fosse ou hors du parcours),
    /// il est replacé au point de départ. Vérification légère, sans allocation.
    /// </summary>
    public sealed class RetourSecurite : MonoBehaviour
    {
        [SerializeField] XROrigin origine;
        [SerializeField] Transform pointRetour;
        [Tooltip("Altitude du rig en dessous de laquelle on revient au départ (m)")]
        [SerializeField] float altitudeLimite = -25f;

        CharacterController _corps;

        void Awake()
        {
            if (origine == null) origine = FindAnyObjectByType<XROrigin>();
            _corps = origine.GetComponent<CharacterController>();
        }

        void LateUpdate()
        {
            if (origine.transform.position.y > altitudeLimite) return;
            // Le CharacterController doit être coupé pendant le déplacement direct du rig.
            if (_corps != null) _corps.enabled = false;
            origine.transform.SetPositionAndRotation(pointRetour.position, pointRetour.rotation);
            if (_corps != null) _corps.enabled = true;
        }
    }
}
