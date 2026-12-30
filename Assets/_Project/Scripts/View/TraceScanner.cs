using CollisionPlaques.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CollisionPlaques.View
{
    /// <summary>Une surface uGUI par tracé. Même coordonnées pour le dessin et le geste XR.</summary>
    public sealed class TraceScanner : MaskableGraphic, IPointerDownHandler, IDragHandler
    {
        public static readonly Color32 Relief = new Color32(255, 205, 102, 255);
        public static readonly Color32 Racine = new Color32(106, 223, 247, 255);
        public static readonly Color32 Epaisseur = new Color32(145, 241, 183, 255);
        static readonly Color32 Sup = new Color32(240, 173, 109, 255);
        static readonly Color32 Inf = new Color32(177, 83, 71, 255);
        static readonly Color32 Grille = new Color32(64, 99, 116, 255);

        public event System.Action<float> Pointage;
        ProfilScanner _profil;
        float _site;
        bool _chronologie;

        public void Afficher(ProfilScanner profil, float site, bool chronologie)
        {
            _profil = profil;
            _site = site;
            _chronologie = chronologie;
            SetVerticesDirty();
        }

        public void OnPointerDown(PointerEventData evt) => Pointer(evt);
        public void OnDrag(PointerEventData evt) => Pointer(evt);

        void Pointer(PointerEventData evt)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, evt.position,
                evt.pressEventCamera, out Vector2 p))
            {
                var r = rectTransform.rect;
                Pointage?.Invoke(Mathf.InverseLerp(r.xMin, r.xMax, p.x));
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Bande(vh, r.xMin, r.xMax, r.yMin, r.yMin, r.yMax, r.yMax, color);
            if (_profil == null) return;
            if (_chronologie) Courbes(vh, r);
            else Coupe(vh, r);
        }

        void Coupe(VertexHelper vh, Rect r)
        {
            float echelle = (r.height - 24) / _profil.MaximumKm;
            float origine = r.yMin + 12 - _profil.BaseMinKm * echelle;
            float X(Carotte c) => r.center.x + r.width * 0.5f * c.AbscisseKm / _profil.DemiEcranKm;
            float Haut(Carotte c) => origine + (_profil.InitialeKm + c.ReliefKm) * echelle;
            float Limite(Carotte c) => origine + (c.InferieureKm - c.RacineKm) * echelle;
            float Bas(Carotte c) => origine - c.RacineKm * echelle;

            // Deux rubans disjoints jusqu'au contact. Parcourir toujours de gauche à droite.
            const int pas = 48;
            for (int cote = -1; cote <= 1; cote += 2)
            {
                Carotte a = _profil.Colonne(cote < 0 ? 1 : 0, cote);
                for (int i = 1; i <= pas; i++)
                {
                    var b = _profil.Colonne((cote < 0 ? pas - i : i) / (float)pas, cote);
                    Bande(vh, X(a), X(b), Bas(a), Bas(b), Limite(a), Limite(b), Inf);
                    Bande(vh, X(a), X(b), Limite(a), Limite(b), Haut(a), Haut(b), Sup);
                    a = b;
                }
            }
            for (float x = r.xMin; x + 12 <= r.xMax; x += 20)
                Bande(vh, x, x + 12, origine - 1, origine - 1, origine + 1, origine + 1, Racine);
            var site = _profil.Prelever(_site);
            float axe = X(site);
            Bande(vh, axe - 5, axe + 5, Bas(site), Bas(site), Haut(site), Haut(site), Color.white);
            Bande(vh, axe - 14, axe + 14, Haut(site), Haut(site), Haut(site) + 9, Haut(site) + 9, Color.white);
        }

        void Courbes(VertexHelper vh, Rect r)
        {
            float echelle = r.height / _profil.MaximumKm;
            float contact = r.xMin + r.width * _profil.Contact;
            float temps = r.xMin + r.width * _profil.Progression;
            for (int i = 0; i <= 4; i++)
            {
                float y = r.yMin + r.height * i / 4;
                Bande(vh, r.xMin, r.xMax, y - 1, y - 1, y + 1, y + 1, Grille);
            }
            Bande(vh, contact - 2, contact + 2, r.yMin, r.yMin, r.yMax, r.yMax, Grille);
            var debut = _profil.Courbes(_site, 0);
            var fin = _profil.Courbes(_site, 1);
            var present = _profil.Courbes(_site, _profil.Progression);
            Bande(vh, temps - 2, temps + 2, r.yMin, r.yMin, r.yMax, r.yMax, Color.white);
            for (int i = 0; i < 3; i++)
            {
                Color32 c = i == 0 ? Relief : i == 1 ? Racine : Epaisseur;
                float a = r.yMin + echelle * debut[i];
                float b = r.yMin + echelle * fin[i];
                float y = r.yMin + echelle * present[i];
                Bande(vh, r.xMin, contact, a - 2, a - 2, a + 2, a + 2, c);
                Bande(vh, contact, r.xMax, a - 2, b - 2, a + 2, b + 2, c);
                Bande(vh, temps - 7, temps + 7, y - 7, y - 7, y + 7, y + 7, c);
            }
        }

        static void Bande(VertexHelper vh, float x0, float x1, float bas0, float bas1,
            float haut0, float haut1, Color32 couleur)
        {
            int i = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, bas0), couleur, Vector2.zero);
            vh.AddVert(new Vector3(x0, haut0), couleur, Vector2.zero);
            vh.AddVert(new Vector3(x1, haut1), couleur, Vector2.zero);
            vh.AddVert(new Vector3(x1, bas1), couleur, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
