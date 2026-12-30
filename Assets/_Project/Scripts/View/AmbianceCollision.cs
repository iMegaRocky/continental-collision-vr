using UnityEngine;

namespace CollisionPlaques.View
{
    /// <summary>
    /// Grondement spatialisé dont le volume suit la vitesse de la collision :
    /// silencieux à l'arrêt ou avant le contact, plus fort quand la progression avance vite.
    /// Aucune allocation dans Update.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class AmbianceCollision : MonoBehaviour
    {
        [SerializeField] CoupeDeformation coupe;
        [Tooltip("Vitesse de progression (% par seconde) qui donne le volume maximal")]
        [SerializeField, Min(0.1f)] float vitessePleine = 8f;
        [SerializeField, Range(0f, 1f)] float volumeMax = 0.8f;
        [Tooltip("Temps de lissage du volume (s)")]
        [SerializeField, Min(0.01f)] float lissage = 0.35f;

        AudioSource _source;
        float _precedent, _volume;

        void Awake()
        {
            if (coupe == null) coupe = FindAnyObjectByType<CoupeDeformation>();
            _source = GetComponent<AudioSource>();
            _source.loop = true;
            _source.volume = 0f;
        }

        void Start()
        {
            _precedent = coupe.ProgressionPourcent;
            if (!_source.isPlaying) _source.Play();
        }

        void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 1e-4f);
            float p = coupe.ProgressionPourcent;
            float vitesse = Mathf.Abs(p - _precedent) / dt;
            _precedent = p;
            // Pas de grondement avant le contact : les plaques avancent sans se déformer.
            float cible = p > coupe.ContactPourcent ? volumeMax * Mathf.Clamp01(vitesse / vitessePleine) : 0f;
            _volume = Mathf.MoveTowards(_volume, cible, dt / lissage);
            _source.volume = _volume;
            _source.pitch = 0.85f + 0.3f * (p * 0.01f);
        }
    }
}
