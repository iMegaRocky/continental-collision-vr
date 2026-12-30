using CollisionPlaques.Simulation;
using NUnit.Framework;

namespace CollisionPlaques.Tests
{
    public class LaboratoireIsostasieTests
    {
        static CollisionModel Modele(float facteur = 2) =>
            new CollisionModel(0.02f, 0.21f, 0.7f, 0.3f, facteur, 0.3f);

        [Test]
        public void EquilibreManuelConserveEpaisseurEtEgaliseMasses()
        {
            var labo = new LaboratoireIsostasie(Modele(), 35);
            Assert.AreEqual(80, labo.CompensationKm);
            Assert.AreEqual(244.75f, labo.A.MasseKtParM2, 0.001f);
            labo.Regler(0);
            Assert.Less(labo.EcartMasse, 0);
            Assert.AreEqual(70, labo.B.EpaisseurKm);
            labo.Regler(35);
            Assert.Greater(labo.EcartMasse, 0);
            labo.Regler(5.8f);
            Assert.IsTrue(labo.Equilibre);
            Assert.AreEqual(35f/6, labo.B.ReliefKm, 0.0001f);
            Assert.AreEqual(5, labo.B.Rapport, 0.0001f);
            labo.Basculer();
            Assert.IsFalse(labo.Equilibre);
            labo.Basculer();
            Assert.IsTrue(labo.Equilibre);
        }

        [Test]
        public void DensitesModifientLaRepartitionSansChangerLeTemoin()
        {
            var labo = new LaboratoireIsostasie(Modele(), 35);
            labo.Choisir(ExperienceAiry.Densites);
            labo.Regler(3200);
            Assert.AreEqual(3000, labo.DensiteCroute);
            Assert.AreEqual(10, labo.B.Rapport, 0.0001f);
            labo.Basculer();
            labo.Regler(3600);
            Assert.AreEqual(5, labo.B.Rapport, 0.0001f);
            labo.Regler(2750);
            Assert.AreEqual(3150, labo.DensiteManteau);
            Assert.AreEqual(20, labo.B.Rapport, 0.0001f);
            Assert.AreEqual(labo.A.EpaisseurKm, labo.B.EpaisseurKm, 0.0001f);
            Assert.AreEqual(5, labo.A.Rapport, 0.0001f);
        }

        [Test]
        public void ErosionPuisRebondConserventLaPerteDeRoche()
        {
            var labo = new LaboratoireIsostasie(Modele(), 35);
            labo.Choisir(ExperienceAiry.Erosion);
            labo.Regler(3);
            Assert.AreEqual(-8.25f, labo.EcartMasse, 0.0001f);
            Assert.AreEqual(labo.A.RacineKm, labo.B.RacineKm);
            labo.Basculer();
            Assert.AreEqual(2.5f, labo.RebondKm, 0.0001f);
            Assert.AreEqual(0.5f, labo.A.ReliefKm - labo.B.ReliefKm, 0.0001f);
            Assert.AreEqual(2.5f, labo.A.RacineKm - labo.B.RacineKm, 0.0001f);
            Assert.AreEqual(67, labo.B.EpaisseurKm, 0.0001f);
            Assert.IsTrue(labo.Equilibre);
            labo.Basculer();
            labo.Regler(99);
            Assert.GreaterOrEqual(labo.B.ReliefKm, 0);
        }

        [Test]
        public void CollisionsIndependantesDuModeleEtDesAutresReglages()
        {
            var modele = Modele(1.6f);
            modele.Preparer(0.8f);
            var labo = new LaboratoireIsostasie(modele, 40);
            labo.Choisir(ExperienceAiry.Collisions);
            labo.Regler(30);
            Assert.AreEqual(0, labo.B.ReliefKm);
            labo.Basculer();
            labo.Regler(100);
            Assert.AreEqual(64, labo.A.EpaisseurKm, 0.0001f);
            Assert.Greater(labo.A.Raccourcissement, labo.B.Raccourcissement);
            Assert.IsTrue(labo.Equilibre);
            labo.Choisir(ExperienceAiry.Erosion);
            labo.Reinitialiser();
            labo.Choisir(ExperienceAiry.Collisions);
            Assert.AreEqual(100, labo.ProgressionA);
            Assert.AreEqual(30, labo.ProgressionB);
            Assert.AreEqual(0.8f, modele.Progression);
        }
    }
}
