using System.Globalization;
using CollisionPlaques.Simulation;
using CollisionPlaques.View;
using UnityEngine;

namespace CollisionPlaques.Interaction
{
    /// <summary>Un même parcours facultatif sur le poste de terrain et dans la cabine.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class CommandeMission : MonoBehaviour
    {
        [SerializeField] PanneauProgression principal;
        [SerializeField] CoupeDeformation coupe;
        [SerializeField] ComparaisonInstants comparaison;
        [SerializeField] AscenseurGeologique ascenseur;

        enum ActionMission { Debut, Prediction, Reprendre, Entrer, Ancienne, Nouvelle, Trajet, Reveler, Animation, Bilan }

        float _estimation = -1f;
        string _consignePrediction, _consigneBilan;
        const float SecondesParSegment = 0.55f;

        public MissionRacine Mission { get; private set; }
        public bool Active { get; private set; }
        public bool DansCabine => ascenseur.Occupe;
        public bool Occupee => ascenseur.EnMouvement;
        public float MaximumKm => principal.EpaisseurKm;
        public float EstimationKm => _estimation < 0f ? MaximumKm * 0.5f : _estimation;
        public float Raccourcissement => coupe.Modele.Raccourcissement;
        public float Revelation { get; private set; }
        public int SegmentsReveles => Active ? Mathf.FloorToInt(Revelation * Mission.NombreSegments) : 0;
        public bool BilanVisible => Active && Revelation >= 1f && RepereValide;
        public bool ActionPossible => !Occupee && Action != ActionMission.Animation;

        // Une manipulation libre ne doit jamais compter comme une mesure au mauvais instant.
        public bool RepereValide => Active && !principal.EnLecture && comparaison.InstantActif
            && Mathf.Approximately(comparaison.PourcentA, coupe.ContactPourcent)
            && Mathf.Approximately(principal.Progression,
                Mission.Etape == EtapeRacine.Prediction ? coupe.ContactPourcent : 100f);

        ActionMission Action
        {
            get
            {
                if (!Active) return ActionMission.Debut;
                if (Occupee) return ActionMission.Trajet;
                if (!RepereValide) return ActionMission.Reprendre;
                if (Mission.Etape == EtapeRacine.Prediction) return ActionMission.Prediction;
                if (Mission.Etape == EtapeRacine.Bilan)
                    return BilanVisible ? ActionMission.Bilan : ActionMission.Animation;
                if (!DansCabine) return ActionMission.Entrer;
                if (Mission.Etape == EtapeRacine.AncienneBase) return ActionMission.Ancienne;
                return Mathf.Abs(ascenseur.Niveau - ascenseur.Profil.Base) < 0.0001f
                    ? ActionMission.Reveler : ActionMission.Nouvelle;
            }
        }

        public string Consigne => Action switch
        {
            ActionMission.Debut => "Jusqu’où la montagne plonge-t-elle sous la base initiale de la croûte ?",
            ActionMission.Prediction => _consignePrediction,
            ActionMission.Reprendre => "Rétablis les repères de mesure ou quitte la mission pour explorer librement.",
            ActionMission.Entrer => "Rejoins la cabine pour mesurer les deux bases depuis la surface actuelle.",
            ActionMission.Ancienne => "Rejoins la ligne bleue A. Elle marque la base de la croûte avant épaississement.",
            ActionMission.Nouvelle => "Note la profondeur de A puis rejoins la limite actuelle entre croûte et manteau.",
            ActionMission.Trajet => "Observe la coupe. Tu peux interrompre le trajet avec ARRÊT.",
            ActionMission.Reveler => "La différence entre les deux profondeurs donne la hauteur de la racine.",
            ActionMission.Animation => "Compare les segments. Chacun mesure une hauteur de relief.",
            _ => _consigneBilan
        };

        public string LibelleAction => Action switch
        {
            ActionMission.Debut => DansCabine ? "Démarrer au poste" : "Démarrer",
            ActionMission.Prediction => "Lancer la collision",
            ActionMission.Reprendre => "Rétablir les repères",
            ActionMission.Entrer => "Entrer en cabine",
            ActionMission.Ancienne => "Ancienne base",
            ActionMission.Nouvelle => "Nouvelle base",
            ActionMission.Trajet => "En trajet…",
            ActionMission.Reveler => "Révéler la racine",
            ActionMission.Animation => "Comparaison…",
            _ => DansCabine ? "Rejouer au poste" : "Rejouer"
        };

        // Après l'Awake de la coupe, avant le premier affichage des deux tableaux.
        void Awake()
        {
            Mission = new MissionRacine(coupe.Modele, principal.EpaisseurKm);
            var fr = new NumberFormatInfo { NumberDecimalSeparator = "," };
            _consignePrediction = string.Format(fr,
                "Au contact, la base est à {0:0.#} km. Estime la racine qui se formera sous cette ligne.",
                Mission.EpaisseurInitialeKm);
            _consigneBilan = string.Format(fr,
                "La croûte se raccourcit et s’épaissit. Ici, le modèle d’Airy donne {0:0.#} km de racine pour 1 km de relief.",
                Mission.Rapport);
        }

        void OnEnable() => principal.Reinitialise += Quitter;

        void OnDisable()
        {
            if (principal) principal.Reinitialise -= Quitter;
            Quitter();
        }

        public void Demarrer()
        {
            if (DansCabine) ascenseur.Sortir();
            Mission.Recommencer();
            Active = true;
            _estimation = MaximumKm * 0.5f;
            Revelation = 0f;
            comparaison.MasquerMesures(true);
            RetablirReperes();
        }

        void RetablirReperes()
        {
            ascenseur.Arreter();
            principal.ChoisirSurface();
            principal.PlacerProgression(coupe.ContactPourcent);
            comparaison.Memoriser();
            if (Mission.Etape != EtapeRacine.Prediction) principal.PlacerProgression(100f);
        }

        public void Predire(float estimationKm)
        {
            if (Active && Mission.Etape == EtapeRacine.Prediction && estimationKm >= 0f && estimationKm <= MaximumKm)
                _estimation = estimationKm;
        }

        public void ValiderPrediction()
        {
            if (Action != ActionMission.Prediction || !Mission.Predire(EstimationKm)) return;
            principal.PlacerProgression(100f);
        }

        public void Avancer()
        {
            if (!ActionPossible) return;
            switch (Action)
            {
                case ActionMission.Debut: Demarrer(); break;
                case ActionMission.Prediction: ValiderPrediction(); break;
                case ActionMission.Reprendre: RetablirReperes(); break;
                case ActionMission.Entrer: ascenseur.Embarquer(); break;
                case ActionMission.Ancienne:
                    ascenseur.AllerBaseInitiale();
                    if (!Occupee) Mission.Mesurer(ascenseur.Profondeur);
                    break;
                case ActionMission.Nouvelle: ascenseur.Aller(ArretGeologique.Racine); break;
                case ActionMission.Reveler: Mission.Mesurer(ascenseur.Profondeur); break;
                case ActionMission.Bilan: Rejouer(); break;
            }
        }

        void LateUpdate()
        {
            if (!RepereValide || Occupee) return;
            // Attendre l'arrêt, même en mode lent. Un passage devant A ne compte pas.
            if (DansCabine && Mission.Etape == EtapeRacine.AncienneBase)
                Mission.Mesurer(ascenseur.Profondeur);
            if (Mission.Etape != EtapeRacine.Bilan || Revelation >= 1f) return;
            float duree = SecondesParSegment * Mathf.Max(1, Mission.NombreSegments);
            Revelation = Mathf.MoveTowards(Revelation, 1f, Mathf.Min(Time.unscaledDeltaTime, 0.05f) / duree);
            if (Revelation >= 1f) comparaison.MasquerMesures(false);
        }

        public void Rejouer() => Demarrer();

        public void Quitter()
        {
            if (!Active) return;
            Active = false;
            Revelation = 0f;
            if (ascenseur) ascenseur.Arreter();
            if (comparaison) comparaison.MasquerMesures(false);
        }
    }
}
