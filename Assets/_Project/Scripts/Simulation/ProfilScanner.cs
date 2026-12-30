using UnityEngine;

namespace CollisionPlaques.Simulation
{
    /// <summary>Coupe locale de la croûte. Les épaisseurs sont positives, les abscisses signées.</summary>
    public readonly struct Carotte
    {
        public readonly float AbscisseKm, Pourcent, ReliefKm, RacineKm, EpaisseurKm, SuperieureKm;
        public float InferieureKm => EpaisseurKm - SuperieureKm;

        public Carotte(float x, float progression, float relief, float racine, float epaisseur, float superieure)
        {
            AbscisseKm = x;
            Pourcent = progression * 100f;
            ReliefKm = relief;
            RacineKm = racine;
            EpaisseurKm = epaisseur;
            SuperieureKm = superieure;
        }
    }

    /// <summary>
    /// Un site suit la matière, du bord interne (0) à l'extérieur de la zone déformée (±1).
    /// On convertit l'abscisse affichée en site au moment du geste. La lecture suit ensuite
    /// la même colonne de roche, même quand le raccourcissement déplace son centre.
    /// </summary>
    public sealed class ProfilScanner
    {
        readonly CollisionModel _modele;
        readonly float _rayon, _kmParMetre, _limite;
        public readonly float InitialeKm, MaximumKm, DemiEcranKm, Flanc;
        public float Contact => _modele.ProgressionContact;
        public float Progression => _modele.Progression;
        public float BaseMinKm => -(MaximumKm - InitialeKm) * (1f - _modele.FractionRelief);

        public ProfilScanner(CollisionModel modele, float epaisseurKm, float limiteCouches)
        {
            _modele = modele;
            InitialeKm = epaisseurKm;
            MaximumKm = modele.FacteurMax * epaisseurKm;
            _kmParMetre = epaisseurKm / modele.EpaisseurInitiale;
            _limite = Mathf.Clamp(limiteCouches, 0, modele.EpaisseurInitiale);
            _rayon = Mathf.Min(modele.LongueurPlaque, 1.4f * modele.DemiLargeurZone);
            DemiEcranKm = (_rayon + 0.5f * modele.Joint) * _kmParMetre;
            Flanc = Mathf.Min(1f, modele.DemiLargeurZone * 0.5f / _rayon);
        }

        // Les deux bords sont distincts avant le contact. Aucun forage dans le vide.
        public float Site(float abscisseNormalisee)
        {
            float cible = Mathf.Abs(abscisseNormalisee) * DemiEcranKm / _kmParMetre;
            float bord = _modele.Joint * 0.5f;
            if (cible <= _modele.Deformer(bord, 0).x) return abscisseNormalisee < 0 ? -0.000001f : 0f;
            float debut = 0, fin = 1;
            for (int i = 0; i < 15; i++)
            {
                float milieu = (debut + fin) * 0.5f;
                if (_modele.Deformer(bord + milieu * _rayon, 0).x < cible) debut = milieu;
                else fin = milieu;
            }
            return Mathf.Sign(abscisseNormalisee) * fin;
        }

        public Carotte Prelever(float site) => Colonne(Mathf.Abs(site), site < 0 ? -1 : 1);

        public Carotte Colonne(float distance, int cote)
        {
            float x = cote * (0.5f * _modele.Joint + _rayon * Mathf.Clamp01(distance));
            Vector2 bas = _modele.Deformer(x, 0);
            float haut = _modele.Deformer(x, _modele.EpaisseurInitiale).y;
            float limite = _modele.Deformer(x, _limite).y;
            return new Carotte(bas.x * _kmParMetre, Progression,
                (haut - _modele.EpaisseurInitiale) * _kmParMetre, -bas.y * _kmParMetre,
                (haut - bas.y) * _kmParMetre, (haut - limite) * _kmParMetre);
        }

        // Le facteur est affine après le contact. Les extrémités suffisent pour tracer
        // les trois courbes temporelles sans déplacer le curseur de la scène.
        public Vector3 Courbes(float site, float progression)
        {
            float avancee = Mathf.InverseLerp(Contact, 1f, progression);
            float facteur = _modele.Facteur(Mathf.Clamp01(Mathf.Abs(site)) * _rayon, avancee);
            float gain = (facteur - 1f) * InitialeKm;
            float relief = gain * _modele.FractionRelief;
            return new Vector3(relief, gain - relief, InitialeKm + gain);
        }
    }

    /// <summary>Trois prélèvements indépendants du modèle vivant, du plus ancien au plus récent.</summary>
    public sealed class PlateauCarottes
    {
        public const int Capacite = 3;
        readonly Carotte[] _carottes = new Carotte[Capacite];
        public int Nombre { get; private set; }
        public Carotte this[int index] => _carottes[index];
        public void Vider() => Nombre = 0;
        public void Ranger(Carotte valeur)
        {
            if (Nombre == Capacite)
            {
                for (int i = 1; i < Nombre; i++) _carottes[i - 1] = _carottes[i];
                Nombre--;
            }
            _carottes[Nombre++] = valeur;
        }
    }
}
