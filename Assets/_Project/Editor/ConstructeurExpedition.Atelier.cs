using CollisionPlaques.Interaction;
using CollisionPlaques.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using Unity.XR.CoreUtils;

namespace CollisionPlaques.EditorOutils
{
    public static partial class ConstructeurExpedition
    {
        static void ConstruireAtelier(Transform racine)
        {
            var musee=GameObject.Find("Musee").transform;
            var ancien=musee.Find("Atelier");
            if(ancien) Object.DestroyImmediate(ancien.gameObject);
            var parent=Enfant(musee,"Atelier");
            parent.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            var c=parent.gameObject.AddComponent<AtelierCoupe>();
            c.expedition=racine.gameObject;
            c.origine=Object.FindAnyObjectByType<XROrigin>();
            c.vue=c.origine.Camera;
            c.ar=c.vue.GetComponent<ARCameraManager>();
            if(!c.ar)c.ar=c.vue.gameObject.AddComponent<ARCameraManager>();
            c.ar.enabled=false;
            c.session=Object.FindAnyObjectByType<ARSession>(FindObjectsInactive.Include).gameObject;
            c.principal=Object.FindAnyObjectByType<PanneauProgression>();
            var annotation=Enfant(parent,"Tracés");
            annotation.localPosition=musee.Find("Coupe").localPosition+Vector3.back*.253f;
            annotation.localRotation=Quaternion.identity;
            annotation.gameObject.AddComponent<MeshFilter>();
            var rendu=annotation.gameObject.AddComponent<MeshRenderer>();
            var mat=Mat("Observations",Color.white);
            mat.shader=Shader.Find("Expedition/TraitsCoupe");
            EditorUtility.SetDirty(mat);
            rendu.sharedMaterial=mat;
            rendu.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            c.trace=annotation.gameObject.AddComponent<TraceCoupe>();
            c.trace.coupe=musee.Find("Coupe").GetComponent<CoupeDeformation>();
            AudioSource Canal(float x,string nom)
            {
                var t=Enfant(parent,nom);
                t.localPosition=new Vector3(x,1,.55f);
                var a=t.gameObject.AddComponent<AudioSource>();
                a.playOnAwake=false;a.loop=true;a.spatialBlend=1;a.maxDistance=4;
                a.rolloffMode=AudioRolloffMode.Linear;
                a.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(DossierAudio+"/"+nom+".wav");
                return a;
            }
            c.trace.contraction=Canal(-.67f,"Grondement_Collision");
            c.trace.epaisseur=Canal(.67f,"Vent_Altitude");
            var ui=PanneauMonde(parent,"Observatoire",new Vector2(750,755),c.vue).transform;
            ui.SetLocalPositionAndRotation(new Vector3(1.12f,1.24f,.63f),Quaternion.Euler(9,48,0));
            ui.localScale=Vector3.one*.00112f;
            var or=new Color(1,.8f,.44f);
            TexteUI(ui,"Titre","<b>Observer la déformation</b>",new Vector2(0,320),new Vector2(705,65),43).color=or;
            c.aide=TexteUI(ui,"Aide","Choisis une observation",new Vector2(0,218),new Vector2(696,135),31);
            c.boutons=new Button[14];
            var noms=new[]{"Sans tracé","Grille","Roches","Contraction","Plis et failles","Départ","Contact","65 %","100 %","Écouter","Sur table","− 5 cm","+ 5 cm","Recentrer"};
            var hauteur=PanneauMonde(parent,"Hauteur",new Vector2(750,105),c.vue).transform;
            hauteur.SetLocalPositionAndRotation(ui.localPosition+ui.localRotation*Vector3.up*.49f,ui.localRotation);
            hauteur.localScale=ui.localScale;
            c.ajustement=hauteur.gameObject;
            for(int i=0;i<14;i++)
            {
                bool haut=i>=11;
                int colonnes=i<3||haut?3:i>=5&&i<=8?4:2;
                int debut=haut?11:i>=9?9:i>=5?5:i>=3?3:0;
                float y=haut?0:i>=9?-298:i>=5?-171:i>=3?-32:83;
                float largeur=704f/colonnes;
                c.boutons[i]=Touche(haut?hauteur:ui,"Choix"+i,noms[i],(i-debut+.5f)*largeur-352,y,largeur-10,88,out var label,30);
                if(i==9)c.son=label;
                if(i==10)c.table=label;
            }
            c.ajustement.SetActive(false);
        }
    }
}
