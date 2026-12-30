using CollisionPlaques.Interaction;
using CollisionPlaques.View;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CollisionPlaques.EditorOutils
{
    public static partial class ConstructeurExpedition
    {
        static void ConstruireRegle(Transform poste)
        {
            // Un canevas non interactif, juste devant la face. Il ne capte aucun rayon XR.
            var go = new GameObject("Règle de terrain", typeof(RectTransform), typeof(Canvas));
            var rt = (RectTransform)go.transform;
            rt.SetParent(poste.Find("Coupe_Terrain"), false);
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            rt.sizeDelta = Vector2.zero;
            rt.localPosition = new Vector3(0, 0, -0.018f);
            rt.localScale = Vector3.one * 0.0025f;
            var nuit = new Color(0.035f,0.095f,0.14f);
            var or = new Color(1f,0.79f,0.33f);
            var prevision = new Color(1f,0.83f,0.68f);
            var bleu = new Color32(117,224,248,255);

            RectTransform Rectangle(Transform parent, string nom, float x, float y, float w, float h, Color couleur)
            {
                var image = new GameObject(nom,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                image.raycastTarget = false;
                image.color = couleur;
                var r = image.rectTransform;
                r.SetParent(parent,false);
                r.anchoredPosition = new Vector2(x,y);
                r.sizeDelta = new Vector2(w,h);
                return r;
            }

            RectTransform Repere(string texte, Color teinte)
            {
                var ligne = Rectangle(rt,texte,0,0,160,5,teinte);
                var etiquette = Rectangle(ligne,"Cartouche",-163,0,174,48,nuit);
                TexteUI(etiquette,"Nom",texte,Vector2.zero,new Vector2(172,46),24).color = teinte;
                return ligne;
            }

            RectTransform Trait(string nom, Color couleur, bool haut)
            {
                var trait = Rectangle(rt,nom,0,0,16,1,couleur);
                trait.pivot = new Vector2(0.5f,haut ? 0 : 1);
                var index = Rectangle(trait,"Repère",56,0,64,64,nuit);
                TexteUI(index,"Valeur",nom,Vector2.zero,new Vector2(62,60),39).color = couleur;
                var cran = Rectangle(trait,"Cran",0,0,76,5,nuit);
                cran.anchorMin = cran.anchorMax = new Vector2(0.5f,haut ? 1 : 0);
                cran.anchoredPosition = Vector2.zero;
                return trait;
            }

            var regle = poste.gameObject.AddComponent<RegleRacine>();
            var unite = Trait("1",or,true);
            var so = new SerializedObject(regle);
            var liste = so.FindProperty("segments");
            liste.arraySize = 5;
            for (int i = 0; i < liste.arraySize; i++)
                liste.GetArrayElementAtIndex(i).objectReferenceValue =
                    Trait((i+1).ToString(), bleu, false);
            so.ApplyModifiedPropertiesWithoutUndo();
            var origine = Repere("Base A",new Color(0.48f,0.81f,1f));
            var prediction = Repere("Prévision",prevision);
            prediction.pivot = new Vector2(1,0.5f);
            prediction.sizeDelta = new Vector2(80,5);
            prediction.GetChild(0).localPosition = new Vector3(-163,0,0);
            // Séparer les deux étiquettes même pour une prédiction nulle.
            origine.GetChild(0).localPosition = new Vector3(163,0,0);
            Lier(regle, ("commande",poste.GetComponent<CommandeMission>()),
                ("ascenseur",poste.GetComponentInChildren<AscenseurGeologique>()),
                ("graduation",rt), ("prediction",prediction), ("unite",unite));
            go.SetActive(false);
        }
    }
}
