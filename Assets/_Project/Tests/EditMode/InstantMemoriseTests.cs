using CollisionPlaques.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace CollisionPlaques.Tests.EditMode
{
    public class InstantMemoriseTests
    {
        // Mêmes paramètres que la maquette du belvédère.
        static CollisionModel Modele() => new CollisionModel(0.02f, 0.21f, 0.70f, 0.30f, 2f, 0.30f);

        [Test]
        public void ContourAuRepos_EgalLaCoupeInitiale()
        {
            var m = Modele();
            m.Preparer(0f);
            var pts = new Vector2[5];
            ContourCoupe.Ligne(m, 1, 0.21f, pts);
            Assert.AreEqual(0.01f, pts[0].x, 1e-5f);          // bord interne (demi-joint)
            Assert.AreEqual(0.71f, pts[4].x, 1e-5f);          // bord externe
            foreach (var p in pts) Assert.AreEqual(0.21f, p.y, 1e-5f);
            ContourCoupe.Ligne(m, -1, 0f, pts);
            Assert.AreEqual(-0.01f, pts[0].x, 1e-5f);
        }

        [Test]
        public void ContourEnFinDeCollision_ReliefEtRacineAuContact()
        {
            var m = Modele();
            m.Preparer(1f);
            var pts = new Vector2[9];
            ContourCoupe.Ligne(m, 1, 0.21f, pts);
            Assert.AreEqual(0f, pts[0].x, 1e-5f);                              // bords collés au contact
            Assert.AreEqual(0.21f + m.ReliefAuContact, pts[0].y, 1e-4f);       // surface soulevée
            Assert.AreEqual(0.21f, pts[8].y, 1e-4f);                           // hors zone : inchangée
            ContourCoupe.Ligne(m, 1, 0f, pts);
            Assert.AreEqual(-m.RacineAuContact, pts[0].y, 1e-4f);              // base enfoncée (racine)
        }

        [Test]
        public void Memoriser_GardeLesValeursDeLInstantA()
        {
            var m = Modele();
            m.Preparer(0.6f);
            var a = new InstantMemorise();
            Assert.IsFalse(a.Actif);
            a.Memoriser(m, 60f);
            float relief = m.ReliefAuContact;
            m.Preparer(1f);                                   // la simulation continue
            Assert.IsTrue(a.Actif);
            Assert.AreEqual(60f, a.Pourcent);
            Assert.AreEqual(relief, a.Relief, 1e-6f);
            Assert.Less(a.Relief, m.ReliefAuContact);         // l'instant B a plus de relief
            Assert.Less(a.Croute, InstantMemorise.EpaisseurSousRelief(m));
            a.Effacer();
            Assert.IsFalse(a.Actif);
        }

        [Test]
        public void Unites_KmReelsOuCm()
        {
            Assert.AreEqual(35f, InstantMemorise.EnUnites(0.21f, 0.21f, 35f), 1e-4f);
            Assert.AreEqual(21f, InstantMemorise.EnUnites(0.21f, 0.21f, 0f), 1e-4f);
        }
    }
}
