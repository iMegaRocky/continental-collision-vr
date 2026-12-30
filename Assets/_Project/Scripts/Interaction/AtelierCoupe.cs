using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using CollisionPlaques.Simulation;
using CollisionPlaques.View;
using TMPro;

namespace CollisionPlaques.Interaction
{
    public sealed class AtelierCoupe : MonoBehaviour
    {
        public TraceCoupe trace;
        public PanneauProgression principal;
        public TMP_Text aide, son, table;
        public GameObject expedition, session, ajustement;
        public ARCameraManager ar;
        public Camera vue;
        public Unity.XR.CoreUtils.XROrigin origine;
        public Button[] boutons;
        LocomotionProvider[] locomotion;
        bool[] actifs;
        CharacterController corps;
        bool actifCorps, mixte;
        Vector3 position, taille;
        Quaternion rotation;
        Color fond;
        CameraClearFlags ciel;
        float hauteur=.8f;
        Transform Musee => transform.parent;
        static readonly string[] consignes={
            "Choisis une vue et rapproche les poignées. Pince le majeur gauche pour la tablette.",
            "Les cases se resserrent et grandissent. Leur aire reste constante dans le modèle.",
            "Chaque carré suit une roche. Le trait relie sa position au contact à sa position actuelle.",
            "Raccourcissement local   ·   Bleu 0 %   /   Rouge 50 % au centre à la fin.",
            "Après contact, plis et chevauchements illustratifs. Rupture non calculée."};
        void Start()
        {
            locomotion=origine.GetComponentsInChildren<LocomotionProvider>(true);
            actifs=new bool[locomotion.Length];
            corps=origine.GetComponent<CharacterController>();
            for(int i=0;i<5;i++){int k=i;boutons[i].onClick.AddListener(()=>Mode(k));}
            boutons[5].onClick.AddListener(()=>Instant(0));
            boutons[6].onClick.AddListener(()=>Instant(trace.coupe.ContactPourcent));
            boutons[7].onClick.AddListener(()=>Instant(65));
            boutons[8].onClick.AddListener(()=>Instant(100));
            boutons[9].onClick.AddListener(Son);
            boutons[10].onClick.AddListener(Table);
            boutons[11].onClick.AddListener(()=>Monter(-.05f));
            boutons[12].onClick.AddListener(()=>Monter(.05f));
            boutons[13].onClick.AddListener(Placer);
            Mode(0);
        }
        void Instant(float p){principal.PlacerProgression(p); if(trace.mode!=0)principal.ChoisirCoupe();}
        void Mode(int i)
        {
            trace.mode=i;
            if(i!=0)principal.ChoisirCoupe();
            aide.text=consignes[i];
            for(int j=0;j<5;j++) boutons[j].image.color=i==j?new Color(.06f,.43f,.47f):new Color(.16f,.29f,.35f);
        }
        void Son()
        {
            trace.son=!trace.son;
            son.text=trace.son?"Son actif":"Écouter";
            aide.text=trace.son?"Son illustratif. À gauche, le raccourcissement. À droite, l’épaississement.":consignes[trace.mode];
        }
        void Monter(float pas)
        {
            float h=ObservationsCoupe.HauteurTable(hauteur,pas);
            Musee.position+=Vector3.up*(h-hauteur);
            hauteur=h;
        }
        void Placer()
        {
            var direction=Vector3.ProjectOnPlane(vue.transform.forward,Vector3.up);
            if(direction.sqrMagnitude<.01f) direction=origine.transform.forward;
            var r=Quaternion.LookRotation(direction,Vector3.up);
            var centre=vue.transform.position+r*Vector3.forward*1.05f;
            centre.y=origine.transform.position.y+hauteur;
            Musee.localScale=Vector3.one*.6f;
            Musee.SetPositionAndRotation(centre-r*(new Vector3(0,.9f,1.1f)*.6f),r);
        }
        void Table()
        {
            if(mixte){Retour();return;}
            if(expedition.GetComponentInChildren<AscenseurGeologique>().Occupe ||
               expedition.GetComponentInChildren<CommandeMission>().Active)
            {aide.text="Termine la mission et quitte la cabine avant de passer sur table.";return;}
            position=Musee.position;rotation=Musee.rotation;taille=Musee.localScale;
            fond=vue.backgroundColor;ciel=vue.clearFlags;
            for(int i=0;i<locomotion.Length;i++){actifs[i]=locomotion[i].enabled;locomotion[i].enabled=false;}
            actifCorps=corps.enabled;corps.enabled=false;
            mixte=true;
            if(!Application.isEditor){session.SetActive(true);ar.enabled=true;}
            vue.clearFlags=CameraClearFlags.SolidColor;
            vue.backgroundColor=Application.isEditor?new Color(.09f,.15f,.2f):Color.clear;
            expedition.SetActive(false);
            table.text="Retour VR";ajustement.SetActive(true);
            Placer();
            aide.text=Application.isEditor?"Aperçu sur Mac sans caméra réelle.":"Place le socle sur la table avec les boutons de hauteur.";
        }
        void Retour()
        {
            mixte=false;
            Musee.localScale=taille;Musee.SetPositionAndRotation(position,rotation);
            if(!Application.isEditor){ar.enabled=false;session.SetActive(false);}
            vue.clearFlags=ciel;vue.backgroundColor=fond;
            expedition.SetActive(true);
            origine.MoveCameraToWorldLocation(new Vector3(0,vue.transform.position.y,3.6f));
            origine.MatchOriginUpCameraForward(Vector3.up,Vector3.forward);
            corps.enabled=actifCorps;
            for(int i=0;i<locomotion.Length;i++)locomotion[i].enabled=actifs[i];
            table.text="Sur table";ajustement.SetActive(false);aide.text=consignes[trace.mode];
        }
    }
}
