using UnityEngine;

namespace CollisionPlaques.Simulation
{
    public enum ExperienceAiry { Equilibre, Densites, Collisions, Erosion }

    /// <summary>Une colonne verticale de section unitaire, du sommet au niveau de compensation.</summary>
    public readonly struct ColonneAiry
    {
        public readonly float ReliefKm, RacineKm, EpaisseurKm, Raccourcissement, MasseKtParM2;
        public float Rapport => ReliefKm > 0f ? RacineKm / ReliefKm : 0f;

        internal ColonneAiry(float initiale, float profondeur, float relief, float racine,
            float densiteCroute, float densiteManteau, float raccourcissement)
        {
            ReliefKm = relief;
            RacineKm = racine;
            EpaisseurKm = initiale + relief + racine;
            Raccourcissement = raccourcissement;
            // Profondeur mesurée depuis la surface de départ pour les deux colonnes.
            float manteau = profondeur - initiale - racine;
            MasseKtParM2 = (EpaisseurKm * densiteCroute + manteau * densiteManteau) / 1000f;
        }
    }

    /// <summary>Les quatre expériences ont leurs propres réglages. Aucune écriture sur le modèle de la scène.</summary>
    public sealed class LaboratoireIsostasie
    {
        public const float Croute = 2750f, Manteau = 3300f;
        readonly CollisionModel _profil;
        readonly ColonneAiry _finale;
        readonly float _gain;
        float _hauteur, _ablation = 3f;
        bool _reglerManteau, _reglerA, _rebond;

        public ExperienceAiry Experience { get; private set; }
        public ColonneAiry A { get; private set; }
        public ColonneAiry B { get; private set; }
        public float InitialeKm { get; }
        public float CompensationKm { get; }
        public float DensiteCroute { get; private set; } = 2950f;
        public float DensiteManteau { get; private set; } = Manteau;
        public float ProgressionA { get; private set; } = 65f;
        public float ProgressionB { get; private set; } = 100f;
        public float EcartMasse => B.MasseKtParM2 - A.MasseKtParM2;
        public bool Equilibre => Mathf.Abs(EcartMasse) < 0.001f;
        public float RebondKm => _rebond ? _ablation * Croute / Manteau : 0f;
        public float ContactPourcent => _profil.ProgressionContact * 100f;

        public bool OptionActive => Experience switch
        {
            ExperienceAiry.Densites => _reglerManteau,
            ExperienceAiry.Collisions => _reglerA,
            ExperienceAiry.Erosion => _rebond,
            _ => Equilibre
        };

        public float Valeur => Experience switch
        {
            ExperienceAiry.Densites => _reglerManteau ? DensiteManteau : DensiteCroute,
            ExperienceAiry.Collisions => _reglerA ? ProgressionA : ProgressionB,
            ExperienceAiry.Erosion => _ablation,
            _ => _hauteur
        };

        public float Minimum => Experience == ExperienceAiry.Densites ? (_reglerManteau ? 3150f : 2500f) : 0f;
        public float Maximum => Experience switch
        {
            ExperienceAiry.Densites => _reglerManteau ? 3600f : 3000f,
            ExperienceAiry.Collisions => 100f,
            // L'ablation s'arrête avant d'entamer la croûte sous la surface de référence.
            ExperienceAiry.Erosion => Mathf.Floor(_finale.ReliefKm * 10f) / 10f,
            _ => _gain
        };
        public float Pas => Experience == ExperienceAiry.Densites ? 25f :
            Experience == ExperienceAiry.Collisions ? 1f : 0.1f;

        public LaboratoireIsostasie(CollisionModel modele, float initialeKm)
        {
            _profil = new CollisionModel(modele.Joint, modele.EpaisseurInitiale, modele.LongueurPlaque,
                modele.DemiLargeurZone, modele.FacteurMax, modele.ProgressionContact, Croute, Manteau);
            InitialeKm = initialeKm;
            _gain = initialeKm * (_profil.FacteurMax - 1f);
            // Toujours sous la base la plus profonde, même si tout le gain forme une racine.
            CompensationKm = initialeKm + _gain + 10f;
            _finale = Collision(100f);
            _ablation = Mathf.Min(_ablation, Mathf.Floor(_finale.ReliefKm * 10f) / 10f);
            _hauteur = _gain * 0.5f;
            Choisir(ExperienceAiry.Equilibre);
        }

        public void Choisir(ExperienceAiry experience)
        {
            Experience = experience;
            Calculer();
        }

        public void Regler(float valeur)
        {
            if (float.IsNaN(valeur)) return;
            float v = Mathf.Clamp(Mathf.Round(valeur / Pas) * Pas, Minimum, Maximum);
            switch (Experience)
            {
                case ExperienceAiry.Equilibre:
                    // Au dixième le plus proche, placer exactement la colonne à l'équilibre.
                    _hauteur = Mathf.Abs(v - _finale.ReliefKm) <= Pas * 0.5f ? _finale.ReliefKm : v;
                    break;
                case ExperienceAiry.Densites:
                    if (_reglerManteau) DensiteManteau = v;
                    else DensiteCroute = v;
                    break;
                case ExperienceAiry.Collisions:
                    if (_reglerA) ProgressionA = v;
                    else ProgressionB = v;
                    break;
                case ExperienceAiry.Erosion:
                    _ablation = v;
                    break;
            }
            Calculer();
        }

        public void Basculer()
        {
            switch (Experience)
            {
                case ExperienceAiry.Equilibre: _hauteur = Equilibre ? _gain * 0.5f : _finale.ReliefKm; break;
                case ExperienceAiry.Densites: _reglerManteau = !_reglerManteau; break;
                case ExperienceAiry.Collisions: _reglerA = !_reglerA; break;
                case ExperienceAiry.Erosion: _rebond = !_rebond; break;
            }
            Calculer();
        }

        public void Reinitialiser()
        {
            switch (Experience)
            {
                case ExperienceAiry.Equilibre: _hauteur = _gain * 0.5f; break;
                case ExperienceAiry.Densites:
                    _reglerManteau = false;
                    DensiteCroute = 2950f;
                    DensiteManteau = Manteau;
                    break;
                case ExperienceAiry.Collisions:
                    _reglerA = false;
                    ProgressionA = 65f;
                    ProgressionB = 100f;
                    break;
                case ExperienceAiry.Erosion:
                    _rebond = false;
                    _ablation = Mathf.Min(3f, Maximum);
                    break;
            }
            Calculer();
        }

        ColonneAiry Collision(float progression)
        {
            _profil.Preparer(progression * 0.01f);
            float km = InitialeKm / _profil.EpaisseurInitiale;
            return new ColonneAiry(InitialeKm, CompensationKm, _profil.ReliefAuContact * km,
                _profil.RacineAuContact * km, Croute, Manteau, _profil.Raccourcissement);
        }

        void Calculer()
        {
            A = _finale;
            switch (Experience)
            {
                case ExperienceAiry.Equilibre:
                    A = new ColonneAiry(InitialeKm, CompensationKm, 0f, 0f, Croute, Manteau, 0f);
                    B = new ColonneAiry(InitialeKm, CompensationKm, _hauteur, _gain - _hauteur,
                        Croute, Manteau, _finale.Raccourcissement);
                    break;
                case ExperienceAiry.Densites:
                    float racine = _gain * DensiteCroute / DensiteManteau;
                    B = new ColonneAiry(InitialeKm, CompensationKm, _gain - racine, racine,
                        DensiteCroute, DensiteManteau, _finale.Raccourcissement);
                    break;
                case ExperienceAiry.Collisions:
                    A = Collision(ProgressionA);
                    B = Collision(ProgressionB);
                    break;
                case ExperienceAiry.Erosion:
                    B = new ColonneAiry(InitialeKm, CompensationKm, A.ReliefKm - _ablation + RebondKm,
                        A.RacineKm - RebondKm, Croute, Manteau, A.Raccourcissement);
                    break;
            }
        }
    }
}
