using CollisionPlaques.Simulation;
using NUnit.Framework;

namespace CollisionPlaques.Tests
{
    /// <summary>Raccourcissement du modèle et quiz dont les réponses viennent du modèle.</summary>
    public class QuizCollisionTests
    {
        static CollisionModel Creer() => new CollisionModel(0.02f, 0.21f, 0.70f, 0.30f, 2f, 0.30f);

        [Test]
        public void Raccourcissement_NulAvantLeContact()
        {
            var m = Creer();
            m.Preparer(0.2f);
            Assert.AreEqual(0f, m.Raccourcissement, 1e-4f);
        }

        [Test]
        public void Raccourcissement_FinDeCollision_Cloche_cos2()
        {
            // Facteur 1 + cos² : largeur finale = D / √2, soit un raccourcissement de 1 − 1/√2 ≈ 29,3 %.
            var m = Creer();
            m.Preparer(1f);
            Assert.AreEqual(1f - 1f / UnityEngine.Mathf.Sqrt(2f), m.Raccourcissement, 2e-3f);
        }

        [Test]
        public void Raccourcissement_Croissant()
        {
            var m = Creer();
            float precedent = -1f;
            for (int i = 0; i <= 10; i++)
            {
                m.Preparer(i / 10f);
                Assert.GreaterOrEqual(m.Raccourcissement, precedent - 1e-5f);
                precedent = m.Raccourcissement;
            }
        }

        [Test]
        public void Quiz_BonnesReponsesLuesDansLeModele_SansChangerLaProgression()
        {
            var m = Creer();
            m.Preparer(0.4f);
            var q = new QuizCollision(m);
            Assert.AreEqual(0.4f, m.Progression, 1e-6f);
            Assert.AreEqual(1, q.BonneReponse(0)); // racine > relief (Airy)
            Assert.AreEqual(1, q.BonneReponse(1)); // croûte doublée
            Assert.AreEqual(2, q.BonneReponse(2)); // la zone raccourcit
        }

        [Test]
        public void Quiz_Score_EtEnchainement()
        {
            var q = new QuizCollision(Creer());
            Assert.IsTrue(q.Repondre(1));
            Assert.IsFalse(q.Repondre(0));   // une seule réponse par question
            q.Suivante();
            Assert.IsFalse(q.Repondre(0));
            q.Suivante();
            Assert.IsTrue(q.Repondre(2));
            q.Suivante();
            Assert.IsTrue(q.Termine);
            Assert.AreEqual(2, q.Score);
            q.Recommencer();
            Assert.AreEqual(0, q.Index);
            Assert.AreEqual(0, q.Score);
        }
    }
}
