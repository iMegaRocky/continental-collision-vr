using CollisionPlaques.Simulation;
using NUnit.Framework;

namespace CollisionPlaques.Tests
{
    /// <summary>Le paysage suit la même progression que la coupe (mêmes paramètres que la scène).</summary>
    public class PaysageCreteTests
    {
        const float EX = 340f, EY = 1000f, H0 = 0.21f;

        static CollisionModel Modele(float p)
        {
            var m = new CollisionModel(0.02f, H0, 0.70f, 0.30f, 2f, 0.30f);
            m.Preparer(p);
            return m;
        }

        [Test]
        public void AvantLeContact_PasDeRelief()
        {
            var m = Modele(0.25f);
            var sommet = PaysageCrete.Deformer(m, 0.01f, H0, 0f, EX, EY, 1f);
            Assert.AreEqual(H0 * EY, sommet.y, 1e-3f);
        }

        [Test]
        public void FinDeCollision_CreteEtRacineSuiventLeModele()
        {
            var m = Modele(1f);
            var sommet = PaysageCrete.Deformer(m, 0.01f, H0, 0f, EX, EY, 1f);
            var base0 = PaysageCrete.Deformer(m, 0.01f, 0f, 0f, EX, EY, 1f);
            Assert.AreEqual((H0 + m.ReliefAuContact) * EY, sommet.y, 1e-2f);
            Assert.AreEqual(-m.RacineAuContact * EY, base0.y, 1e-2f);
            Assert.Greater(-base0.y, sommet.y - H0 * EY, "la racine est plus profonde que le relief n'est haut");
        }

        [Test]
        public void Enveloppe_ModuleLaHauteur_SansToucherAuRepos()
        {
            var m = Modele(1f);
            var faible = PaysageCrete.Deformer(m, 0.01f, H0, 0f, EX, EY, 0.5f);
            var fort = PaysageCrete.Deformer(m, 0.01f, H0, 0f, EX, EY, 1f);
            Assert.Less(faible.y, fort.y);
            var repos = PaysageCrete.Deformer(Modele(0f), 0.5f, H0, 0f, EX, EY, 0.5f);
            Assert.AreEqual(H0 * EY, repos.y, 1e-3f);
        }

        [Test]
        public void Enveloppe_BorneeEtPositive()
        {
            for (int i = 0; i <= 20; i++)
            {
                float e = PaysageCrete.Enveloppe(i / 20f);
                Assert.Greater(e, 0.2f);
                Assert.Less(e, 1.4f);
            }
        }
    }
}
