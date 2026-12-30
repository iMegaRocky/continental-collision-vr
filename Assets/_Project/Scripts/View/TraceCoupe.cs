using UnityEngine;
using CollisionPlaques.Simulation;

namespace CollisionPlaques.View
{
    // Une seule géométrie pour toutes les annotations de la maquette.
    public sealed class TraceCoupe : MonoBehaviour
    {
        public CoupeDeformation coupe;
        public AudioSource contraction, epaisseur;
        public int mode;
        public bool son;
        readonly Vector3[] points = new Vector3[4096];
        readonly Color[] couleurs = new Color[4096];
        readonly int[] indices = new int[6144];
        Mesh mesh;
        int n, dernier = -1;
        float progression = -1;
        readonly Color or = new Color(1,.67f,.1f), bleu = new Color(.12f,.87f,1), noir = new Color(.025f,.05f,.1f);

        void Awake()
        {
            mesh = new Mesh {name="Observations"};
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            for(int i=0,j=0;i<points.Length;i+=4)
            {
                indices[j++]=i; indices[j++]=i+1; indices[j++]=i+2;
                indices[j++]=i; indices[j++]=i+2; indices[j++]=i+3;
            }
        }
        void OnDestroy(){ if(mesh) Destroy(mesh); }

        void Trait(Vector2 a,Vector2 b,float largeur,Color c,float z=0)
        {
            Vector2 v = Vector2.Perpendicular(b-a).normalized * largeur * .5f;
            Vector3 d = Vector3.back*z;
            points[n]=(Vector3)(a-v)+d; points[n+1]=(Vector3)(b-v)+d;
            points[n+2]=(Vector3)(b+v)+d; points[n+3]=(Vector3)(a+v)+d;
            for(int i=0;i<4;i++) couleurs[n++]=c;
        }
        void LateUpdate()
        {
            var m=coupe.Modele;
            if(dernier==mode && progression==m.Progression && son==contraction.isPlaying) return;
            if(son)
            {
                var s=ObservationsCoupe.Intensites(m);
                contraction.volume=s.x*.65f; epaisseur.volume=s.y*.18f;
                contraction.pitch=.55f+s.x; epaisseur.pitch=.8f+s.y;
                if(!contraction.isPlaying){contraction.Play(); epaisseur.Play();}
            }
            else if(contraction.isPlaying){contraction.Stop(); epaisseur.Stop();}
            dernier=mode; progression=m.Progression; n=0;
            for(int c=-1;c<=1;c+=2)
            {
                if(mode==1 || mode==3)
                {
                    for(int i=0;i<=64;i++)
                    {
                        float u=m.LongueurPlaque*i/64f;
                        var a=ObservationsCoupe.Roche(m,c,u,0);
                        var b=ObservationsCoupe.Roche(m,c,u,1);
                        if(mode==1 && i%4==0) Trait(a,b,.002f,Color.white);
                        if(i==0) continue;
                        float avant=m.LongueurPlaque*(i-1)/64f;
                        if(mode==3)
                        {
                            var teinte=Color.Lerp(new Color(.015f,.24f,.52f),new Color(1,.14f,.025f),2*ObservationsCoupe.Contraction(m,u));
                            points[n]=ObservationsCoupe.Roche(m,c,avant,0);points[n+1]=a;
                            points[n+2]=b;points[n+3]=ObservationsCoupe.Roche(m,c,avant,1);
                            for(int j=0;j<4;j++) couleurs[n++]=teinte;
                        }
                        else for(int j=0;j<=5;j++) Trait(ObservationsCoupe.Roche(m,c,avant,j/5f),ObservationsCoupe.Roche(m,c,u,j/5f),.002f,Color.white);
                    }
                }
                if(mode==2)
                for(int i=0;i<6;i++) for(int j=1;j<=3;j++)
                {
                    float u=.02f+i*.06f,h=j*.25f;
                    var a=ObservationsCoupe.Roche(m,c,u,h);
                    var b=new Vector2(c*u,h*m.EpaisseurInitiale);
                    Trait(b,a,.003f,Color.white);
                    Trait(a-Vector2.up*.011f,a+Vector2.up*.011f,.022f,noir,.001f);
                    Trait(a-Vector2.up*.008f,a+Vector2.up*.008f,.016f,c<0?bleu:or,.002f);
                }
                if(mode==4 && m.Avancee>0)
                {
                    for(int j=1;j<=5;j++) for(int k=0;k<2;k++)
                    for(int i=0;i<32;i++)
                        Trait(ObservationsCoupe.Pli(m,c,j/6f,k==0,i/32f),ObservationsCoupe.Pli(m,c,j/6f,k==0,(i+1)/32f),.004f,j%2==0?or:Color.white);
                    Vector2 precedent=default;
                    for(int i=0;i<=24;i++)
                    {
                        float h=i/24f;
                        var a=ObservationsCoupe.Roche(m,c,ObservationsCoupe.PlanDeFaille(h)*m.DemiLargeurZone,h);
                        if(i>0) Trait(precedent,a,.006f,noir,.001f);
                        precedent=a;
                    }
                }
            }
            mesh.SetVertices(points);
            mesh.SetColors(couleurs);
            mesh.SetIndices(indices,0,n/4*6,MeshTopology.Triangles,0,false);
            mesh.bounds=new Bounds(Vector3.zero,Vector3.one*2);
        }
    }
}
