using UnityEngine;

namespace CollisionPlaques.Simulation
{
    /// <summary>Positions en mètres dans le repère de la maquette. Une seule prise entraîne les deux plaques.</summary>
    public sealed class ConvergenceManuelle
    {
        public const float DemiEcartInitial = 0.40f;
        public const float Course = 0.27f;
        public static float DemiEcart(float progression) =>
            DemiEcartInitial - Course * Mathf.Clamp01(progression * 0.01f);

        bool _gauche, _droite;
        float _depart, _xGauche, _xDroite;

        public void Relacher() => _gauche = _droite = false;

        public float Calculer(float progression, bool gauche, float xGauche, bool droite, float xDroite)
        {
            // Au changement de prise, repartir de la position actuelle sans saut.
            if (gauche != _gauche || droite != _droite)
            {
                _gauche = gauche;
                _droite = droite;
                _depart = progression;
                _xGauche = xGauche;
                _xDroite = xDroite;
            }
            if (!gauche && !droite) return progression;
            float deplacement = (gauche ? xGauche - _xGauche : 0f) + (droite ? _xDroite - xDroite : 0f);
            if (gauche && droite) deplacement *= 0.5f;
            float cible = Mathf.Clamp(_depart + 100f * deplacement / Course, 0f, 100f);
            // Ignorer ~2 mm de tremblement sans cumuler d'erreur ni empêcher d'atteindre les butées.
            return cible > 0f && cible < 100f && Mathf.Abs(cible - progression) < 0.75f ? progression : cible;
        }
    }
}
