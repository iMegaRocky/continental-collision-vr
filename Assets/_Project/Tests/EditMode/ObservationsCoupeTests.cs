using NUnit.Framework;
using UnityEngine;
using CollisionPlaques.Simulation;

namespace CollisionPlaques.Tests
{
    public class ObservationsCoupeTests
    {
        static CollisionModel Modele(float p, float facteur = 2f)
        {
            var m = new CollisionModel(0.02f,0.21f,0.7f,0.3f,facteur,0.3f);
            m.Preparer(p);
            return m;
        }

        [TestCase(0f,0.01f)]
        [TestCase(0.3f,0f)]
        [TestCase(1f,0f)]
        public void MarqueursSurLesBords(float p, float x)
        {
            var m = Modele(p);
            var haut = ObservationsCoupe.Roche(m,1,0,1);
            var bas = ObservationsCoupe.Roche(m,-1,0,0);
            Assert.AreEqual(x, haut.x, 1e-5f);
            Assert.AreEqual(-x, bas.x, 1e-5f);
            Assert.AreEqual(m.EpaisseurInitiale + m.ReliefAuContact,haut.y,1e-5f);
            Assert.AreEqual(-m.RacineAuContact,bas.y,1e-5f);
        }

        [TestCase(0.3f,0f)]
        [TestCase(0.65f,0.333333f)]
        [TestCase(1f,0.5f)]
        public void RaccourcissementLocalDistinctDeLaMoyenne(float p,float centre)
        {
            var m = Modele(p);
            Assert.AreEqual(centre, ObservationsCoupe.Contraction(m,0),1e-5f);
            Assert.AreEqual(0, ObservationsCoupe.Contraction(m,m.DemiLargeurZone));
            Assert.AreEqual(ObservationsCoupe.Contraction(m,-0.1f), ObservationsCoupe.Contraction(m,0.1f));
            Assert.AreEqual(p <= m.ProgressionContact ? 0f : m.Raccourcissement, ObservationsCoupe.Intensites(m).x);
            Assert.AreEqual(m.Avancee, ObservationsCoupe.Intensites(m).y,1e-5f);
        }

        [Test] public void AucunSonSansGain() =>
            Assert.AreEqual(Vector2.zero, ObservationsCoupe.Intensites(Modele(1,1)));

        [Test] public void ChevauchementUniquementApresContact()
        {
            var m = Modele(0.3f);
            Assert.Less(ObservationsCoupe.PlanDeFaille(0), ObservationsCoupe.PlanDeFaille(1));
            Assert.AreEqual(ObservationsCoupe.Pli(m,1,0.5f,true,1),ObservationsCoupe.Pli(m,1,0.5f,false,0));
            m.Preparer(1);
            var a = ObservationsCoupe.Pli(m,1,0.5f,true,1);
            var b = ObservationsCoupe.Pli(m,1,0.5f,false,0);
            Assert.Greater(a.y,b.y);
            Assert.Greater(a.x,b.x);
            Assert.AreEqual(-a.x, ObservationsCoupe.Pli(m,-1,0.5f,true,1).x,1e-5f);
            Assert.AreEqual(1,m.Progression);
        }

        [TestCase(0.45f,-0.05f,0.45f)]
        [TestCase(0.75f,0.05f,0.80f)]
        [TestCase(1.40f,0.05f,1.40f)]
        public void BornesDeLaTable(float h,float pas,float attendu) =>
            Assert.AreEqual(attendu,ObservationsCoupe.HauteurTable(h,pas),1e-5f);
    }
}
