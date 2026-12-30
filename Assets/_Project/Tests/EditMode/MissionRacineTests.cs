using System;
using CollisionPlaques.Simulation;
using NUnit.Framework;

namespace CollisionPlaques.Tests.EditMode
{
    public class MissionRacineTests
    {
        const float Tol = 1e-4f;

        static CollisionModel Modele(float facteur = 2f, float densite = 2750f)
            => new CollisionModel(0.02f, 0.21f, 0.70f, 0.30f, facteur, 0.30f, densite, 3300f);

        [Test]
        public void BilanAuContact_SansModifierLaProgressionPartagee()
        {
            var modele = Modele();
            modele.Preparer(0.65f);
            float avant = modele.ReliefAuContact;
            var mission = new MissionRacine(modele, 35f);
            Assert.AreEqual(0.65f, modele.Progression);
            Assert.AreEqual(avant, modele.ReliefAuContact);
            Assert.AreEqual(35f, mission.EpaisseurInitialeKm);
            Assert.AreEqual(35f / 6f, mission.ReliefKm, Tol);
            Assert.AreEqual(35f * 5f / 6f, mission.RacineKm, Tol);
            Assert.AreEqual(40.83333f, mission.AncienneBaseKm, Tol);
            Assert.AreEqual(70f, mission.EpaisseurKm, Tol);
            Assert.AreEqual(mission.RacineKm, mission.EpaisseurKm - mission.AncienneBaseKm, Tol);
        }

        [TestCase(25f)]
        [TestCase(50f)]
        public void Regle_CinqHauteursDeReliefRejoignentLaBaseDuProfil(float echelle)
        {
            var modele = Modele();
            var mission = new MissionRacine(modele, 35f);
            modele.Preparer(1f);
            var profil = new ProfilAscenseur(modele, 0.14f, echelle, 35f);
            Assert.AreEqual(0f, profil.SousBaseInitiale(0f));
            Assert.AreEqual(mission.AncienneBaseKm, profil.ProfondeurKm(0f), Tol);
            Assert.AreEqual(5f, mission.Rapport, Tol);
            Assert.AreEqual(5, mission.NombreSegments);
            float cumul = 0f;
            for (int i = 0; i < mission.NombreSegments; i++)
            {
                Assert.AreEqual(mission.ReliefKm, mission.LongueurSegmentKm(i), Tol);
                cumul += mission.LongueurSegmentKm(i);
                Assert.AreEqual(mission.AncienneBaseKm + cumul, profil.ProfondeurKm(profil.SousBaseInitiale(cumul)), Tol);
            }
            Assert.AreEqual(profil.Base, profil.SousBaseInitiale(cumul), Tol);
            Assert.AreEqual(0f, mission.LongueurSegmentKm(-1));
            Assert.AreEqual(0f, mission.LongueurSegmentKm(5));
        }

        [Test]
        public void AutresParametres_DernierSegmentPartiel()
        {
            // ΔH = 20 km, fraction de relief = 1 200 / 3 300, rapport = 2 100 / 1 200.
            var mission = new MissionRacine(Modele(1.5f, 2100f), 40f);
            Assert.AreEqual(60f, mission.EpaisseurKm, Tol);
            Assert.AreEqual(20f * 1200f / 3300f, mission.ReliefKm, Tol);
            Assert.AreEqual(1.75f, mission.Rapport, Tol);
            Assert.AreEqual(2, mission.NombreSegments);
            Assert.AreEqual(mission.ReliefKm, mission.LongueurSegmentKm(0), Tol);
            Assert.AreEqual(0.75f * mission.ReliefKm, mission.LongueurSegmentKm(1), Tol);
        }

        [Test]
        public void SansEpaississement_RegleVide()
        {
            var mission = new MissionRacine(Modele(1f), 35f);
            Assert.AreEqual(0f, mission.Rapport);
            Assert.AreEqual(0, mission.NombreSegments);
            Assert.AreEqual(0f, mission.LongueurSegmentKm(0));
        }

        [TestCase(0f)]
        [TestCase(35f)]
        public void PredictionFigee_DeuxRelevesPuisRejeu(float estimation)
        {
            var mission = new MissionRacine(Modele(), 35f);
            Assert.AreEqual(EtapeRacine.Prediction, mission.Etape);
            Assert.IsFalse(mission.Mesurer(40.8f));
            Assert.IsTrue(mission.Predire(estimation));
            Assert.IsFalse(mission.Predire(15f));
            Assert.AreEqual(EtapeRacine.AncienneBase, mission.Etape);
            Assert.IsFalse(mission.Mesurer(70f));
            Assert.IsFalse(mission.Mesurer(40.9f));
            Assert.IsTrue(mission.Mesurer(40.8f));
            Assert.AreEqual(EtapeRacine.NouvelleBase, mission.Etape);
            Assert.IsFalse(mission.Mesurer(40.8f));
            Assert.IsFalse(mission.Mesurer(69.9f));
            Assert.IsTrue(mission.Mesurer(70f));
            Assert.AreEqual(EtapeRacine.Bilan, mission.Etape);
            Assert.IsFalse(mission.Mesurer(70f));
            Assert.AreEqual(estimation, mission.Prediction);
            Assert.AreEqual(Math.Abs(estimation - 29.16667f), mission.EcartKm, Tol);
            mission.Recommencer();
            Assert.AreEqual(EtapeRacine.Prediction, mission.Etape);
            Assert.AreEqual(0f, mission.Prediction);
            Assert.AreEqual(0f, mission.EcartKm);
            Assert.IsTrue(mission.Predire(15f));
        }

        [Test]
        public void EntreesInvalides_NeFontPasProgresserLaMission()
        {
            Assert.Throws<ArgumentNullException>(() => new MissionRacine(null, 35f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MissionRacine(Modele(), 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MissionRacine(Modele(), float.PositiveInfinity));
            var mission = new MissionRacine(Modele(), 35f);
            Assert.IsFalse(mission.Predire(float.NaN));
            Assert.IsFalse(mission.Predire(-0.1f));
            Assert.IsFalse(mission.Predire(35.1f));
            Assert.IsTrue(mission.Predire(mission.RacineKm));
            Assert.IsFalse(mission.Mesurer(float.NaN));
            Assert.IsTrue(mission.Mesurer(mission.AncienneBaseKm));
            Assert.IsTrue(mission.Mesurer(mission.EpaisseurKm));
            Assert.AreEqual(0f, mission.EcartKm);
        }
    }
}
