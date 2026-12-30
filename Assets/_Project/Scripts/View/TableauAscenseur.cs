using CollisionPlaques.Interaction;
using CollisionPlaques.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CollisionPlaques.View
{
    [DefaultExecutionOrder(200)]
    public sealed class TableauAscenseur : MonoBehaviour
    {
        [SerializeField] AscenseurGeologique ascenseur;
        [SerializeField] PanneauProgression principal;
        [SerializeField] ComparaisonInstants comparaison;
        [SerializeField] TMP_Text profondeur, progression, mode, etat, lecture, memoire;
        [SerializeField] Slider curseur;
        readonly char[] _texte = new char[96];
        int _dernierDixieme = int.MinValue, _dernierPourcent = -1;
        string _etape;

        void LateUpdate()
        {
            if (!ascenseur.Occupe) return;
            float p = principal.Progression;
            if (curseur.value != p) curseur.SetValueWithoutNotify(p);
            int entier = Mathf.RoundToInt(p);
            if (_dernierPourcent != entier || _etape != principal.EtapeCourante)
            {
                _dernierPourcent = entier;
                _etape = principal.EtapeCourante;
                int n = TexteNombre.EcrireTexte(_texte, 0, _etape);
                n = TexteNombre.EcrireTexte(_texte, n, "   ·   ");
                n = TexteNombre.EcrireNombre(_texte, n, entier, 0);
                n = TexteNombre.EcrireTexte(_texte, n, " %");
                progression.SetCharArray(_texte, 0, n);
            }
            var profil = ascenseur.Profil;
            float y = ascenseur.Niveau;
            float km = profil.ProfondeurKm(y);
            int dixieme = Mathf.RoundToInt(km * 10f);
            if (dixieme != _dernierDixieme)
            {
                _dernierDixieme = dixieme;
                int n = TexteNombre.EcrireTexte(_texte, 0, dixieme < 0 ? "Au-dessus de la surface   " : "Profondeur   ");
                n = TexteNombre.EcrireNombre(_texte, n, Mathf.Abs(km), 1);
                n = TexteNombre.EcrireTexte(_texte, n, " km");
                profondeur.SetCharArray(_texte, 0, n);
            }
            const float marge = 0.0075f;
            string zone = y > profil.Surface + marge ? "Au-dessus du relief" :
                y >= profil.Surface - marge ? "Surface" :
                y > profil.Limite + marge ? "Croûte supérieure" :
                y >= profil.Limite - marge ? "Limite des deux couches" :
                y > profil.Base + marge ? "Croûte inférieure" :
                y >= profil.Base - marge ? "Limite croûte–manteau" : "Manteau";
            etat.text = ascenseur.EnMouvement ? "En trajet · Arrêt possible" : zone;
            mode.text = ascenseur.Direct ? "Mode direct" : "Mode lent";
            lecture.text = principal.EnLecture ? "Pause" : "Lecture";
            memoire.text = comparaison.InstantActif ? "Effacer A" : "Mémoriser A";
        }
    }
}
