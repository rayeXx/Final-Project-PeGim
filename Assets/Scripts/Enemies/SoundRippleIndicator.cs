using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Emits This War of Mine-inspired concentric acoustic ripple rings when enemies walk or growl,
    /// visible even behind closed doors and dark cutaway walls.
    /// </summary>
    public class SoundRippleIndicator : MonoBehaviour
    {
        [SerializeField] private Sprite rippleSprite;
        [SerializeField] private float emitIntervalPatrol = 0.72f;
        [SerializeField] private float emitIntervalChase = 0.42f;
        [SerializeField] private float maxRadiusScale = 2.0f;
        [SerializeField] private float rippleDuration = 0.65f;

        private struct RingPulse
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public float Age;
            public bool Active;
            public Color Tint;
        }

        private EnemyBase _enemy;
        private Rigidbody2D _rb;
        private RingPulse[] _pool;
        private float _emitTimer;
        private Material _unlitMat;

        public void Configure(Sprite ringSprite)
        {
            rippleSprite = ringSprite;
        }

        private void Awake()
        {
            _enemy = GetComponent<EnemyBase>();
            _rb = GetComponent<Rigidbody2D>();

            Shader unlitShader = Shader.Find("Sprites/Default");
            if (unlitShader != null) _unlitMat = new Material(unlitShader);

            _pool = new RingPulse[3];
            for (int i = 0; i < _pool.Length; i++)
            {
                GameObject ringGo = new GameObject($"SoundRipple_{i}");
                ringGo.transform.SetParent(transform, false);
                ringGo.transform.localPosition = new Vector3(0f, -0.35f, 0f);
                SpriteRenderer sr = ringGo.AddComponent<SpriteRenderer>();
                sr.sprite = rippleSprite;
                sr.sortingOrder = 18;
                if (_unlitMat != null) sr.sharedMaterial = _unlitMat;
                sr.enabled = false;

                _pool[i] = new RingPulse
                {
                    Transform = ringGo.transform,
                    Renderer = sr,
                    Active = false
                };
            }
        }

        private void Update()
        {
            if (_enemy == null || rippleSprite == null) return;

            if (!_enemy.IsDead)
            {
                bool hostile = _enemy.CurrentState == EnemyState.Chase || _enemy.CurrentState == EnemyState.Attack || _enemy.CurrentState == EnemyState.Detect;
                bool moving = _rb != null && Mathf.Abs(_rb.linearVelocity.x) > 0.25f;

                if (hostile || moving)
                {
                    _emitTimer -= Time.deltaTime;
                    if (_emitTimer <= 0f)
                    {
                        _emitTimer = hostile ? emitIntervalChase : emitIntervalPatrol;
                        Color tint = hostile
                            ? new Color(0.95f, 0.22f, 0.20f, 0.85f)
                            : new Color(0.85f, 0.68f, 0.42f, 0.55f);
                        SpawnRing(tint);
                    }
                }
                else
                {
                    _emitTimer = Mathf.Min(_emitTimer, 0.15f);
                }
            }

            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].Active) continue;

                _pool[i].Age += Time.deltaTime;
                float norm = _pool[i].Age / rippleDuration;
                if (norm >= 1f)
                {
                    _pool[i].Active = false;
                    _pool[i].Renderer.enabled = false;
                    continue;
                }

                float scale = Mathf.Lerp(0.28f, maxRadiusScale, norm);
                _pool[i].Transform.localScale = new Vector3(scale, scale * 0.62f, 1f);
                Color c = _pool[i].Tint;
                c.a *= (1f - norm) * (1f - norm);
                _pool[i].Renderer.color = c;
            }
        }

        private void SpawnRing(Color tint)
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i].Active) continue;
                _pool[i].Active = true;
                _pool[i].Age = 0f;
                _pool[i].Tint = tint;
                _pool[i].Transform.localScale = new Vector3(0.28f, 0.18f, 1f);
                _pool[i].Renderer.color = tint;
                _pool[i].Renderer.enabled = true;
                return;
            }
        }
    }
}
