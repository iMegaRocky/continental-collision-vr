using System;
using CollisionPlaques.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace CollisionPlaques.Tests.EditMode
{
    public class ReliefReelTests
    {
        /// <summary>Grille 3×2 : altitude = 1000 + 100·i + 10·j, cellule 50 m, origine (−50, 0).</summary>
        static ReliefReel Grille()
        {
            var d = new byte[24 + 6 * 2];
            Buffer.BlockCopy(BitConverter.GetBytes(3), 0, d, 0, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(2), 0, d, 4, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(50f), 0, d, 8, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(-50f), 0, d, 12, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(0f), 0, d, 16, 4);
            Buffer.BlockCopy(BitConverter.GetBytes(5551f), 0, d, 20, 4);
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 3; i++)
                    Buffer.BlockCopy(BitConverter.GetBytes((short)(1000 + 100 * i + 10 * j)), 0, d, 24 + (j * 3 + i) * 2, 2);
            return new ReliefReel(d);
        }

        [Test]
        public void LectureEtInterpolation()
        {
            var r = Grille();
            Assert.AreEqual(5551f, r.AltitudeOrigine);
            Assert.AreEqual(1000f, r.Altitude(-50f, 0f), 1e-3f);
            Assert.AreEqual(1100f, r.Altitude(0f, 0f), 1e-3f);
            Assert.AreEqual(1155f, r.Altitude(25f, 25f), 1e-3f);   // milieu de cellule
            Assert.AreEqual(1000f, r.Altitude(-500f, -500f), 1e-1f); // borné hors grille
            Assert.IsTrue(r.Contient(50f, 50f));
            Assert.IsFalse(r.Contient(51f, 0f));
        }

        [Test]
        public void ProfilRemplitSansAllouerEtDonneMinMax()
        {
            var r = Grille();
            var h = new float[5];
            float d = r.Profil(new Vector2(-50f, 0f), new Vector2(50f, 0f), h, out float min, out float max);
            Assert.AreEqual(100f, d, 1e-3f);
            Assert.AreEqual(1000f, min, 1e-3f);
            Assert.AreEqual(1200f, max, 0.5f);
            Assert.AreEqual(1100f, h[2], 1e-3f);
        }

        [Test]
        public void GrilleTronqueeRefusee()
        {
            Assert.Throws<ArgumentException>(() => new ReliefReel(new byte[10]));
        }

        [Test]
        public void PlanHorizontalEtPlanVertical()
        {
            MesureStructurale.DirectionPendage(Vector3.up, out _, out float p, out _);
            Assert.AreEqual(0f, p, 1e-3f);
            // Face verticale regardant vers l'ouest (−z) : pendage 90°.
            MesureStructurale.DirectionPendage(new Vector3(0f, 0f, -1f), out _, out p, out _);
            Assert.AreEqual(90f, p, 1e-3f);
        }

        [Test]
        public void PlanPentantVersEst()
        {
            // Pente de 30° qui descend vers l'est (+z) : normale penchée vers l'est.
            var n = new Vector3(0f, Mathf.Cos(30f * Mathf.Deg2Rad), Mathf.Sin(30f * Mathf.Deg2Rad));
            MesureStructurale.DirectionPendage(n, out float dir, out float p, out float az);
            Assert.AreEqual(30f, p, 1e-3f);
            Assert.AreEqual(90f, az, 1e-3f);   // pendage vers l'est
            Assert.AreEqual(0f, dir, 1e-3f);   // direction nord (règle de la main droite)
            Assert.AreEqual("E", MesureStructurale.PointCardinal(az));
            // Normale tournée vers le bas : même résultat.
            MesureStructurale.DirectionPendage(-n, out dir, out p, out az);
            Assert.AreEqual(30f, p, 1e-3f);
            Assert.AreEqual(90f, az, 1e-3f);
        }

        [Test]
        public void PlanPentantVersSud()
        {
            // +x = sud dans la scène
            var n = new Vector3(Mathf.Sin(45f * Mathf.Deg2Rad), Mathf.Cos(45f * Mathf.Deg2Rad), 0f);
            MesureStructurale.DirectionPendage(n, out float dir, out float p, out float az);
            Assert.AreEqual(45f, p, 1e-3f);
            Assert.AreEqual(180f, az, 1e-3f);
            Assert.AreEqual(90f, dir, 1e-3f);
            Assert.AreEqual("S", MesureStructurale.PointCardinal(az));
        }
    }
}
