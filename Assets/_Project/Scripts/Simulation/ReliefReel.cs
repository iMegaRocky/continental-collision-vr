using System;
using UnityEngine;

namespace CollisionPlaques.Simulation
{
    /// <summary>
    /// Relief réel (grille d'altitudes exportée de BlenderGIS) dans le repère de la scène :
    /// +z = est, +x = sud, origine au poste (Kala Patthar). Logique pure, testable sans MonoBehaviour.
    /// Format : int32 nx, int32 nz, float32 cellule, x0, z0, altitudeOrigine, puis nx*nz int16 (m).
    /// </summary>
    public sealed class ReliefReel
    {
        public int Nx { get; }
        public int Nz { get; }
        public float Cellule { get; }
        public float X0 { get; }
        public float Z0 { get; }
        /// <summary>Altitude réelle (m) du terrain naturel à l'origine de la scène.</summary>
        public float AltitudeOrigine { get; }

        readonly short[] _h;

        public ReliefReel(byte[] donnees)
        {
            if (donnees == null || donnees.Length < 24) throw new ArgumentException("Grille d'altitudes vide");
            Nx = BitConverter.ToInt32(donnees, 0);
            Nz = BitConverter.ToInt32(donnees, 4);
            Cellule = BitConverter.ToSingle(donnees, 8);
            X0 = BitConverter.ToSingle(donnees, 12);
            Z0 = BitConverter.ToSingle(donnees, 16);
            AltitudeOrigine = BitConverter.ToSingle(donnees, 20);
            if (donnees.Length < 24 + Nx * Nz * 2) throw new ArgumentException("Grille d'altitudes tronquée");
            _h = new short[Nx * Nz];
            Buffer.BlockCopy(donnees, 24, _h, 0, Nx * Nz * 2);
        }

        public float XMax => X0 + (Nx - 1) * Cellule;
        public float ZMax => Z0 + (Nz - 1) * Cellule;

        public bool Contient(float x, float z) => x >= X0 && x <= XMax && z >= Z0 && z <= ZMax;

        /// <summary>Altitude réelle (m) au point (x, z), interpolée ; bornée aux limites de la grille.</summary>
        public float Altitude(float x, float z)
        {
            float u = Mathf.Clamp((x - X0) / Cellule, 0f, Nx - 1.001f);
            float v = Mathf.Clamp((z - Z0) / Cellule, 0f, Nz - 1.001f);
            int i = (int)u, j = (int)v;
            float fu = u - i, fv = v - j;
            int k = j * Nx + i;
            float a = Mathf.Lerp(_h[k], _h[k + 1], fu);
            float b = Mathf.Lerp(_h[k + Nx], _h[k + Nx + 1], fu);
            return Mathf.Lerp(a, b, fv);
        }

        /// <summary>
        /// Profil topographique de a vers b (plan x, z) : remplit <paramref name="altitudes"/> (déjà alloué),
        /// renvoie la distance horizontale (m). Sans allocation.
        /// </summary>
        public float Profil(Vector2 a, Vector2 b, float[] altitudes, out float min, out float max)
        {
            int n = altitudes.Length;
            min = float.MaxValue; max = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, n == 1 ? 0f : (float)i / (n - 1));
                float h = Altitude(p.x, p.y);
                altitudes[i] = h;
                if (h < min) min = h;
                if (h > max) max = h;
            }
            return Vector2.Distance(a, b);
        }
    }

    /// <summary>Mesures de géologue structural (boussole) : direction et pendage d'un plan.</summary>
    public static class MesureStructurale
    {
        /// <summary>
        /// Direction (azimut 0–360°, règle de la main droite : pendage à droite de la direction),
        /// pendage (0–90°) et azimut du pendage, depuis la normale du plan dans le repère de la scène
        /// (+z = est, +x = sud, +y = haut).
        /// </summary>
        public static void DirectionPendage(Vector3 normale, out float direction, out float pendage, out float azimutPendage)
        {
            Vector3 n = normale.normalized;
            if (n.y < 0f) n = -n;                    // normale vers le haut
            float est = n.z, nord = -n.x;
            pendage = Mathf.Acos(Mathf.Clamp01(n.y)) * Mathf.Rad2Deg;
            float horiz = Mathf.Sqrt(est * est + nord * nord);
            azimutPendage = horiz < 1e-5f ? 0f : Azimut(Mathf.Atan2(est, nord) * Mathf.Rad2Deg);
            direction = Azimut(azimutPendage - 90f);
        }

        /// <summary>Azimut ramené dans [0, 360[.</summary>
        public static float Azimut(float degres)
        {
            float a = degres % 360f;
            return a < 0f ? a + 360f : a;
        }

        static readonly string[] Points = { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };

        /// <summary>Point cardinal (8 secteurs) d'un azimut.</summary>
        public static string PointCardinal(float azimut) => Points[Mathf.RoundToInt(Azimut(azimut) / 45f) % 8];
    }
}
