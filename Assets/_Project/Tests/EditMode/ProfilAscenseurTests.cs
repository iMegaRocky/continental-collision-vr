using CollisionPlaques.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace CollisionPlaques.Tests
{
    public class ProfilAscenseurTests
    {
        readonly CollisionModel _modele = new CollisionModel(0.02f, 0.21f, 0.70f, 0.30f, 2f, 0.30f);

        ProfilAscenseur Profil(float progression, float echelle = 25f)
        {
            _modele.Preparer(progression);
            return new ProfilAscenseur(_modele, 0.14f, echelle, 35f);
        }

        [TestCase(0f, 35f)]
        [TestCase(0.3f, 35f)]
        [TestCase(0.65f, 52.5f)]
        [TestCase(1f, 70f)]
        public void ProfondeursDepuisLaSurface(float progression, float epaisseur)
        {
            var p = Profil(progression);
            Assert.AreEqual(0f, p.ProfondeurKm(p.Niveau(ArretGeologique.Surface)), 0.001f);
            Assert.AreEqual(epaisseur / 3f, p.ProfondeurKm(p.Niveau(ArretGeologique.Limite)), 0.001f);
            Assert.AreEqual(epaisseur, p.ProfondeurKm(p.Niveau(ArretGeologique.Racine)), 0.001f);
        }

        [Test]
        public void EchelleEtRacineDistinctesDeLaProfondeur()
        {
            var p = Profil(1f, 50f);
            Assert.AreEqual(-8.75f, p.Base, 0.001f);
            Assert.AreEqual(70f, p.ProfondeurKm(p.Base), 0.001f);
            Assert.AreEqual(29.16667f, p.ProfondeurKm(p.Base) - p.ProfondeurKm(0f), 0.001f);
            Assert.Less(Profil(0f, 50f).ProfondeurKm(p.Surface), 0f);
        }

        [Test]
        public void ContourEtFaceCoincidentSurLesDeuxBlocs()
        {
            var ligne = new Vector2[65];
            foreach (float t in new[] { 1f, 0.45f, 0.3f, 0f })
            {
                Profil(t);
                foreach (int cote in new[] { -1, 1 })
                foreach (float y in new[] { 0f, 0.14f, 0.21f })
                {
                    ContourCoupe.Ligne(_modele, cote, y, ligne);
                    for (int i = 0; i < ligne.Length; i++)
                    {
                        var v = PaysageCrete.Deformer(_modele, cote * (0.01f + 0.70f * i / 64f), y,
                            0f, 20f, 25f, PaysageCrete.Enveloppe(0f));
                        Assert.AreEqual(ligne[i].x * 20f, v.x, 0.0001f);
                        Assert.AreEqual(ligne[i].y * 25f, v.y, 0.0001f);
                    }
                }
            }
        }

        [Test]
        public void VitesseConstanteArretPuisRetourSansDepassement()
        {
            var trajet = new TrajetVertical();
            trajet.Aller(5.25f, true);
            trajet.Aller(-4.375f, false);
            trajet.Avancer(0.5f, 2f);
            Assert.AreEqual(4.25f, trajet.Niveau);
            trajet.Arreter();
            trajet.Avancer(0.5f, 10f);
            Assert.AreEqual(4.25f, trajet.Niveau);
            trajet.Aller(5.25f, false);
            trajet.Avancer(0.5f, 5f);
            Assert.AreEqual(5.25f, trajet.Niveau);
            Assert.IsFalse(trajet.EnMouvement);
        }

        [Test]
        public void UneVariationDuModeleNeDeplacePasLaCabine()
        {
            var trajet = new TrajetVertical();
            trajet.Aller(Profil(0.3f).Base, true);
            var p = Profil(1f);
            Assert.AreEqual(0f, trajet.Niveau);
            Assert.AreEqual(40.83333f, p.ProfondeurKm(trajet.Niveau), 0.001f);
            trajet.Aller(p.Base, true);
            Assert.AreEqual(p.Base, trajet.Niveau);
            Assert.IsFalse(trajet.EnMouvement);
        }
    }
}
