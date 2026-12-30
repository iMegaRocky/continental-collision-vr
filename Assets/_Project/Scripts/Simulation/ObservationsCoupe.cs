using UnityEngine;

namespace CollisionPlaques.Simulation
{
    /// <summary>Une coordonnée matérielle u reste liée à la même roche, même quand la plaque avance.</summary>
    public static class ObservationsCoupe
    {
        public static Vector2 Roche(CollisionModel modele, int cote, float u, float hauteur)
        {
            float x = modele.Joint * 0.5f + Mathf.Clamp(u, 0f, modele.LongueurPlaque);
            return modele.Deformer(cote < 0 ? -x : x, Mathf.Clamp01(hauteur) * modele.EpaisseurInitiale);
        }

        // La largeur locale est divisée par le facteur d'épaississement. Ce n'est pas une contrainte.
        public static float Contraction(CollisionModel modele, float u) =>
            1f - 1f / modele.Facteur(Mathf.Abs(u), modele.Avancee);

        // Schéma volontairement distinct du modèle d'Airy. Décalage des lits le long d'un plan incliné.
        public static float PlanDeFaille(float hauteur) => 0.38f + 0.28f * Mathf.Clamp01(hauteur);

        public static Vector2 Pli(CollisionModel modele, int cote, float lit, bool interne, float t)
        {
            float amplitude = modele.Avancee;
            float h = Mathf.Clamp01(lit + (interne ? 0.07f : -0.07f) * amplitude);
            float plan = PlanDeFaille(h);
            float x = interne ? Mathf.Lerp(0, plan, t) : Mathf.Lerp(plan, 1f, t);
            float onde = Mathf.Sin(6f * Mathf.PI * x) * Mathf.Sin(Mathf.PI * t);
            h = Mathf.Clamp01(h + 0.055f * amplitude * onde);
            return Roche(modele, cote, x * modele.DemiLargeurZone, h);
        }

        // Intensités relatives des deux sons de mesure, à l'échelle du modèle courant.
        public static Vector2 Intensites(CollisionModel modele)
        {
            float gainMax = modele.EpaisseurInitiale * (modele.FacteurMax - 1f);
            if (gainMax <= 0f) return Vector2.zero;
            float total = modele.ReliefAuContact + modele.RacineAuContact;
            return new Vector2(Mathf.Clamp01(modele.Raccourcissement), Mathf.Clamp01(total / gainMax));
        }

        public static float HauteurTable(float hauteur, float pas) => Mathf.Clamp(hauteur + pas, 0.45f, 1.4f);
    }
}
