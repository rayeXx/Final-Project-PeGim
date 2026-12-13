using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// This War of Mine-inspired dollhouse cutaway controller: smoothly fades exterior facade walls
    /// when Arya enters the building's interior bounds, revealing furnished cross-section rooms.
    /// </summary>
    public class CutawayBuildingFade : MonoBehaviour
    {
        [SerializeField] private Vector2 interiorCenter;
        [SerializeField] private Vector2 interiorSize = new Vector2(6f, 4f);
        [SerializeField] private SpriteRenderer[] exteriorOverlays;
        [SerializeField] private float fadeSpeed = 7.5f;

        private Transform _player;
        private float _currentAlpha = 1f;
        private Color[] _baseColors;

        public void Configure(Vector2 center, Vector2 size, SpriteRenderer[] overlays)
        {
            interiorCenter = center;
            interiorSize = size;
            exteriorOverlays = overlays;
            CacheBaseColors();
        }

        private void Awake()
        {
            CacheBaseColors();
        }

        private void CacheBaseColors()
        {
            if (exteriorOverlays == null) return;
            _baseColors = new Color[exteriorOverlays.Length];
            for (int i = 0; i < exteriorOverlays.Length; i++)
            {
                _baseColors[i] = exteriorOverlays[i] != null ? exteriorOverlays[i].color : Color.white;
            }
        }

        private void Update()
        {
            if (_player == null)
            {
                GameObject p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) _player = p.transform;
                else return;
            }

            Vector2 pos = _player.position;
            Vector2 half = interiorSize * 0.5f;
            bool inside = Mathf.Abs(pos.x - interiorCenter.x) <= half.x &&
                          Mathf.Abs(pos.y - interiorCenter.y) <= half.y;

            float targetAlpha = inside ? 0f : 1f;
            _currentAlpha = Mathf.MoveTowards(_currentAlpha, targetAlpha, fadeSpeed * Time.deltaTime);

            if (exteriorOverlays == null) return;
            for (int i = 0; i < exteriorOverlays.Length; i++)
            {
                SpriteRenderer sr = exteriorOverlays[i];
                if (sr == null) continue;
                Color baseCol = (_baseColors != null && i < _baseColors.Length) ? _baseColors[i] : Color.white;
                sr.color = new Color(baseCol.r, baseCol.g, baseCol.b, baseCol.a * _currentAlpha);
            }
        }
    }
}
