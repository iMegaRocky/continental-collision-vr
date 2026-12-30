using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace CollisionPlaques.Interaction
{
    /// <summary>Signale le trajet à la vignette XRI déjà configurée dans la station.</summary>
    public sealed class LocomotionCabine : LocomotionProvider
    {
        public bool Demarrer() => TryStartLocomotionImmediately();
        public void Terminer() => TryEndLocomotion();
    }
}
