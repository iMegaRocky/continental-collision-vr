using UnityEngine;

namespace CollisionPlaques.Simulation
{
    /// <summary>
    /// Passage de la coupe (maquette) au paysage, sans MonoBehaviour.
    /// Le paysage réutilise le même <see cref="CollisionModel"/> que la coupe, donc la même progression :
    /// pas de relief avant le contact, puis crête et racine qui grandissent ensemble.
    ///
    /// Repère du paysage : x perpendiculaire à la crête (contact en x = 0), y vertical,
    /// z le long de la crête (z = 0 sur la face de coupe tournée vers le belvédère).
    /// Les échelles x et y sont différentes : le relief est exagéré verticalement pour rester lisible.
    /// </summary>
    public static class PaysageCrete
    {
        /// <summary>
        /// Variation de la hauteur le long de la crête (t = 0 sur la face de coupe, 1 à l'extrémité) :
        /// quelques sommets et cols, puis un abaissement vers l'extrémité pour se fondre dans le lointain.
        /// </summary>
        public static float Enveloppe(float t)
        {
            t = Mathf.Clamp01(t);
            float sommets = 1f + 0.18f * Mathf.Sin(t * 9f) + 0.10f * Mathf.Sin(t * 23f + 1.3f);
            float extremite = 1f - 0.55f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, t));
            // La face mesurée doit coïncider avec la maquette et le contour A.
            return sommets * extremite / (1f + 0.10f * Mathf.Sin(1.3f));
        }

        /// <summary>
        /// Position déformée d'un point du paysage.
        /// xMaquette, yMaquette : position au repos dans le repère de la coupe (mètres de maquette,
        /// y mesuré depuis la base initiale de la croûte) ; z : position le long de la crête (m).
        /// Le modèle doit avoir été préparé (<see cref="CollisionModel.Preparer"/>) pour la progression voulue.
        /// </summary>
        public static Vector3 Deformer(CollisionModel modele, float xMaquette, float yMaquette, float z,
            float echelleX, float echelleY, float enveloppe)
        {
            Vector2 d = modele.Deformer(xMaquette, yMaquette);
            // Le raccourcissement horizontal est le même partout ; l'épaississement vertical suit l'enveloppe.
            float y = yMaquette + enveloppe * (d.y - yMaquette);
            return new Vector3(d.x * echelleX, y * echelleY, z);
        }
    }
}
