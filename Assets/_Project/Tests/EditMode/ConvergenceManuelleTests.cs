using CollisionPlaques.Simulation;
using NUnit.Framework;

namespace CollisionPlaques.Tests.EditMode
{
    public class ConvergenceManuelleTests
    {
        readonly ConvergenceManuelle _geste = new ConvergenceManuelle();

        [SetUp]
        public void Relacher() => _geste.Relacher();

        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void UneOuDeuxMains_MemeCourseEtRetour(bool gauche, bool droite)
        {
            Assert.AreEqual(0f, _geste.Calculer(0f, gauche, -0.40f, droite, 0.40f));
            Assert.AreEqual(50f, _geste.Calculer(0f, gauche, -0.265f, droite, 0.265f), 0.001f);
            Assert.AreEqual(100f, _geste.Calculer(50f, gauche, 0f, droite, 0f));
            Assert.AreEqual(0f, _geste.Calculer(100f, gauche, -0.5f, droite, 0.5f));
        }

        [Test]
        public void TranslationCommunePuisChangementDePrise_SansSaut()
        {
            _geste.Calculer(25f, true, -0.34f, true, 0.32f);
            Assert.AreEqual(25f, _geste.Calculer(25f, true, -0.29f, true, 0.37f));
            Assert.AreEqual(25f, _geste.Calculer(25f, true, -0.29f, false, 0f));
            Assert.AreEqual(75f, _geste.Calculer(25f, true, -0.155f, false, 0f), 0.001f);
            Assert.AreEqual(75f, _geste.Calculer(75f, true, -0.155f, true, 0.20f));
            Assert.AreEqual(75f, _geste.Calculer(75f, false, 0f, false, 0f));
            Assert.AreEqual(12f, _geste.Calculer(12f, false, 0f, true, 0.36f));
        }

        [Test]
        public void TremblementFiltre_MouvementLentConserve()
        {
            _geste.Calculer(30f, true, -0.30f, false, 0f);
            Assert.AreEqual(30f, _geste.Calculer(30f, true, -0.299f, false, 0f));
            Assert.Greater(_geste.Calculer(30f, true, -0.297f, false, 0f), 30f);
            Assert.AreEqual(0.40f, ConvergenceManuelle.DemiEcart(0f));
            Assert.AreEqual(0.13f, ConvergenceManuelle.DemiEcart(100f), 0.001f);
        }
    }
}
