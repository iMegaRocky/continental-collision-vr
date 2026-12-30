using CollisionPlaques.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CollisionPlaques.View
{
    /// <summary>Expériences locales au belvédère. La scène conserve sa progression et ses densités.</summary>
    public sealed class TableauIsostasie : MonoBehaviour
    {
        [SerializeField] PanneauProgression principal;
        [SerializeField] CoupeDeformation coupe;
        [SerializeField] RectTransform colonneA, colonneB;
        [SerializeField] TMP_Text lignes, donneesA, donneesB, conseil, valeur, action;
        [SerializeField] Button equilibre, densites, collisions, erosion, moins, plus, option, reset;
        [SerializeField] Slider curseur;
        LaboratoireIsostasie _labo;
        readonly char[] _texte = new char[256];
        int _n;

        void Start()
        {
            _labo = new LaboratoireIsostasie(coupe.Modele, principal.EpaisseurKm);
            equilibre.onClick.AddListener(() => Choisir(ExperienceAiry.Equilibre));
            densites.onClick.AddListener(() => Choisir(ExperienceAiry.Densites));
            collisions.onClick.AddListener(() => Choisir(ExperienceAiry.Collisions));
            erosion.onClick.AddListener(() => Choisir(ExperienceAiry.Erosion));
            moins.onClick.AddListener(() => Regler(_labo.Valeur - _labo.Pas));
            plus.onClick.AddListener(() => Regler(_labo.Valeur + _labo.Pas));
            option.onClick.AddListener(() => { _labo.Basculer(); Afficher(); });
            reset.onClick.AddListener(() => { _labo.Reinitialiser(); Afficher(); });
            curseur.onValueChanged.AddListener(t => Regler(Mathf.Lerp(_labo.Minimum, _labo.Maximum, t)));
            Choisir(ExperienceAiry.Equilibre);
        }

        void Choisir(ExperienceAiry experience)
        {
            _labo.Choisir(experience);
            void Onglet(Button bouton, ExperienceAiry mode)
            {
                bool actif = mode == experience;
                bouton.image.color = actif ? new Color32(117,224,248,255) : new Color32(41,74,89,255);
                bouton.GetComponentInChildren<TMP_Text>().color = actif ? new Color32(16,34,47,255) : new Color32(255,255,255,255);
            }
            Onglet(equilibre, ExperienceAiry.Equilibre);
            Onglet(densites, ExperienceAiry.Densites);
            Onglet(collisions, ExperienceAiry.Collisions);
            Onglet(erosion, ExperienceAiry.Erosion);
            Afficher();
        }

        void Regler(float v)
        {
            _labo.Regler(v);
            Afficher();
        }

        void Afficher()
        {
            bool actif = _labo.OptionActive;
            float v = _labo.Valeur;
            curseur.SetValueWithoutNotify(Mathf.InverseLerp(_labo.Minimum, _labo.Maximum, v));
            moins.interactable = v > _labo.Minimum;
            plus.interactable = v < _labo.Maximum;
            string titreA, titreB;
            const string debut = "<b>Mesures</b>\nRelief (km)\nRacine (km)\nÉpaisseur (km)\n";
            switch (_labo.Experience)
            {
                case ExperienceAiry.Densites:
                    titreA = "A · Témoin";
                    titreB = "B · Essai";
                    lignes.text = debut + "Croûte (kg/m³)\nManteau (kg/m³)\nRacine / relief";
                    Ajouter(actif ? "B   ·   Manteau   " : "B   ·   Croûte   ");
                    Nombre(v, 0); Ajouter(" kg/m³");
                    action.text = actif ? "Régler la croûte" : "Régler le manteau";
                    conseil.text = "À épaisseur égale, une croûte plus dense s’enfonce plus dans le même manteau.";
                    break;
                case ExperienceAiry.Collisions:
                    titreA = "A"; titreB = "B";
                    lignes.text = debut + "Progression (%)\nContraction (%)\nRacine / relief";
                    Ajouter(actif ? "Progression A   " : "Progression B   ");
                    Nombre(v, 0); Ajouter(" %    ·    Contact à "); Nombre(_labo.ContactPourcent, 0); Ajouter(" %");
                    action.text = actif ? "Régler la collision B" : "Régler la collision A";
                    conseil.text = "Compare la contraction horizontale et l’épaisseur après le contact.";
                    break;
                case ExperienceAiry.Erosion:
                    titreA = "A · Avant"; titreB = "B · Après";
                    lignes.text = debut + "Masse (kt/m²)\nRebond (km)\nPerte nette (km)";
                    Ajouter("Épaisseur érodée   "); Nombre(v, 1); Ajouter(" km");
                    action.text = actif ? "Retirer le rebond" : "Appliquer le rebond";
                    conseil.text = actif ? "La racine remonte. Le rebond compense une partie de la perte de relief."
                        : "Enlève de la roche, puis applique le rebond pour retrouver l’équilibre.";
                    break;
                default:
                    titreA = "A · Initiale"; titreB = "B · Épaissie";
                    lignes.text = debut + "Masse (kt/m²)\nRacine / relief";
                    Ajouter("Relief B   "); Nombre(v); Ajouter(" km    ·    Masses comparées jusqu’à ");
                    Nombre(_labo.CompensationKm, 1); Ajouter(" km de profondeur");
                    action.text = actif ? "Déséquilibrer" : "Montrer l’équilibre";
                    conseil.text = actif ? "Équilibre atteint. Les masses par unité de surface sont égales."
                        : _labo.EcartMasse > 0 ? "B est trop lourde. Abaisse son relief pour égaliser les masses."
                        : "B est trop légère. Augmente son relief pour égaliser les masses.";
                    break;
            }
            Ecrire(valeur);
            Colonne(colonneA, donneesA, titreA, _labo.A, false);
            Colonne(colonneB, donneesB, titreB, _labo.B, true);
        }

        void Colonne(RectTransform fond, TMP_Text sortie, string titre, ColonneAiry c, bool b)
        {
            float echelle = fond.rect.height / (_labo.CompensationKm + _labo.InitialeKm * (coupe.Modele.FacteurMax - 1));
            float baseKm = _labo.CompensationKm - _labo.InitialeKm;
            void Couche(int index, float y, float h)
            {
                var r = (RectTransform)fond.GetChild(index);
                r.anchoredPosition = new Vector2(0, y * echelle);
                r.sizeDelta = new Vector2(fond.rect.width, Mathf.Max(0, h) * echelle);
            }
            Couche(0, 0, baseKm - c.RacineKm);
            Couche(1, baseKm - c.RacineKm, c.RacineKm);
            Couche(2, baseKm, _labo.InitialeKm);
            Couche(3, _labo.CompensationKm, c.ReliefKm);

            Ajouter("<b>"); Ajouter(titre); Ajouter("</b>\n");
            Nombre(c.ReliefKm); Ajouter("\n"); Nombre(c.RacineKm); Ajouter("\n"); Nombre(c.EpaisseurKm);
            Ajouter("\n");
            switch (_labo.Experience)
            {
                case ExperienceAiry.Densites:
                    Nombre(b ? _labo.DensiteCroute : LaboratoireIsostasie.Croute, 0); Ajouter("\n");
                    Nombre(b ? _labo.DensiteManteau : LaboratoireIsostasie.Manteau, 0);
                    break;
                case ExperienceAiry.Collisions:
                    Nombre(b ? _labo.ProgressionB : _labo.ProgressionA, 0); Ajouter("\n");
                    Nombre(c.Raccourcissement * 100, 1);
                    break;
                default: Nombre(c.MasseKtParM2); break;
            }
            Ajouter("\n");
            if (_labo.Experience == ExperienceAiry.Erosion)
            {
                Nombre(b ? _labo.RebondKm : 0); Ajouter("\n");
                Nombre(_labo.A.ReliefKm - c.ReliefKm);
            }
            else if (c.ReliefKm > 0) Nombre(c.Rapport);
            else Ajouter("—");
            Ecrire(sortie);
        }

        void Ajouter(string s) => _n = TexteNombre.EcrireTexte(_texte, _n, s);
        void Nombre(float x, int decimales = 2) => _n = TexteNombre.EcrireNombre(_texte, _n, x, decimales);
        void Ecrire(TMP_Text t) { t.SetCharArray(_texte, 0, _n); _n = 0; }
    }
}
