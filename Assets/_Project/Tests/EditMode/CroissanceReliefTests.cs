using CollisionPlaques.Simulation;
using NUnit.Framework;

namespace CollisionPlaques.Tests.EditMode
{
    public class CroissanceReliefTests
    {
        [Test]
        public void FacteurHauteur_BorneEtProportionnel()
        {
            Assert.AreEqual(CroissanceRelief.FacteurMin, CroissanceRelief.FacteurHauteur(0f, 0.05f), 1e-6f);
            Assert.AreEqual(0.5f, CroissanceRelief.FacteurHauteur(0.025f, 0.05f), 1e-6f);
            Assert.AreEqual(1f, CroissanceRelief.FacteurHauteur(0.05f, 0.05f), 1e-6f);
            Assert.AreEqual(1f, CroissanceRelief.FacteurHauteur(0.2f, 0f), 1e-6f);
        }

        [Test]
        public void EchelleNordSud_PlusLargeAvantPuisReelle()
        {
            Assert.AreEqual(1f / 0.7f, CroissanceRelief.EchelleNordSud(0f, 0.3f), 1e-5f);
            Assert.AreEqual(1f, CroissanceRelief.EchelleNordSud(0.3f, 0.3f), 1e-6f);
        }

        [Test]
        public void Age_DuDepartAAujourdhui()
        {
            Assert.AreEqual(70f, CroissanceRelief.AgeMa(0f, 30f), 1e-4f);
            Assert.AreEqual(50f, CroissanceRelief.AgeMa(30f, 30f), 1e-4f);
            Assert.AreEqual(25f, CroissanceRelief.AgeMa(65f, 30f), 1e-4f);
            Assert.AreEqual(0f, CroissanceRelief.AgeMa(100f, 30f), 1e-4f);
        }

        [Test]
        public void Altitude_AutourDeLaBase()
        {
            Assert.AreEqual(8849f, CroissanceRelief.Altitude(8849f, 5551f, 1f), 1e-3f);
            Assert.AreEqual(5551f, CroissanceRelief.Altitude(5551f, 5551f, 0.2f), 1e-3f);
            Assert.AreEqual(5551f + 3298f * 0.5f, CroissanceRelief.Altitude(8849f, 5551f, 0.5f), 1e-3f);
        }
    }
}
