using CollisionPlaques.Simulation;
using UnityEngine;

namespace CollisionPlaques.View
{
    /// <summary>
    /// Applique le modèle de collision aux couches des deux plaques (à placer sur l'objet « Coupe »).
    /// Au démarrage, chaque couche reçoit un pavé subdivisé en x, de même forme que le cube d'origine,
    /// avec les mêmes matériaux. Les sommets sont recalculés uniquement quand la progression change,
    /// à partir de leur position au repos : aucune déformation ne s'accumule.
    /// Hors mode Play, la scène garde ses cubes d'origine (état 0 %).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CoupeDeformation : MonoBehaviour
    {
        [Header("Commande provisoire (Inspector, mode Play)")]
        [Tooltip("0 % : plaques séparées · contact : joint fermé · 100 % : fin de collision")]
        [Range(0f, 100f)] [SerializeField] float progressionPourcent = 0f;

        [Header("Couches à déformer (enfants de cette coupe)")]
        [SerializeField] MeshFilter[] couches = new MeshFilter[0];

        [Header("Modèle qualitatif (mètres, échelle de la maquette)")]
        [SerializeField] float joint = 0.02f;
        [SerializeField] float epaisseurInitiale = 0.21f;
        [SerializeField] float longueurPlaque = 0.70f;
        [Tooltip("Largeur déformée de chaque côté du contact")]
        [SerializeField] float demiLargeurZone = 0.30f;
        [Tooltip("2 = croûte doublée au contact (cas de référence de la fiche : 40 → 80 km)")]
        [SerializeField] float facteurMax = 2f;
        [Tooltip("Progression (0–1) à laquelle le joint se ferme")]
        [Range(0.05f, 0.95f)] [SerializeField] float progressionContact = 0.30f;
        [Range(8, 128)] [SerializeField] int segments = 48;

        sealed class Couche
        {
            public MeshFilter Filtre;
            public Mesh MaillageOrigine;
            public Mesh Maillage;
            public Vector3[] Repos;    // sommets au repos, dans le repère de la coupe
            public Vector3[] Travail;  // sommets déformés, dans le repère de la couche
            public Matrix4x4 VersCouche;
        }

        CollisionModel _modele;
        Couche[] _couches;
        float _progressionAppliquee = -1f;

        /// <summary>Progression actuelle en pourcentage (0–100).</summary>
        public float ProgressionPourcent => progressionPourcent;

        /// <summary>Progression à laquelle les plaques se touchent, en pourcentage.</summary>
        public float ContactPourcent => progressionContact * 100f;

        /// <summary>Modèle utilisé (lecture des valeurs de relief et de racine).</summary>
        public CollisionModel Modele => _modele;

        /// <summary>
        /// Fixe la progression (0–100) et met la coupe à jour tout de suite,
        /// pour que le modèle (relief, racine) soit lisible juste après l'appel.
        /// </summary>
        public void DefinirProgression(float pourcent)
        {
            progressionPourcent = Mathf.Clamp(pourcent, 0f, 100f);
            if (_couches != null && progressionPourcent != _progressionAppliquee)
                Appliquer(progressionPourcent);
        }

        void Awake()
        {
            _modele = new CollisionModel(joint, epaisseurInitiale, longueurPlaque,
                demiLargeurZone, facteurMax, progressionContact);

            if (couches == null || couches.Length == 0)
                couches = GetComponentsInChildren<MeshFilter>();

            _couches = new Couche[couches.Length];
            Matrix4x4 versCoupe = transform.worldToLocalMatrix;
            for (int c = 0; c < couches.Length; c++)
            {
                var filtre = couches[c];
                var couche = new Couche { Filtre = filtre, MaillageOrigine = filtre.sharedMesh };
                couche.Maillage = ConstruirePave(segments, out Vector3[] sommets);
                couche.Maillage.name = filtre.name + " (déformable)";
                couche.Maillage.MarkDynamic();

                Matrix4x4 coucheVersCoupe = versCoupe * filtre.transform.localToWorldMatrix;
                couche.VersCouche = coucheVersCoupe.inverse;
                couche.Repos = new Vector3[sommets.Length];
                couche.Travail = new Vector3[sommets.Length];
                for (int i = 0; i < sommets.Length; i++)
                    couche.Repos[i] = coucheVersCoupe.MultiplyPoint3x4(sommets[i]);

                filtre.sharedMesh = couche.Maillage;
                _couches[c] = couche;
            }

            Appliquer(progressionPourcent);
        }

        void Update()
        {
            // Recalcul uniquement si la valeur a changé (aucune allocation).
            if (progressionPourcent != _progressionAppliquee)
                Appliquer(progressionPourcent);
        }

        void OnDestroy()
        {
            if (_couches == null) return;
            for (int c = 0; c < _couches.Length; c++)
            {
                var couche = _couches[c];
                if (couche.Filtre != null) couche.Filtre.sharedMesh = couche.MaillageOrigine;
                if (couche.Maillage != null) Destroy(couche.Maillage);
            }
        }

        void Appliquer(float pourcent)
        {
            _modele.Preparer(pourcent * 0.01f);
            for (int c = 0; c < _couches.Length; c++)
            {
                var couche = _couches[c];
                var repos = couche.Repos;
                var travail = couche.Travail;
                for (int i = 0; i < repos.Length; i++)
                {
                    Vector3 r = repos[i];
                    Vector2 d = _modele.Deformer(r.x, r.y);
                    travail[i] = couche.VersCouche.MultiplyPoint3x4(new Vector3(d.x, d.y, r.z));
                }
                couche.Maillage.SetVertices(travail);
                couche.Maillage.RecalculateNormals();
                couche.Maillage.RecalculateBounds();
            }
            _progressionAppliquee = pourcent;
        }

        /// <summary>
        /// Pavé unité (−0,5..0,5) subdivisé en x sur les faces avant, arrière, dessus et dessous,
        /// pour que le relief et la racine puissent se courber. Sommets dupliqués par face (arêtes nettes).
        /// </summary>
        static Mesh ConstruirePave(int nx, out Vector3[] sommets)
        {
            int parFace = (nx + 1) * 2;
            sommets = new Vector3[parFace * 4 + 8];
            var triangles = new int[(nx * 4 + 2) * 6];
            int iv = 0, it = 0;

            for (int face = 0; face < 4; face++)
            {
                int debut = iv;
                for (int i = 0; i <= nx; i++)
                {
                    float x = -0.5f + (float)i / nx;
                    switch (face)
                    {
                        case 0: // avant (−z)
                            sommets[iv++] = new Vector3(x, -0.5f, -0.5f);
                            sommets[iv++] = new Vector3(x, 0.5f, -0.5f);
                            break;
                        case 1: // arrière (+z)
                            sommets[iv++] = new Vector3(x, -0.5f, 0.5f);
                            sommets[iv++] = new Vector3(x, 0.5f, 0.5f);
                            break;
                        case 2: // dessus (+y)
                            sommets[iv++] = new Vector3(x, 0.5f, -0.5f);
                            sommets[iv++] = new Vector3(x, 0.5f, 0.5f);
                            break;
                        default: // dessous (−y)
                            sommets[iv++] = new Vector3(x, -0.5f, 0.5f);
                            sommets[iv++] = new Vector3(x, -0.5f, -0.5f);
                            break;
                    }
                }
                bool inverse = face == 1; // face arrière : orientation miroir
                for (int i = 0; i < nx; i++)
                {
                    int a = debut + 2 * i, b = a + 1, cc = a + 3, d = a + 2;
                    if (!inverse) { Tri(triangles, ref it, a, b, cc); Tri(triangles, ref it, a, cc, d); }
                    else { Tri(triangles, ref it, d, cc, b); Tri(triangles, ref it, d, b, a); }
                }
            }

            // Extrémités gauche (−x) et droite (+x)
            int g = iv;
            sommets[iv++] = new Vector3(-0.5f, -0.5f, 0.5f);
            sommets[iv++] = new Vector3(-0.5f, 0.5f, 0.5f);
            sommets[iv++] = new Vector3(-0.5f, 0.5f, -0.5f);
            sommets[iv++] = new Vector3(-0.5f, -0.5f, -0.5f);
            Tri(triangles, ref it, g, g + 1, g + 2); Tri(triangles, ref it, g, g + 2, g + 3);
            int dr = iv;
            sommets[iv++] = new Vector3(0.5f, -0.5f, -0.5f);
            sommets[iv++] = new Vector3(0.5f, 0.5f, -0.5f);
            sommets[iv++] = new Vector3(0.5f, 0.5f, 0.5f);
            sommets[iv++] = new Vector3(0.5f, -0.5f, 0.5f);
            Tri(triangles, ref it, dr, dr + 1, dr + 2); Tri(triangles, ref it, dr, dr + 2, dr + 3);

            var maillage = new Mesh();
            maillage.SetVertices(sommets);
            maillage.SetTriangles(triangles, 0);
            maillage.RecalculateNormals();
            maillage.RecalculateBounds();
            return maillage;
        }

        static void Tri(int[] t, ref int i, int a, int b, int c)
        {
            t[i++] = a; t[i++] = b; t[i++] = c;
        }
    }
}
