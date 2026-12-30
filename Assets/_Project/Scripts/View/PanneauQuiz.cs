using CollisionPlaques.Simulation;
using TMPro;
using UnityEngine;

namespace CollisionPlaques.View
{
    /// <summary>
    /// Panneau du quiz (poste de terrain) : une question, trois réponses, une explication tirée du modèle.
    /// Aucun Update : l'affichage ne change qu'au clic (ou au toucher du doigt).
    /// </summary>
    public sealed class PanneauQuiz : MonoBehaviour
    {
        [SerializeField] CoupeDeformation coupe;
        [SerializeField] TMP_Text enonce;
        [SerializeField] UnityEngine.UI.Button[] boutonsChoix;
        [SerializeField] TMP_Text[] libellesChoix;
        [SerializeField] TMP_Text retour;
        [SerializeField] UnityEngine.UI.Button boutonSuivant;
        [SerializeField] TMP_Text libelleSuivant;

        static readonly Color Neutre = new Color(0.30f, 0.33f, 0.38f, 1f);
        static readonly Color Juste = new Color(0.30f, 0.62f, 0.36f, 1f);
        static readonly Color Faux = new Color(0.70f, 0.28f, 0.22f, 1f);

        QuizCollision _quiz;
        UnityEngine.Events.UnityAction[] _actions;

        void Awake()
        {
            if (coupe == null) coupe = FindAnyObjectByType<CoupeDeformation>();
            _actions = new UnityEngine.Events.UnityAction[boutonsChoix.Length];
            for (int i = 0; i < boutonsChoix.Length; i++)
            {
                int c = i;
                _actions[i] = () => Choisir(c);
                boutonsChoix[i].onClick.AddListener(_actions[i]);
            }
            boutonSuivant.onClick.AddListener(Suivant);
        }

        void Start()
        {
            _quiz = new QuizCollision(coupe.Modele);
            Afficher();
        }

        void OnDestroy()
        {
            for (int i = 0; i < boutonsChoix.Length; i++)
                if (boutonsChoix[i] != null && _actions != null) boutonsChoix[i].onClick.RemoveListener(_actions[i]);
            if (boutonSuivant != null) boutonSuivant.onClick.RemoveListener(Suivant);
        }

        void Choisir(int c)
        {
            if (_quiz.Termine || _quiz.DejaRepondu) return;
            _quiz.Repondre(c);
            Afficher();
        }

        void Suivant()
        {
            if (_quiz.Termine) _quiz.Recommencer();
            else if (_quiz.DejaRepondu) _quiz.Suivante();
            Afficher();
        }

        void Afficher()
        {
            if (_quiz.Termine)
            {
                enonce.text = "<b>Quiz terminé</b>\nScore : " + _quiz.Score + " / " + QuizCollision.NombreQuestions;
                for (int i = 0; i < boutonsChoix.Length; i++) boutonsChoix[i].gameObject.SetActive(false);
                retour.text = "Fais glisser le curseur jusqu'à 100 % pour revoir la racine et le relief.";
                libelleSuivant.text = "Recommencer le quiz";
                boutonSuivant.gameObject.SetActive(true);
                return;
            }

            int q = _quiz.Index;
            enonce.text = "<b>Question " + (q + 1) + " / " + QuizCollision.NombreQuestions + "</b>\n" + _quiz.Enonce(q);
            for (int i = 0; i < boutonsChoix.Length; i++)
            {
                bool visible = i < _quiz.NombreChoix(q);
                boutonsChoix[i].gameObject.SetActive(visible);
                if (!visible) continue;
                libellesChoix[i].text = _quiz.ChoixTexte(q, i);
                Color c = Neutre;
                if (_quiz.DejaRepondu)
                {
                    if (i == _quiz.BonneReponse(q)) c = Juste;
                    else if (i == _quiz.ReponseDonnee) c = Faux;
                }
                Teinter(boutonsChoix[i], c);
            }

            if (_quiz.DejaRepondu)
            {
                bool juste = _quiz.ReponseDonnee == _quiz.BonneReponse(q);
                retour.text = (juste ? "<color=#7FD08A>Juste !</color> " : "<color=#E38A7A>Pas tout à fait.</color> ") + _quiz.Explication(q);
                libelleSuivant.text = q + 1 < QuizCollision.NombreQuestions ? "Question suivante" : "Voir le score";
                boutonSuivant.gameObject.SetActive(true);
            }
            else
            {
                retour.text = "Astuce : regarde la coupe à 100 % avant de répondre.";
                boutonSuivant.gameObject.SetActive(false);
            }
        }

        static void Teinter(UnityEngine.UI.Button b, Color c)
        {
            var cb = b.colors;
            cb.normalColor = c;
            cb.selectedColor = c;
            cb.disabledColor = c;
            b.colors = cb;
        }
    }
}
