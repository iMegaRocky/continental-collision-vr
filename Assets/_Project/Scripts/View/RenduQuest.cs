using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace CollisionPlaques.View
{
    /// <summary>
    /// Active le rendu fovéal fixe du Quest (moins de pixels calculés en périphérie de l'image),
    /// afin de limiter le coût du rendu stéréo. Réglé une fois au démarrage.
    /// </summary>
    public sealed class RenduQuest : MonoBehaviour
    {
        [Tooltip("0 = désactivé, 1 = maximal. Niveau à valider sur le casque.")]
        [SerializeField, Range(0f, 1f)] float niveauFoveal = 0.5f;

        void Start()
        {
            var affichages = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(affichages);
            for (int i = 0; i < affichages.Count; i++)
                affichages[i].foveatedRenderingLevel = niveauFoveal;
        }
    }
}
