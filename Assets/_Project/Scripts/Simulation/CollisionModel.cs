using UnityEngine;

namespace CollisionPlaques.Simulation
{
    /// <summary>
    /// Modèle qualitatif de collision entre deux plaques continentales, sans MonoBehaviour.
    ///
    /// Progression p ∈ [0, 1] :
    ///  - de 0 à <see cref="ProgressionContact"/> : les plaques avancent en bloc et le joint se ferme ;
    ///  - de <see cref="ProgressionContact"/> à 1 : raccourcissement horizontal concentré près du contact.
    ///    La surface de la coupe est conservée (épaisseur × largeur constante) et l'épaississement
    ///    se partage entre relief (vers le haut) et racine (vers le bas) selon l'isostasie d'Airy.
    ///
    /// Repère : x horizontal (contact en x = 0), y vertical (base initiale de la croûte en y = 0).
    /// Le calcul ne dépend que de p : une même valeur donne toujours la même coupe,
    /// en avançant comme en reculant. Aucune allocation après le constructeur.
    /// </summary>
    public sealed class CollisionModel
    {
        public readonly float Joint;               // largeur du joint initial (m)
        public readonly float EpaisseurInitiale;   // épaisseur initiale de la croûte H0 (m)
        public readonly float LongueurPlaque;      // longueur d'une plaque (m)
        public readonly float DemiLargeurZone;     // largeur de la zone déformée de chaque côté du contact (m)
        public readonly float FacteurMax;          // épaississement maximal au contact (2 = croûte doublée)
        public readonly float ProgressionContact;  // valeur de p à laquelle le joint est fermé
        public readonly float FractionRelief;      // part de l'épaississement qui forme le relief

        const int Echantillons = 128;
        readonly float[] _xProfil = new float[Echantillons + 1]; // position déformée de chaque échantillon
        readonly float _pas;
        float _progression = -1f;
        float _avancee;   // phase 2 (0..1) pour la progression préparée

        public CollisionModel(float joint, float epaisseurInitiale, float longueurPlaque,
            float demiLargeurZone, float facteurMax, float progressionContact,
            float densiteCroute = 2750f, float densiteManteau = 3300f)
        {
            Joint = Mathf.Max(0f, joint);
            EpaisseurInitiale = Mathf.Max(1e-4f, epaisseurInitiale);
            LongueurPlaque = Mathf.Max(1e-3f, longueurPlaque);
            DemiLargeurZone = Mathf.Max(1e-3f, demiLargeurZone);
            FacteurMax = Mathf.Max(1f, facteurMax);
            ProgressionContact = Mathf.Clamp(progressionContact, 0.01f, 0.99f);
            // Airy : racine / relief = ρc / (ρm − ρc) ⇒ relief = ΔH × (ρm − ρc) / ρm
            FractionRelief = Mathf.Clamp01((densiteManteau - densiteCroute) / densiteManteau);
            _pas = LongueurPlaque / Echantillons;
            Preparer(0f);
        }

        /// <summary>Progression actuellement préparée (0..1).</summary>
        public float Progression => _progression;

        /// <summary>Avancée de la phase de raccourcissement (0 avant le contact, 1 en fin de collision).</summary>
        public float Avancee => _avancee;

        /// <summary>
        /// Prépare le profil horizontal pour la progression p. À appeler une fois par changement de p,
        /// avant les appels à <see cref="Deformer"/>.
        /// </summary>
        public void Preparer(float p)
        {
            p = Mathf.Clamp01(p);
            if (p == _progression) return;
            _progression = p;
            _avancee = p <= ProgressionContact ? 0f : (p - ProgressionContact) / (1f - ProgressionContact);

            // X(u) = ∫₀ᵘ dt / f(t) : la largeur se réduit là où la croûte s'épaissit (surface conservée).
            _xProfil[0] = 0f;
            float precedent = 1f / Facteur(0f, _avancee);
            for (int i = 1; i <= Echantillons; i++)
            {
                float courant = 1f / Facteur(i * _pas, _avancee);
                _xProfil[i] = _xProfil[i - 1] + 0.5f * (precedent + courant) * _pas;
                precedent = courant;
            }
        }

        /// <summary>
        /// Facteur d'épaississement à la distance u du contact (mesurée sur la plaque au moment du contact).
        /// Cloche en cos² : maximal au contact, nul au-delà de la zone déformée.
        /// </summary>
        public float Facteur(float u, float avancee)
        {
            if (u >= DemiLargeurZone) return 1f;
            float c = Mathf.Cos(0.5f * Mathf.PI * Mathf.Max(0f, u) / DemiLargeurZone);
            return 1f + avancee * (FacteurMax - 1f) * c * c;
        }

        /// <summary>
        /// Déforme un point de la coupe au repos (x : position horizontale, y : hauteur au-dessus de la base).
        /// Le côté (plaque gauche ou droite) est donné par le signe de x.
        /// </summary>
        public Vector2 Deformer(float x, float y)
        {
            float cote = x < 0f ? -1f : 1f;
            float demiJoint = 0.5f * Joint;
            float distance = Mathf.Abs(x);

            if (_progression <= ProgressionContact)
            {
                // Phase 1 : translation rigide, le joint se ferme exactement à p = ProgressionContact.
                float fermeture = demiJoint * (_progression / ProgressionContact);
                return new Vector2(cote * (distance - fermeture), y);
            }

            // Phase 2 : u = distance au contact, les bords internes restent collés en x = 0.
            float u = Mathf.Max(0f, distance - demiJoint);
            float f = Facteur(u, _avancee);
            float xDeforme = cote * ProfilX(u);
            float surepaisseur = EpaisseurInitiale * (f - 1f);
            // La base descend de (1 − fraction) ΔH (racine), le sommet monte de fraction × ΔH (relief).
            float yDeforme = -(1f - FractionRelief) * surepaisseur + y * f;
            return new Vector2(xDeforme, yDeforme);
        }

        /// <summary>Relief au-dessus du niveau initial au contact (m) pour la progression préparée.</summary>
        public float ReliefAuContact => FractionRelief * EpaisseurInitiale * (Facteur(0f, _avancee) - 1f);

        /// <summary>Profondeur de la racine sous la base initiale au contact (m) pour la progression préparée.</summary>
        public float RacineAuContact => (1f - FractionRelief) * EpaisseurInitiale * (Facteur(0f, _avancee) - 1f);

        /// <summary>
        /// Raccourcissement horizontal de la zone déformée (0 à 1) pour la progression préparée :
        /// 1 − largeur actuelle / largeur au moment du contact. 0 avant le contact.
        /// </summary>
        public float Raccourcissement
        {
            get
            {
                float d = Mathf.Min(DemiLargeurZone, LongueurPlaque);
                return 1f - ProfilX(d) / d;
            }
        }

        float ProfilX(float u)
        {
            float t = u / _pas;
            if (t >= Echantillons)
                return _xProfil[Echantillons] + (u - LongueurPlaque); // hors zone : f = 1
            int i = (int)t;
            float a = t - i;
            return _xProfil[i] + (_xProfil[i + 1] - _xProfil[i]) * a;
        }
    }
}
