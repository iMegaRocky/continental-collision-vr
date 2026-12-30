using UnityEngine;

namespace CollisionPlaques.Simulation
{
    /// <summary>
    /// Instant A mémorisé pour le comparer à l'instant affiché (démonstration « arrêter à deux instants »).
    /// Lit le modèle tel qu'il est préparé au moment de l'appel. Logique pure, sans allocation.
    /// </summary>
    public sealed class InstantMemorise
    {
        public bool Actif { get; private set; }
        public float Pourcent { get; private set; }
        public float Relief { get; private set; }      // m de maquette, au contact
        public float Racine { get; private set; }      // m de maquette, au contact
        public float Croute { get; private set; }      // épaisseur totale sous le relief (m de maquette)
        public float Raccourcissement { get; private set; }

        /// <summary>Mémorise l'état du modèle (déjà préparé pour <paramref name="pourcent"/>).</summary>
        public void Memoriser(CollisionModel modele, float pourcent)
        {
            Actif = true;
            Pourcent = pourcent;
            Relief = modele.ReliefAuContact;
            Racine = modele.RacineAuContact;
            Croute = EpaisseurSousRelief(modele);
            Raccourcissement = modele.Raccourcissement;
        }

        public void Effacer() => Actif = false;

        /// <summary>Épaisseur de la croûte sous le point le plus haut (contact) pour la progression préparée.</summary>
        public static float EpaisseurSousRelief(CollisionModel modele)
            => modele.EpaisseurInitiale + modele.ReliefAuContact + modele.RacineAuContact;

        /// <summary>
        /// Valeur affichée : km réels si <paramref name="epaisseurReelleKm"/> &gt; 0
        /// (croûte initiale de cette épaisseur), sinon cm de maquette.
        /// </summary>
        public static float EnUnites(float metresMaquette, float epaisseurInitiale, float epaisseurReelleKm)
            => epaisseurReelleKm > 0f ? metresMaquette / epaisseurInitiale * epaisseurReelleKm : metresMaquette * 100f;
    }

    /// <summary>Contour d'une limite de la coupe (base, limite des couches, surface) déformé par le modèle.</summary>
    public static class ContourCoupe
    {
        /// <summary>
        /// Remplit <paramref name="sortie"/> avec la ligne horizontale de hauteur <paramref name="niveau"/>
        /// d'une plaque (cote = −1 gauche, +1 droite), du bord interne au bord externe, déformée à la
        /// progression préparée du modèle. Repère de la maquette : contact en x = 0, base en y = 0.
        /// </summary>
        public static void Ligne(CollisionModel modele, int cote, float niveau, Vector2[] sortie)
        {
            float demiJoint = 0.5f * modele.Joint;
            int n = sortie.Length;
            for (int i = 0; i < n; i++)
            {
                float u = demiJoint + modele.LongueurPlaque * (n == 1 ? 0f : (float)i / (n - 1));
                sortie[i] = modele.Deformer(cote * u, niveau);
            }
        }
    }
}
