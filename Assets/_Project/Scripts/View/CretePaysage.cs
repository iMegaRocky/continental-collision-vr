using CollisionPlaques.Simulation;
using UnityEngine;

namespace CollisionPlaques.View
{
    /// <summary>
    /// Crête du paysage reliée à la coupe : lit la progression de <see cref="CoupeDeformation"/>
    /// et déforme trois maillages pré-alloués (surface, face de coupe supérieure, face de coupe inférieure).
    /// Recalcul uniquement quand la progression change, sans allocation.
    /// </summary>
    public sealed class CretePaysage : MonoBehaviour
    {
        [SerializeField] CoupeDeformation coupe;

        [Header("Maillages (enfants)")]
        [SerializeField] MeshFilter surface;
        [SerializeField] MeshFilter faceSuperieure;
        [SerializeField] MeshFilter faceInferieure;

        [Header("Échelle du paysage")]
        [Tooltip("Mètres de paysage par mètre de maquette, à l'horizontale")]
        [SerializeField] float echelleX = 340f;
        [Tooltip("Mètres de paysage par mètre de maquette, à la verticale (exagération du relief)")]
        [SerializeField] float echelleY = 1000f;
        [SerializeField] float longueurCrete = 300f;
        [Tooltip("Hauteur de la limite croûte supérieure / inférieure (mètres de maquette)")]
        [SerializeField] float limiteCouches = 0.14f;
        [SerializeField, Range(8, 64)] int colonnesParPlaque = 32;
        [SerializeField, Range(4, 64)] int rangees = 30;
        [Tooltip("Préfixe des maillages générés (plusieurs crêtes peuvent coexister)")]
        [SerializeField] string prefixeNom = "Crete";

        public ProfilAscenseur Profil(float epaisseurKm) =>
            new ProfilAscenseur(coupe.Modele, limiteCouches, echelleY, epaisseurKm);

        CollisionModel _modele;
        Vector3[] _reposSurface, _surface, _reposSup, _sup, _reposInf, _inf;
        float[] _enveloppe;               // enveloppe de chaque sommet de surface
        Mesh _mSurface, _mSup, _mInf;
        float _appliquee = -1f;

        void Start()
        {
            if (coupe == null) coupe = FindAnyObjectByType<CoupeDeformation>();
            _modele = coupe.Modele;
            Construire(_modele.Joint, _modele.EpaisseurInitiale, _modele.LongueurPlaque, true);
            Appliquer(coupe.ProgressionPourcent);
        }

        void LateUpdate()
        {
            // Même progression que la coupe ; rien à faire si elle n'a pas changé.
            float p = coupe.ProgressionPourcent;
            if (p != _appliquee) Appliquer(p);
        }

        void OnDestroy()
        {
            if (_mSurface != null) Destroy(_mSurface);
            if (_mSup != null) Destroy(_mSup);
            if (_mInf != null) Destroy(_mInf);
        }

        void Appliquer(float pourcent)
        {
            _modele.Preparer(pourcent * 0.01f);
            for (int i = 0; i < _reposSurface.Length; i++)
            {
                Vector3 r = _reposSurface[i];
                _surface[i] = PaysageCrete.Deformer(_modele, r.x, r.y, r.z, echelleX, echelleY, _enveloppe[i]);
            }
            float e0 = PaysageCrete.Enveloppe(0f);
            for (int i = 0; i < _reposSup.Length; i++)
            {
                Vector3 r = _reposSup[i];
                _sup[i] = PaysageCrete.Deformer(_modele, r.x, r.y, 0f, echelleX, echelleY, e0);
            }
            for (int i = 0; i < _reposInf.Length; i++)
            {
                Vector3 r = _reposInf[i];
                _inf[i] = PaysageCrete.Deformer(_modele, r.x, r.y, 0f, echelleX, echelleY, e0);
            }
            _mSurface.SetVertices(_surface);
            _mSurface.RecalculateNormals();
            _mSurface.RecalculateBounds();
            _mSup.SetVertices(_sup);
            _mSup.RecalculateBounds();
            _mInf.SetVertices(_inf);
            _mInf.RecalculateBounds();
            _appliquee = pourcent;
        }

        /// <summary>
        /// Construit les maillages au repos (0 %). Appelé au démarrage (maillages dynamiques)
        /// et par l'outil d'édition pour afficher la crête hors mode Play.
        /// </summary>
        public void Construire(float joint, float epaisseur, float longueurPlaque, bool dynamique)
        {
            float demiJoint = 0.5f * joint;
            int nx = colonnesParPlaque, nz = rangees;

            // --- Surface : deux plaques (dessus) + flancs internes du joint ---
            int dessus = 2 * (nx + 1) * (nz + 1);
            int flancs = 2 * 2 * (nz + 1);
            _reposSurface = new Vector3[dessus + flancs];
            _enveloppe = new float[_reposSurface.Length];
            var tri = new int[(2 * nx * nz + 2 * nz) * 6];
            int iv = 0, it = 0;
            for (int cote = -1; cote <= 1; cote += 2)
            {
                int debut = iv;
                for (int k = 0; k <= nz; k++)
                {
                    float t = (float)k / nz;
                    for (int i = 0; i <= nx; i++)
                    {
                        float u = demiJoint + longueurPlaque * i / nx;
                        _enveloppe[iv] = PaysageCrete.Enveloppe(t);
                        _reposSurface[iv++] = new Vector3(cote * u, epaisseur, t * longueurCrete);
                    }
                }
                for (int k = 0; k < nz; k++)
                    for (int i = 0; i < nx; i++)
                    {
                        int a = debut + k * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                        if (cote > 0) { Quad(tri, ref it, a, c, d, b); }
                        else { Quad(tri, ref it, a, b, d, c); }
                    }
            }
            // Flancs du joint (visibles avant le contact) : du bas (y = 0) au dessus.
            for (int cote = -1; cote <= 1; cote += 2)
            {
                int debut = iv;
                for (int k = 0; k <= nz; k++)
                {
                    float t = (float)k / nz;
                    for (int j = 0; j < 2; j++)
                    {
                        _enveloppe[iv] = PaysageCrete.Enveloppe(t);
                        _reposSurface[iv++] = new Vector3(cote * demiJoint, j == 0 ? 0f : epaisseur, t * longueurCrete);
                    }
                }
                for (int k = 0; k < nz; k++)
                {
                    int a = debut + 2 * k, b = a + 1, c = a + 2, d = a + 3;
                    if (cote > 0) Quad(tri, ref it, a, c, d, b); else Quad(tri, ref it, a, b, d, c);
                }
            }
            _surface = (Vector3[])_reposSurface.Clone();
            _mSurface = NouveauMaillage(prefixeNom + "_Surface", _surface, tri, dynamique);
            _mSurface.RecalculateNormals();

            // --- Faces de coupe (z = 0, tournées vers −z) ---
            _reposSup = FaceRepos(demiJoint, longueurPlaque, nx, limiteCouches, epaisseur, out int[] triSup);
            _reposInf = FaceRepos(demiJoint, longueurPlaque, nx, 0f, limiteCouches, out int[] triInf);
            _sup = (Vector3[])_reposSup.Clone();
            _inf = (Vector3[])_reposInf.Clone();
            for (int i = 0; i < _sup.Length; i++) _sup[i] = Echelle(_reposSup[i]);
            for (int i = 0; i < _inf.Length; i++) _inf[i] = Echelle(_reposInf[i]);
            for (int i = 0; i < _surface.Length; i++) _surface[i] = Echelle(_reposSurface[i]);
            _mSurface.SetVertices(_surface);
            _mSurface.RecalculateNormals();
            _mSurface.RecalculateBounds();
            _mSup = NouveauMaillage(prefixeNom + "_FaceSuperieure", _sup, triSup, dynamique);
            _mInf = NouveauMaillage(prefixeNom + "_FaceInferieure", _inf, triInf, dynamique);
            // Les UV restent attachés aux roches au repos, même pendant le raccourcissement.
            UvStrates(_mSup, _sup);
            UvStrates(_mInf, _inf);
            NormalesVersAvant(_mSup);
            NormalesVersAvant(_mInf);

            surface.sharedMesh = _mSurface;
            faceSuperieure.sharedMesh = _mSup;
            faceInferieure.sharedMesh = _mInf;
        }

        /// <summary>Maillages construits (pour l'enregistrement en asset par l'outil d'édition).</summary>
        public Mesh[] Maillages => new[] { _mSurface, _mSup, _mInf };

        Vector3 Echelle(Vector3 r) => new Vector3(r.x * echelleX, r.y * echelleY, r.z);

        static Vector3[] FaceRepos(float demiJoint, float longueur, int nx, float yBas, float yHaut, out int[] tri)
        {
            var s = new Vector3[2 * (nx + 1) * 2];
            tri = new int[2 * nx * 6];
            int iv = 0, it = 0;
            for (int cote = -1; cote <= 1; cote += 2)
            {
                int debut = iv;
                for (int i = 0; i <= nx; i++)
                {
                    float x = cote * (demiJoint + longueur * i / nx);
                    s[iv++] = new Vector3(x, yBas, 0f);
                    s[iv++] = new Vector3(x, yHaut, 0f);
                }
                for (int i = 0; i < nx; i++)
                {
                    int a = debut + 2 * i, b = a + 1, c = a + 2, d = a + 3;
                    if (cote > 0) Quad(tri, ref it, a, b, d, c); else Quad(tri, ref it, a, c, d, b);
                }
            }
            return s;
        }

        static Mesh NouveauMaillage(string nom, Vector3[] sommets, int[] tri, bool dynamique)
        {
            var m = new Mesh { name = nom };
            if (dynamique) m.MarkDynamic();
            m.SetVertices(sommets);
            m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }

        static void UvStrates(Mesh face, Vector3[] repos)
        {
            var uv = new Vector2[repos.Length];
            for (int i = 0; i < uv.Length; i++)
                uv[i] = new Vector2(repos[i].x / 8f, i % 2);
            face.uv = uv;
        }

        static void NormalesVersAvant(Mesh m)
        {
            var n = new Vector3[m.vertexCount];
            for (int i = 0; i < n.Length; i++) n[i] = Vector3.back;
            m.SetNormals(n);
        }

        static void Quad(int[] t, ref int i, int a, int b, int c, int d)
        {
            t[i++] = a; t[i++] = b; t[i++] = c;
            t[i++] = a; t[i++] = c; t[i++] = d;
        }
    }
}
