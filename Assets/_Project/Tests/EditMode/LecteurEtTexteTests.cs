using CollisionPlaques.Simulation;
using NUnit.Framework;

namespace CollisionPlaques.Tests
{
    /// <summary>Tests de la lecture automatique (Lecture / Pause) et du formatage sans allocation.</summary>
    public class LecteurEtTexteTests
    {
        [Test]
        public void EnPause_LaProgressionNAvancePas()
        {
            var l = new LecteurProgression(10f);
            Assert.IsFalse(l.Avancer(1f));
            Assert.AreEqual(0f, l.Pourcent);
        }

        [Test]
        public void Lecture_AvanceProportionnellementAuTemps()
        {
            var l = new LecteurProgression(10f);
            l.Lire();
            Assert.IsTrue(l.Avancer(5f));
            Assert.AreEqual(50f, l.Pourcent, 1e-3f);
        }

        [Test]
        public void Pause_FigeLInstantPourComparer()
        {
            var l = new LecteurProgression(10f);
            l.Lire();
            l.Avancer(3f);
            l.Basculer(); // Pause
            l.Avancer(5f);
            Assert.IsFalse(l.EnLecture);
            Assert.AreEqual(30f, l.Pourcent, 1e-3f);
        }

        [Test]
        public void Fin_SArreteA100_EtRelanceDepuisZero()
        {
            var l = new LecteurProgression(10f);
            l.Lire();
            l.Avancer(20f);
            Assert.AreEqual(100f, l.Pourcent);
            Assert.IsFalse(l.EnLecture);
            l.Lire();
            Assert.AreEqual(0f, l.Pourcent);
            Assert.IsTrue(l.EnLecture);
        }

        [Test]
        public void PlacementManuel_MetEnPause_EtBorne()
        {
            var l = new LecteurProgression(10f);
            l.Lire();
            l.Placer(140f);
            Assert.IsFalse(l.EnLecture);
            Assert.AreEqual(100f, l.Pourcent);
            l.Placer(-5f);
            Assert.AreEqual(0f, l.Pourcent);
        }

        [TestCase(3.5f, 1, "3,5")]
        [TestCase(17.5f, 1, "17,5")]
        [TestCase(0f, 1, "0,0")]
        [TestCase(30f, 0, "30")]
        [TestCase(100f, 0, "100")]
        [TestCase(2.04f, 1, "2,0")]
        [TestCase(-1.25f, 2, "-1,25")]
        public void TexteNombre_VirguleFrancaise(float valeur, int decimales, string attendu)
        {
            var tampon = new char[32];
            int n = TexteNombre.EcrireNombre(tampon, 0, valeur, decimales);
            Assert.AreEqual(attendu, new string(tampon, 0, n));
        }

        [Test]
        public void TexteNombre_PrefixeEtSuffixe()
        {
            var tampon = new char[32];
            int n = TexteNombre.EcrireTexte(tampon, 0, "Relief : +");
            n = TexteNombre.EcrireNombre(tampon, n, 3.5f, 1);
            n = TexteNombre.EcrireTexte(tampon, n, " cm");
            Assert.AreEqual("Relief : +3,5 cm", new string(tampon, 0, n));
        }
    }
}
