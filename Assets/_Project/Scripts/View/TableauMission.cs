using CollisionPlaques.Interaction;
using CollisionPlaques.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CollisionPlaques.View
{
    /// <summary>Le panneau du poste et le guide en cabine lisent la même mission.</summary>
    [DefaultExecutionOrder(210)]
    public sealed class TableauMission : MonoBehaviour
    {
        [SerializeField] CommandeMission commande;
        [SerializeField] AscenseurGeologique ascenseur;
        [SerializeField] GameObject guideCabine, accueil, prediction, bilan;
        [SerializeField] TMP_Text etape, consigne, estimation, maximum, mesures, rapport, resultat, libelle;
        [SerializeField] Slider curseur;
        [SerializeField] Button action, quitter;
        [SerializeField] RectTransform[] segments;

        enum Page { Masquee, Accueil, Prediction, Ancienne, Nouvelle, Revelation, Bilan, Reprise }
        Page _page;
        readonly char[] _texte = new char[320];
        int _n, _derniereValeur, _nombreVisible;
        bool _dansCabine;

        void Start()
        {
            curseur.minValue = 0;
            curseur.maxValue = commande.MaximumKm;
            Km(commande.MaximumKm);
            Ecrire(maximum);
            curseur.onValueChanged.AddListener(commande.Predire);
            action.onClick.AddListener(commande.Avancer);
            quitter.onClick.AddListener(commande.Quitter);
        }

        void OnDestroy()
        {
            if (curseur) curseur.onValueChanged.RemoveListener(commande.Predire);
            if (action) action.onClick.RemoveListener(commande.Avancer);
            if (quitter) quitter.onClick.RemoveListener(commande.Quitter);
        }

        Page PageActuelle()
        {
            if (guideCabine && (!commande.DansCabine || !commande.Active)) return Page.Masquee;
            if (!commande.Active) return Page.Accueil;
            if (!commande.RepereValide) return Page.Reprise;
            switch (commande.Mission.Etape)
            {
                case EtapeRacine.Prediction: return Page.Prediction;
                case EtapeRacine.AncienneBase: return Page.Ancienne;
                case EtapeRacine.NouvelleBase: return Page.Nouvelle;
                default: return commande.BilanVisible ? Page.Bilan : Page.Revelation;
            }
        }

        void LateUpdate()
        {
            Page page = PageActuelle();
            if (page != _page || _dansCabine != commande.DansCabine) Afficher(page);
            if (page == Page.Masquee) return;
            consigne.text = commande.Consigne;
            libelle.text = commande.LibelleAction;
            action.interactable = commande.ActionPossible;

            if (page == Page.Prediction)
            {
                float valeur = commande.EstimationKm;
                if (curseur.value != valeur) curseur.SetValueWithoutNotify(valeur);
                if (!Changement(valeur)) return;
                Km(valeur);
                Ecrire(estimation);
            }
            else if (page == Page.Ancienne || page == Page.Nouvelle)
            {
                float profondeur = _dansCabine ? ascenseur.Profondeur : 0f;
                if (Changement(profondeur)) Relever(commande.Mission, profondeur);
            }
            else if (page == Page.Revelation || page == Page.Bilan)
            {
                int nombre = commande.SegmentsReveles;
                if (_nombreVisible == nombre) return;
                _nombreVisible = nombre;
                for (int i = 0; i < segments.Length; i++)
                    segments[i].gameObject.SetActive(i < nombre);
            }
        }

        bool Changement(float km)
        {
            int centieme = Mathf.FloorToInt(km * 100f + 0.5f);
            if (_derniereValeur == centieme) return false;
            _derniereValeur = centieme;
            return true;
        }

        void Afficher(Page page)
        {
            _page = page;
            _dansCabine = commande.DansCabine;
            if (guideCabine) guideCabine.SetActive(page != Page.Masquee);
            if (page == Page.Masquee) return;
            _derniereValeur = int.MinValue;
            _nombreVisible = -1;
            etape.text = page switch
            {
                Page.Accueil => "MISSION DE TERRAIN",
                Page.Prediction => "01   /   PRÉDICTION",
                Page.Ancienne => "02   /   ANCIENNE BASE",
                Page.Nouvelle => "03   /   NOUVELLE BASE",
                Page.Reprise => "MISSION EN PAUSE",
                _ => "04   /   LA RACINE"
            };
            accueil.SetActive(page == Page.Accueil || page == Page.Reprise);
            prediction.SetActive(page == Page.Prediction);
            mesures.gameObject.SetActive(page == Page.Ancienne || page == Page.Nouvelle);
            bool montrerRegle = page == Page.Revelation || page == Page.Bilan;
            bilan.SetActive(montrerRegle);
            if (montrerRegle) Regle(commande.Mission);
            quitter.gameObject.SetActive(commande.Active);
            var rt = (RectTransform)action.transform;
            rt.anchoredPosition = new Vector2(commande.Active ? -153 : 0, -251);
            rt.sizeDelta = new Vector2(commande.Active ? 610 : 916, 99);
        }

        void Relever(MissionRacine m, float profondeur)
        {
            Ajouter("Ta prévision   ");
            Km(m.Prediction);
            if (_page == Page.Nouvelle)
            {
                Ajouter("\n<color=#75E0F8>Ancienne base A   ");
                Km(m.AncienneBaseKm);
                Ajouter("</color>");
            }
            if (_dansCabine)
            {
                Ajouter("\n<color=#FFCA6E>Profondeur   ");
                Km(profondeur);
                Ajouter("</color>");
            }
            else Ajouter("\nMesure depuis la nouvelle surface.");
            Ecrire(mesures);
        }

        void Regle(MissionRacine m)
        {
            for (int i = 0; i < segments.Length; i++)
            {
                float part = m.ReliefKm > 0 ? m.LongueurSegmentKm(i) / m.ReliefKm : 0;
                segments[i].localScale = new Vector3(part, 1, 1);
            }
            Ajouter("<color=#FFCA6E>Relief   ");
            Km(m.ReliefKm);
            Ajouter("</color>       <color=#75E0F8>Racine   ");
            if (_page == Page.Bilan) Km(m.RacineKm);
            else Ajouter("?");
            Ajouter("</color>");
            Ecrire(rapport);
            if (_page == Page.Bilan)
            {
                Nombre(m.EpaisseurKm);
                Ajouter(" − ");
                Nombre(m.AncienneBaseKm);
                Ajouter(" = ");
                Km(m.RacineKm);
                Ajouter(" de racine\nPrévision   ");
                Km(m.Prediction);
                Ajouter("     ·     Écart   ");
                Km(m.EcartKm);
                Ajouter("\nCroûte   ");
                Km(m.EpaisseurKm);
                Ajouter("     ·     Raccourcissement   ");
                Nombre(commande.Raccourcissement * 100, 1);
                Ajouter(" %");
            }
            else Ajouter("Compte les segments bleus sous la base initiale.");
            Ecrire(resultat);
        }

        void Ajouter(string texte) => _n = TexteNombre.EcrireTexte(_texte, _n, texte);
        void Nombre(float x, int decimales = 2) => _n = TexteNombre.EcrireNombre(_texte, _n, x, decimales);
        void Km(float x) { Nombre(x); Ajouter(" km"); }
        void Ecrire(TMP_Text cible) { cible.SetCharArray(_texte, 0, _n); _n = 0; }
    }
}
