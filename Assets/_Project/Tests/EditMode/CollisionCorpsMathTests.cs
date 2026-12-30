using CollisionPlaques.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace CollisionPlaques.Tests
{
    public class CollisionCorpsMathTests
    {
        [Test]
        public void ArretNetFaceAuMur()
        {
            var resultat = CollisionCorpsMath.GlisserSurMur(new Vector3(0f, 0f, 1f), Vector3.back, 0.4f, 0.01f);
            Assert.AreEqual(0f, resultat.x, 0.0001f);
            Assert.AreEqual(0f, resultat.y, 0.0001f);
            Assert.AreEqual(0.39f, resultat.z, 0.0001f);
        }

        [Test]
        public void GlissementEnDiagonaleLeLongDuMur()
        {
            float d = Mathf.Sqrt(2f);
            var resultat = CollisionCorpsMath.GlisserSurMur(new Vector3(1f, 0f, 1f), Vector3.back, d * 0.5f, 0.01f);
            Assert.Greater(resultat.x, 0.99f);
            Assert.Less(resultat.z, 0.5f);
            Assert.AreEqual(0f, resultat.y, 0.0001f);
        }

        [Test]
        public void EloignementDuMurNonBloque()
        {
            var deplacement = new Vector3(0.3f, 0f, -0.5f);
            var resultat = CollisionCorpsMath.GlisserSurMur(deplacement, Vector3.back, 0.1f, 0.01f);
            Assert.AreEqual(deplacement.x, resultat.x, 0.0001f);
            Assert.AreEqual(deplacement.z, resultat.z, 0.0001f);
        }

        [Test]
        public void AntiTunnelingSurParoiFine()
        {
            // La tête tente de traverser de 0,8 m une paroi située à 0,05 m.
            var resultat = CollisionCorpsMath.GlisserSurMur(new Vector3(0f, 0f, 0.8f), Vector3.back, 0.05f, 0.01f);
            Assert.AreEqual(0.04f, resultat.z, 0.0001f);
        }

        [Test]
        public void CorrectionHorizontaleIgnoreSolRampeEtPlafond()
        {
            Assert.AreEqual(Vector3.zero, CollisionCorpsMath.CorrectionHorizontale(Vector3.up, 0.2f, 0.65f));
            Assert.AreEqual(Vector3.zero, CollisionCorpsMath.CorrectionHorizontale(new Vector3(0.3f, 0.95f, 0f).normalized, 0.2f, 0.65f));
            Assert.AreEqual(Vector3.zero, CollisionCorpsMath.CorrectionHorizontale(Vector3.down, 0.2f, 0.65f));

            var mur = CollisionCorpsMath.CorrectionHorizontale(new Vector3(-1f, 0f, 0f), 0.15f, 0.65f);
            Assert.AreEqual(-0.15f, mur.x, 0.0001f);
            Assert.AreEqual(0f, mur.y, 0.0001f);
            Assert.AreEqual(0f, mur.z, 0.0001f);

            var paroiInclinee = new Vector3(-0.96f, 0.27f, 0f).normalized;
            var corr = CollisionCorpsMath.CorrectionHorizontale(paroiInclinee, 0.1f, 0.65f);
            Assert.AreEqual(-0.1f, corr.x, 0.0001f);
            Assert.AreEqual(0f, corr.y, 0.0001f);
        }

        [Test]
        public void MaintienDansCabineEtCoins()
        {
            var centre = new Vector3(40f, -5f, 18.1f);
            var demi = new Vector2(1.02f, 0.92f);
            const float rayon = 0.24f;

            Assert.AreEqual(Vector3.zero,
                CollisionCorpsMath.CorrigerDansCabine(centre + new Vector3(0.2f, 1.6f, -0.3f), centre, Quaternion.identity, demi, rayon));

            var corr = CollisionCorpsMath.CorrigerDansCabine(centre + new Vector3(1.2f, 1.6f, -1.1f), centre, Quaternion.identity, demi, rayon);
            Assert.AreEqual((1.02f - rayon) - 1.2f, corr.x, 0.0001f);
            Assert.AreEqual(0f, corr.y, 0.0001f);
            Assert.AreEqual(-(0.92f - rayon) - (-1.1f), corr.z, 0.0001f);
        }

        [Test]
        public void MaintienDansCabineTournee()
        {
            var centre = Vector3.zero;
            var rot = Quaternion.Euler(0f, 90f, 0f);
            var demi = new Vector2(1.02f, 0.92f);
            const float rayon = 0.24f;

            var corr = CollisionCorpsMath.CorrigerDansCabine(new Vector3(1.5f, 1.5f, 0f), centre, rot, demi, rayon);
            Assert.AreEqual((0.92f - rayon) - 1.5f, corr.x, 0.0001f);
            Assert.AreEqual(0f, corr.z, 0.0001f);
        }
    }
}
