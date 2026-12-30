using CollisionPlaques.Interaction;
using UnityEngine;

namespace CollisionPlaques.View
{
    /// <summary>Repères sur la face de la tranchée. Origine à la base au contact, axe Y vers le haut.</summary>
    [DefaultExecutionOrder(300)]
    public sealed class RegleRacine : MonoBehaviour
    {
        [SerializeField] CommandeMission commande;
        [SerializeField] AscenseurGeologique ascenseur;
        [SerializeField] RectTransform graduation, prediction, unite;
        [SerializeField] RectTransform[] segments;
        int _visibles = -1;
        float _prediction = -1f;

        void LateUpdate()
        {
            if (!commande.RepereValide)
            {
                if (graduation.gameObject.activeSelf) graduation.gameObject.SetActive(false);
                _visibles = -1;
                return;
            }
            int nombre = Mathf.Min(commande.SegmentsReveles, segments.Length);
            if (_visibles == nombre && _prediction == commande.EstimationKm) return;
            var profil = ascenseur.Profil;
            float echelle = graduation.localScale.y;
            var mission = commande.Mission;
            _prediction = commande.EstimationKm;
            prediction.anchoredPosition = new Vector2(0, profil.SousBaseInitiale(_prediction) / echelle);
            if (_visibles < 0)
            {
                float hauteur = -profil.SousBaseInitiale(mission.ReliefKm) / echelle;
                unite.anchoredPosition = new Vector2(0, -profil.SousBaseInitiale(mission.EpaisseurInitialeKm) / echelle);
                unite.sizeDelta = new Vector2(unite.sizeDelta.x, hauteur);
                float y = 0;
                for (int i = 0; i < segments.Length; i++)
                {
                    var segment = segments[i];
                    segment.anchoredPosition = new Vector2(0, y);
                    float h = -profil.SousBaseInitiale(mission.LongueurSegmentKm(i)) / echelle;
                    segment.sizeDelta = new Vector2(segment.sizeDelta.x, h);
                    y -= h;
                }
                graduation.gameObject.SetActive(true);
            }
            unite.gameObject.SetActive(nombre > 0);
            for (int i = 0; i < segments.Length; i++)
                segments[i].gameObject.SetActive(i < nombre);
            _visibles = nombre;
        }
    }
}
