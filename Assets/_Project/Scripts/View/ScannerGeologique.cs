using CollisionPlaques.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CollisionPlaques.View
{
    [DefaultExecutionOrder(200)]
    public sealed class ScannerGeologique : MonoBehaviour
    {
        [SerializeField] CoupeDeformation coupe;
        [SerializeField] PanneauProgression principal;
        [SerializeField] float limiteCouches = 0.14f;
        [SerializeField] TraceScanner section, graphique;
        [SerializeField] Button gauche, centre, droite, lecture, prelever, vider;
        [SerializeField] TMP_Text libelleLecture, position, progression, relief, racine, epaisseur, maximum;
        [SerializeField] TMP_Text[] fiches;
        [SerializeField] RectTransform[] tubes;

        readonly PlateauCarottes _plateau = new PlateauCarottes();
        readonly char[] _tampon = new char[160];
        ProfilScanner _profil;
        float _site, _dernierSite, _instant = -1;
        bool _lecture;

        void Awake()
        {
            _profil = new ProfilScanner(coupe.Modele, principal.EpaisseurKm, limiteCouches);
            Mesure(maximum, "", _profil.MaximumKm, "", 0);
            ActualiserPlateau();
        }

        void OnEnable()
        {
            principal.Reinitialise += Reinitialiser;
            section.Pointage += Sonder;
            graphique.Pointage += Placer;
            gauche.onClick.AddListener(Gauche);
            centre.onClick.AddListener(Centre);
            droite.onClick.AddListener(Droite);
            lecture.onClick.AddListener(principal.BasculerLecture);
            prelever.onClick.AddListener(Prelever);
            vider.onClick.AddListener(Vider);
        }

        void OnDisable()
        {
            principal.Reinitialise -= Reinitialiser;
            section.Pointage -= Sonder;
            graphique.Pointage -= Placer;
            gauche.onClick.RemoveListener(Gauche);
            centre.onClick.RemoveListener(Centre);
            droite.onClick.RemoveListener(Droite);
            lecture.onClick.RemoveListener(principal.BasculerLecture);
            prelever.onClick.RemoveListener(Prelever);
            vider.onClick.RemoveListener(Vider);
        }

        void Sonder(float x) => _site = _profil.Site(2f * x - 1f);
        void Placer(float x) => principal.PlacerProgression(100f * x);
        void Gauche() => _site = -_profil.Flanc;
        void Centre() => _site = 0;
        void Droite() => _site = _profil.Flanc;

        void LateUpdate()
        {
            if (_lecture != principal.EnLecture)
            {
                _lecture = principal.EnLecture;
                libelleLecture.text = _lecture ? "Pause" : "Lecture";
            }
            if (_instant == _profil.Progression && _dernierSite == _site) return;
            _instant = _profil.Progression;
            _dernierSite = _site;
            var c = _profil.Prelever(_site);
            section.Afficher(_profil, _site, false);
            graphique.Afficher(_profil, _site, true);
            Mesure(position, "x = ", c.AbscisseKm);
            Mesure(progression, "Collision  ", c.Pourcent, " %", 0);
            Mesure(relief, "Relief  ", c.ReliefKm);
            Mesure(racine, "Racine  ", c.RacineKm);
            Mesure(epaisseur, "Épaisseur  ", c.EpaisseurKm);
        }

        void Mesure(TMP_Text champ, string titre, float valeur, string unite = " km", int decimales = 1)
        {
            int n = TexteNombre.EcrireTexte(_tampon, 0, titre);
            n = TexteNombre.EcrireNombre(_tampon, n, valeur, decimales);
            n = TexteNombre.EcrireTexte(_tampon, n, unite);
            champ.SetCharArray(_tampon, 0, n);
        }

        void Prelever()
        {
            _plateau.Ranger(_profil.Prelever(_site));
            ActualiserPlateau();
        }

        void Reinitialiser()
        {
            Centre();
            Vider();
        }

        void Vider()
        {
            _plateau.Vider();
            ActualiserPlateau();
        }

        void ActualiserPlateau()
        {
            vider.interactable = _plateau.Nombre != 0;
            for (int i = 0; i < PlateauCarottes.Capacite; i++)
            {
                bool occupe = i < _plateau.Nombre;
                tubes[i].gameObject.SetActive(occupe);
                if (!occupe)
                {
                    fiches[i].text = "Sans prélèvement";
                    continue;
                }
                var c = _plateau[i];
                // Les trois colonnes ont la même échelle et partent du sommet du tube.
                tubes[i].anchorMin = new Vector2(0, 1 - c.EpaisseurKm / _profil.MaximumKm);
                ((RectTransform)tubes[i].GetChild(0)).anchorMin =
                    new Vector2(0, 1 - c.SuperieureKm / c.EpaisseurKm);
                int n = TexteNombre.EcrireNombre(_tampon, 0, c.Pourcent, 0);
                n = TexteNombre.EcrireTexte(_tampon, n, " %   ·   x = ");
                n = TexteNombre.EcrireNombre(_tampon, n, c.AbscisseKm, 1);
                n = TexteNombre.EcrireTexte(_tampon, n, " km\nSup. ");
                n = TexteNombre.EcrireNombre(_tampon, n, c.SuperieureKm, 1);
                n = TexteNombre.EcrireTexte(_tampon, n, "  +  inf. ");
                n = TexteNombre.EcrireNombre(_tampon, n, c.InferieureKm, 1);
                n = TexteNombre.EcrireTexte(_tampon, n, "\nTotal  ");
                n = TexteNombre.EcrireNombre(_tampon, n, c.EpaisseurKm, 1);
                n = TexteNombre.EcrireTexte(_tampon, n, " km");
                fiches[i].SetCharArray(_tampon, 0, n);
            }
        }
    }
}
