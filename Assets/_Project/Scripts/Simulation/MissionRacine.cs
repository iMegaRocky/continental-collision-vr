using System;
using UnityEngine;

namespace CollisionPlaques.Simulation
{
    public enum EtapeRacine { Prediction, AncienneBase, NouvelleBase, Bilan }

    /// <summary>
    /// Prédire la racine sous la base initiale, puis relever les profondeurs des deux
    /// bases depuis la même surface finale. Les calculs gardent leur précision en km.
    /// </summary>
    public sealed class MissionRacine
    {
        const float ToleranceKm = 0.05f; // demi-graduation du compteur de la cabine

        public EtapeRacine Etape { get; private set; }
        public float Prediction { get; private set; }
        public float EpaisseurInitialeKm { get; }
        public float ReliefKm { get; }
        public float RacineKm { get; }
        public float AncienneBaseKm => EpaisseurInitialeKm + ReliefKm;
        public float EpaisseurKm => AncienneBaseKm + RacineKm;
        public float EcartKm => Etape == EtapeRacine.Prediction ? 0f : Mathf.Abs(Prediction - RacineKm);
        public float Rapport => ReliefKm > 0f ? RacineKm / ReliefKm : 0f;

        // Éviter un segment parasite si l'arrondi flottant décale un rapport entier.
        public int NombreSegments => Rapport > 0f ? Mathf.Max(1, Mathf.CeilToInt(Rapport - 1e-5f)) : 0;

        /// <summary>Depuis la base initiale, une hauteur de relief par segment, puis le reste éventuel.</summary>
        public float LongueurSegmentKm(int index)
        {
            int nombre = NombreSegments;
            if (index < 0 || index >= nombre) return 0f;
            return index == nombre - 1 ? RacineKm - index * ReliefKm : ReliefKm;
        }

        public MissionRacine(CollisionModel modele, float epaisseurKm)
        {
            if (modele == null) throw new ArgumentNullException(nameof(modele));
            if (!(epaisseurKm > 0f) || float.IsInfinity(epaisseurKm))
                throw new ArgumentOutOfRangeException(nameof(epaisseurKm));

            // Évaluer l'axe à la fin de la collision sans faire avancer le modèle partagé.
            EpaisseurInitialeKm = epaisseurKm;
            float gain = epaisseurKm * (modele.Facteur(0f, 1f) - 1f);
            ReliefKm = gain * modele.FractionRelief;
            RacineKm = gain - ReliefKm;
            Recommencer();
        }

        public void Recommencer()
        {
            Etape = EtapeRacine.Prediction;
            Prediction = 0f;
        }

        public bool Predire(float estimationKm)
        {
            if (Etape != EtapeRacine.Prediction || !(estimationKm >= 0f && estimationKm <= EpaisseurInitialeKm))
                return false;
            Prediction = estimationKm;
            Etape = EtapeRacine.AncienneBase;
            return true;
        }

        /// <summary>Le contrôleur fournit la profondeur à l'arrêt, à 100 % de progression.</summary>
        public bool Mesurer(float profondeurKm)
        {
            if (Etape != EtapeRacine.AncienneBase && Etape != EtapeRacine.NouvelleBase) return false;
            bool ancienne = Etape == EtapeRacine.AncienneBase;
            float cible = ancienne ? AncienneBaseKm : EpaisseurKm;
            if (!(Mathf.Abs(profondeurKm - cible) <= ToleranceKm)) return false;
            Etape = ancienne ? EtapeRacine.NouvelleBase : EtapeRacine.Bilan;
            return true;
        }
    }
}
