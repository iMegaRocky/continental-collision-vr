using System.Globalization;
using UnityEngine;

namespace CollisionPlaques.Simulation
{
    /// <summary>
    /// Quiz de 3 questions sur la collision, sans MonoBehaviour.
    /// Les bonnes réponses ne sont pas écrites en dur : elles sont lues dans le modèle en fin de collision
    /// (épaississement, partage relief / racine, raccourcissement). Aucune allocation après le constructeur.
    /// </summary>
    public sealed class QuizCollision
    {
        public const int NombreQuestions = 3;

        static readonly string[] Enonces =
        {
            "Quand la croûte s'épaissit, où part la plus grande partie de l'épaississement ?",
            "En fin de collision, au contact, l'épaisseur de la croûte est…",
            "Pendant la collision, la largeur de la zone déformée…",
        };

        static readonly string[][] Choix =
        {
            new[] { "Vers le haut : le relief", "Vers le bas : la racine", "Moitié en haut, moitié en bas" },
            new[] { "Inchangée", "Environ doublée", "Divisée par deux" },
            new[] { "S'allonge", "Ne change pas", "Raccourcit" },
        };

        readonly int[] _bonnes = new int[NombreQuestions];
        readonly string[] _explications = new string[NombreQuestions];
        readonly bool[] _reussies = new bool[NombreQuestions];

        /// <summary>Index de la question courante (NombreQuestions quand le quiz est terminé).</summary>
        public int Index { get; private set; }
        /// <summary>Réponse donnée à la question courante (−1 si pas encore répondu).</summary>
        public int ReponseDonnee { get; private set; } = -1;
        public int Score { get; private set; }
        public bool Termine => Index >= NombreQuestions;
        public bool DejaRepondu => ReponseDonnee >= 0;

        public QuizCollision(CollisionModel modele)
        {
            // Lecture du modèle en fin de collision, puis retour à la progression d'origine.
            float avant = Mathf.Max(0f, modele.Progression);
            modele.Preparer(1f);
            float relief = modele.ReliefAuContact;
            float racine = modele.RacineAuContact;
            float facteur = 1f + (relief + racine) / modele.EpaisseurInitiale;
            float raccourcissement = modele.Raccourcissement;
            modele.Preparer(avant);

            // Virgule décimale sans dépendre des cultures installées sur le casque (IL2CPP).
            var fr = new NumberFormatInfo { NumberDecimalSeparator = "," };

            _bonnes[0] = racine > 1.2f * relief ? 1 : relief > 1.2f * racine ? 0 : 2;
            _explications[0] = string.Format(fr,
                "Racine ≈ {0:0.#} × le relief : la croûte légère « flotte » sur le manteau plus dense (isostasie).",
                relief > 0f ? racine / relief : 0f);

            float[] cibles = { 1f, 2f, 0.5f };
            _bonnes[1] = PlusProche(facteur, cibles);
            _explications[1] = string.Format(fr,
                "Au contact, la croûte est {0:0.#} fois plus épaisse qu'au départ.", facteur);

            _bonnes[2] = raccourcissement > 0.01f ? 2 : raccourcissement < -0.01f ? 0 : 1;
            _explications[2] = string.Format(fr,
                "La zone raccourcit d'environ {0:0} % : ce que la croûte perd en largeur, elle le gagne en épaisseur.",
                raccourcissement * 100f);
        }

        public string Enonce(int i) => Enonces[i];
        public string ChoixTexte(int i, int c) => Choix[i][c];
        public int NombreChoix(int i) => Choix[i].Length;
        public int BonneReponse(int i) => _bonnes[i];
        public string Explication(int i) => _explications[i];

        /// <summary>Enregistre la réponse à la question courante. Retourne vrai si elle est juste.</summary>
        public bool Repondre(int choix)
        {
            if (Termine || DejaRepondu) return false;
            ReponseDonnee = choix;
            bool juste = choix == _bonnes[Index];
            _reussies[Index] = juste;
            if (juste) Score++;
            return juste;
        }

        /// <summary>Passe à la question suivante (seulement après avoir répondu).</summary>
        public void Suivante()
        {
            if (Termine || !DejaRepondu) return;
            Index++;
            ReponseDonnee = -1;
        }

        public void Recommencer()
        {
            Index = 0;
            Score = 0;
            ReponseDonnee = -1;
            for (int i = 0; i < NombreQuestions; i++) _reussies[i] = false;
        }

        static int PlusProche(float valeur, float[] cibles)
        {
            int meilleur = 0;
            for (int i = 1; i < cibles.Length; i++)
                if (Mathf.Abs(cibles[i] - valeur) < Mathf.Abs(cibles[meilleur] - valeur)) meilleur = i;
            return meilleur;
        }
    }
}
