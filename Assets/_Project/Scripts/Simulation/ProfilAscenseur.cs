using UnityEngine;

namespace CollisionPlaques.Simulation
{
    public enum ArretGeologique { Surface, Limite, Racine }

    /// <summary>Ordonnées en mètres de scène depuis la base initiale, à la verticale du contact.
    /// Avant le contact, on lit le bord interne des deux blocs, de même hauteur.</summary>
    public readonly struct ProfilAscenseur
    {
        public readonly float Surface, Limite, Base;
        readonly float _kmParMetre;

        public ProfilAscenseur(CollisionModel modele, float limite, float echelleY, float epaisseurKm)
        {
            float h = modele.EpaisseurInitiale;
            Surface = (h + modele.ReliefAuContact) * echelleY;
            Limite = modele.Deformer(0.5f * modele.Joint, limite).y * echelleY;
            Base = -modele.RacineAuContact * echelleY;
            _kmParMetre = epaisseurKm / (h * echelleY);
        }

        public float Niveau(ArretGeologique arret) => arret == ArretGeologique.Surface ? Surface :
            arret == ArretGeologique.Limite ? Limite : Base;

        // Valeur signée si le relief s'abaisse sous la cabine pendant une comparaison.
        public float ProfondeurKm(float niveau) => (Surface - niveau) * _kmParMetre;

        /// <summary>Niveau en mètres de scène pour une distance en km sous la base initiale.</summary>
        public float SousBaseInitiale(float km) => -km / _kmParMetre;
    }

    /// <summary>Trajet indépendant de la progression. Seule une commande déclenche un déplacement.</summary>
    public struct TrajetVertical
    {
        public float Niveau { get; private set; }
        public float Cible { get; private set; }
        public bool EnMouvement => Niveau != Cible;

        public void Aller(float niveau, bool instantane)
        {
            Cible = niveau;
            if (instantane) Niveau = niveau;
        }

        public void Arreter() => Cible = Niveau;

        public void Avancer(float vitesse, float secondes)
        {
            Niveau = Mathf.MoveTowards(Niveau, Cible, Mathf.Max(0f, vitesse) * Mathf.Max(0f, secondes));
        }
    }
}
