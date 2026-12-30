namespace CollisionPlaques.Simulation
{
    /// <summary>
    /// Lecture automatique de la progression (0 → 100 %), avec Pause pour comparer deux instants.
    /// Logique pure, sans MonoBehaviour ni allocation : testable en EditMode.
    /// </summary>
    public sealed class LecteurProgression
    {
        /// <summary>Durée d'une lecture complète de 0 à 100 % (secondes).</summary>
        public readonly float DureeSecondes;

        /// <summary>Vrai tant que la progression avance seule.</summary>
        public bool EnLecture { get; private set; }

        /// <summary>Progression courante (0–100).</summary>
        public float Pourcent { get; private set; }

        public LecteurProgression(float dureeSecondes)
        {
            DureeSecondes = dureeSecondes > 0.1f ? dureeSecondes : 0.1f;
        }

        /// <summary>Démarre la lecture ; repart de 0 si la fin était atteinte.</summary>
        public void Lire()
        {
            if (Pourcent >= 100f) Pourcent = 0f;
            EnLecture = true;
        }

        /// <summary>Fige la progression à l'instant courant.</summary>
        public void Pause() => EnLecture = false;

        /// <summary>Lecture ↔ Pause (action du bouton).</summary>
        public void Basculer()
        {
            if (EnLecture) Pause();
            else Lire();
        }

        /// <summary>Placement manuel (curseur, Recommencer) : met la lecture en pause.</summary>
        public void Placer(float pourcent)
        {
            Pourcent = pourcent < 0f ? 0f : (pourcent > 100f ? 100f : pourcent);
            EnLecture = false;
        }

        /// <summary>
        /// Fait avancer la lecture de dt secondes. Renvoie vrai si la progression a changé.
        /// La lecture s'arrête d'elle-même à 100 %.
        /// </summary>
        public bool Avancer(float dt)
        {
            if (!EnLecture || dt <= 0f) return false;
            Pourcent += 100f * dt / DureeSecondes;
            if (Pourcent >= 100f)
            {
                Pourcent = 100f;
                EnLecture = false;
            }
            return true;
        }
    }
}
