using CollisionPlaques.Simulation;
using NUnit.Framework;

namespace CollisionPlaques.Tests
{
    /// <summary>Tests du modèle qualitatif de collision (valeurs de la maquette de la scène).</summary>
    public class CollisionModelTests
    {
        const float Joint = 0.02f, H0 = 0.21f, Longueur = 0.70f, Zone = 0.30f, FacteurMax = 2f, Contact = 0.30f;
        const float Tol = 1e-4f;

        static CollisionModel Creer() => new CollisionModel(Joint, H0, Longueur, Zone, FacteurMax, Contact);

        [Test]
        public void EtatInitial_LaCoupeNEstPasDeformee()
        {
            var m = Creer();
            m.Preparer(0f);
            var d = m.Deformer(0.25f, 0.1f);
            Assert.AreEqual(0.25f, d.x, Tol);
            Assert.AreEqual(0.1f, d.y, Tol);
            Assert.AreEqual(0f, m.ReliefAuContact, Tol);
            Assert.AreEqual(0f, m.RacineAuContact, Tol);
        }

        [Test]
        public void AuContact_LeJointEstFerme_SansEpaississement()
        {
            var m = Creer();
            m.Preparer(Contact);
            Assert.AreEqual(0f, m.Deformer(Joint * 0.5f, 0f).x, Tol);   // bord interne droit
            Assert.AreEqual(0f, m.Deformer(-Joint * 0.5f, 0f).x, Tol);  // bord interne gauche
            Assert.AreEqual(0f, m.ReliefAuContact, Tol);
        }

        [Test]
        public void FinDeCollision_CrouteDoubleeAuContact()
        {
            var m = Creer();
            m.Preparer(1f);
            float bas = m.Deformer(Joint * 0.5f, 0f).y;
            float haut = m.Deformer(Joint * 0.5f, H0).y;
            Assert.AreEqual(FacteurMax * H0, haut - bas, Tol);
        }

        [Test]
        public void FinDeCollision_IsostasieAiry_ReliefEtRacine()
        {
            var m = Creer();
            m.Preparer(1f);
            // ΔH = 0,21 m ; relief = ΔH × (3300 − 2750) / 3300 = 3,5 cm ; racine = 17,5 cm.
            Assert.AreEqual(0.035f, m.ReliefAuContact, Tol);
            Assert.AreEqual(0.175f, m.RacineAuContact, Tol);
            // La racine est 5 fois plus profonde que le relief n'est haut (ρc / (ρm − ρc)).
            Assert.AreEqual(5f, m.RacineAuContact / m.ReliefAuContact, 1e-3f);
        }

        [Test]
        public void HorsZoneDeformee_EpaisseurInchangee()
        {
            var m = Creer();
            m.Preparer(1f);
            float x = Joint * 0.5f + Zone + 0.1f;
            Assert.AreEqual(H0, m.Deformer(x, H0).y - m.Deformer(x, 0f).y, Tol);
        }

        [Test]
        public void ProgressionReversible_MemeResultatEnAvancantOuEnReculant()
        {
            var direct = Creer();
            direct.Preparer(0.8f);
            var aller = Creer();
            aller.Preparer(1f);
            aller.Preparer(0.2f);
            aller.Preparer(0.8f);
            var a = direct.Deformer(0.1f, 0.15f);
            var b = aller.Deformer(0.1f, 0.15f);
            Assert.AreEqual(a.x, b.x, Tol);
            Assert.AreEqual(a.y, b.y, Tol);
        }

        [Test]
        public void ReliefCroissant_AuCoursDeLaCollision()
        {
            var m = Creer();
            m.Preparer(0.5f);
            float milieu = m.ReliefAuContact;
            m.Preparer(1f);
            Assert.Greater(milieu, 0f);
            Assert.Greater(m.ReliefAuContact, milieu);
        }
    }
}
