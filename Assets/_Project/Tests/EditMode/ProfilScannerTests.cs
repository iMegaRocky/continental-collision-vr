using CollisionPlaques.Simulation;
using NUnit.Framework;

namespace CollisionPlaques.Tests
{
    public class ProfilScannerTests
    {
        CollisionModel _modele;
        ProfilScanner _profil;

        [SetUp]
        public void Initialiser()
        {
            _modele = new CollisionModel(0.02f, 0.21f, 0.70f, 0.30f, 2f, 0.30f);
            _profil = new ProfilScanner(_modele, 35f, 0.14f);
        }

        [TestCase(0f, 35f)]
        [TestCase(0.3f, 35f)]
        [TestCase(0.65f, 52.5f)]
        [TestCase(1f, 70f)]
        public void CarottageAuCentre(float progression, float epaisseur)
        {
            _modele.Preparer(progression);
            var c = _profil.Prelever(0);
            Assert.AreEqual(progression * 100, c.Pourcent, 0.001f);
            Assert.AreEqual(epaisseur, c.EpaisseurKm, 0.001f);
            Assert.AreEqual(epaisseur / 3f, c.SuperieureKm, 0.001f);
            Assert.AreEqual(epaisseur * 2f / 3f, c.InferieureKm, 0.001f);
            Assert.AreEqual(epaisseur, 35 + c.ReliefKm + c.RacineKm, 0.001f);
            Assert.AreEqual(c.ReliefKm * 5, c.RacineKm, 0.001f);
        }

        [Test]
        public void LeJointNeProduitPasUneCarotteDansLeVide()
        {
            Assert.AreEqual(-35f / 21, _profil.Prelever(_profil.Site(-0.001f)).AbscisseKm, 0.001f);
            Assert.AreEqual(35f / 21, _profil.Prelever(_profil.Site(0)).AbscisseKm, 0.001f);
            _modele.Preparer(1);
            Assert.AreEqual(1, _profil.Site(1));
            Assert.AreEqual(-1, _profil.Site(-1));
        }

        [Test]
        public void LaSondeSuitLaMatiereSurLesDeuxFlancs()
        {
            float site = _profil.Flanc;
            var debut = _profil.Prelever(site);
            _modele.Preparer(1);
            var fin = _profil.Prelever(site);
            Assert.Less(fin.AbscisseKm, debut.AbscisseKm);
            Assert.AreEqual(52.5f, fin.EpaisseurKm, 0.001f);
            Assert.AreEqual(35f, _profil.Prelever(1).EpaisseurKm, 0.001f);
            foreach (float p in new[] { 1f, 0.55f, 0.3f, 0.1f, 0f })
            {
                _modele.Preparer(p);
                foreach (float s in new[] { -site, site, 0.21f, -0.85f })
                {
                    float x = _profil.Prelever(s).AbscisseKm;
                    Assert.AreEqual(s, _profil.Site(x / _profil.DemiEcranKm), 0.00004f);
                }
            }
        }

        [TestCase(-0.48f)]
        [TestCase(0f)]
        [TestCase(0.18f)]
        [TestCase(1f)]
        public void LesCourbesReproduisentLaCoupeSansDeplacerLeTemps(float site)
        {
            foreach (float p in new[] { 0f, 0.3f, 0.52f, 1f, 0.7f })
            {
                _modele.Preparer(0.45f);
                var courbes = _profil.Courbes(site, p);
                Assert.AreEqual(0.45f, _modele.Progression);
                _modele.Preparer(p);
                var c = _profil.Prelever(site);
                Assert.AreEqual(c.ReliefKm, courbes.x, 0.001f);
                Assert.AreEqual(c.RacineKm, courbes.y, 0.001f);
                Assert.AreEqual(c.EpaisseurKm, courbes.z, 0.001f);
            }
        }

        [Test]
        public void LePlateauConserveLesTroisDerniersPrelevements()
        {
            var plateau = new PlateauCarottes();
            foreach (float p in new[] { 0f, 1f, 0.65f, 0.3f })
            {
                _modele.Preparer(p);
                plateau.Ranger(_profil.Prelever(0));
            }
            _modele.Preparer(0f);
            Assert.AreEqual(3, plateau.Nombre);
            Assert.AreEqual(70, plateau[0].EpaisseurKm, 0.001f);
            Assert.AreEqual(52.5f, plateau[1].EpaisseurKm, 0.001f);
            Assert.AreEqual(30f, plateau[2].Pourcent, 0.001f);
            plateau.Vider();
            Assert.Zero(plateau.Nombre);
        }
    }
}
