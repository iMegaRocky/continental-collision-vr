using UnityEngine;

namespace CollisionPlaques.Simulation
{
    /// <summary>
    /// Calculs géométriques purs (sans MonoBehaviour ni allocation) pour bloquer
    /// le corps VR contre les murs, garde-corps et vitres de cabine en le faisant glisser le long des parois.
    /// </summary>
    public static class CollisionCorpsMath
    {
        /// <summary>Vrai si la normale correspond à un sol ou une pente franchissable (pas un mur).</summary>
        public static bool EstSolOuPente(Vector3 normale, float seuilVertical)
            => normale.y > seuilVertical;

        /// <summary>
        /// Extrait la correction horizontale à partir d'un vecteur de séparation PhysX.
        /// Ignore les poussées verticales dues au sol, aux rampes ou au plafond.
        /// </summary>
        public static Vector3 CorrectionHorizontale(Vector3 direction, float distance, float seuilVertical)
        {
            if (distance <= 0f || Mathf.Abs(direction.y) > seuilVertical) return Vector3.zero;
            var horiz = new Vector3(direction.x, 0f, direction.z);
            float longueur = horiz.magnitude;
            if (longueur < 1e-4f) return Vector3.zero;
            return horiz * (distance / longueur);
        }

        /// <summary>
        /// Calcule le déplacement horizontal maximal autorisé lorsqu'une paroi est rencontrée :
        /// bloque la pénétration vers le mur et conserve la composante de glissement parallèle.
        /// </summary>
        public static Vector3 GlisserSurMur(Vector3 deplacementXZ, Vector3 normaleMur, float distanceLibre, float margeContact)
        {
            var d = new Vector3(deplacementXZ.x, 0f, deplacementXZ.z);
            float longueur = d.magnitude;
            if (longueur < 1e-6f) return Vector3.zero;

            var dir = d / longueur;
            var nXZ = new Vector3(normaleMur.x, 0f, normaleMur.z);
            if (nXZ.sqrMagnitude < 1e-6f) return d;

            var n = nXZ.normalized;
            // On s'éloigne déjà du mur : aucun blocage.
            if (Vector3.Dot(dir, n) >= 0f) return d;

            float libre = Mathf.Clamp(distanceLibre, 0f, longueur);
            float avance = Mathf.Max(0f, libre - Mathf.Max(0f, margeContact));
            var reste = d - dir * libre;
            var glisse = reste - n * Vector3.Dot(reste, n);
            return dir * avance + glisse;
        }

        /// <summary>
        /// Calcule la correction horizontale ramenant la tête à l'intérieur des parois de la cabine.
        /// </summary>
        public static Vector3 CorrigerDansCabine(
            Vector3 posTete, Vector3 centreCabine, Quaternion rotCabine,
            Vector2 demiTailleInterieure, float rayon)
        {
            Vector3 local = Quaternion.Inverse(rotCabine) * (posTete - centreCabine);
            float maxX = Mathf.Max(0f, demiTailleInterieure.x - Mathf.Max(0f, rayon));
            float maxZ = Mathf.Max(0f, demiTailleInterieure.y - Mathf.Max(0f, rayon));
            float cx = Mathf.Clamp(local.x, -maxX, maxX);
            float cz = Mathf.Clamp(local.z, -maxZ, maxZ);
            if (cx == local.x && cz == local.z) return Vector3.zero;
            Vector3 corrMonde = rotCabine * new Vector3(cx - local.x, 0f, cz - local.z);
            corrMonde.y = 0f;
            return corrMonde;
        }
    }
}
