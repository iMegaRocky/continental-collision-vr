using UnityEngine;

namespace CollisionPlaques.Simulation
{
    /// <summary>
    /// Relie la progression du modèle de collision au relief réel : hauteur des montagnes,
    /// raccourcissement nord–sud et âge géologique. Logique pure, testable sans MonoBehaviour.
    /// Aujourd'hui (100 %) = relief réel ; avant le contact = plaine presque plate et plus large.
    /// </summary>
    public static class CroissanceRelief
    {
        /// <summary>Âge du premier contact Inde–Eurasie (millions d'années).</summary>
        public const float AgeContactMa = 50f;
        /// <summary>Âge affiché au début de l'animation, avant le contact (Inde encore au sud).</summary>
        public const float AgeDepartMa = 70f;
        /// <summary>Hauteur minimale conservée (collines) pour garder un sol lisible.</summary>
        public const float FacteurMin = 0.03f;

        /// <summary>Part du relief actuel déjà construite (FacteurMin … 1).</summary>
        public static float FacteurHauteur(float reliefActuel, float reliefFinal)
        {
            if (reliefFinal <= 0f) return 1f;
            return Mathf.Clamp(reliefActuel / reliefFinal, FacteurMin, 1f);
        }

        /// <summary>
        /// Étirement nord–sud du paysage par rapport à aujourd'hui : (1 − r) / (1 − r final).
        /// Avant la collision, la région était plus large ; elle se raccourcit jusqu'à 1.
        /// </summary>
        public static float EchelleNordSud(float raccourcissement, float raccourcissementFinal)
        {
            float fin = Mathf.Clamp(raccourcissementFinal, 0f, 0.9f);
            return (1f - Mathf.Clamp(raccourcissement, 0f, 0.9f)) / (1f - fin);
        }

        /// <summary>Âge (Ma) : 70 → 50 Ma avant le contact, puis 50 → 0 Ma jusqu'à aujourd'hui.</summary>
        public static float AgeMa(float progressionPourcent, float contactPourcent)
        {
            float p = Mathf.Clamp(progressionPourcent, 0f, 100f);
            float c = Mathf.Clamp(contactPourcent, 0.01f, 99.99f);
            return p < c
                ? Mathf.Lerp(AgeDepartMa, AgeContactMa, p / c)
                : Mathf.Lerp(AgeContactMa, 0f, (p - c) / (100f - c));
        }

        /// <summary>Altitude à l'instant affiché d'un point dont l'altitude réelle actuelle est connue.</summary>
        public static float Altitude(float altitudeReelle, float altitudeBase, float facteur)
            => altitudeBase + (altitudeReelle - altitudeBase) * facteur;
    }
}
