using System.Collections;
using UnityEngine;

namespace QuarantineBreach
{
    public enum ImpactSurfaceType
    {
        Concrete,
        Blood,
        Metal,
        Wood
    }

    /// <summary>
    /// Fast 2D bullet projectile with headshot/body zone detection and surface-specific impact VFX (blood, cement dust, sparks, splinters).
    /// </summary>
    public class BulletProjectile : MonoBehaviour
    {
        private Vector2 _direction;
        private float _speed;
        private float _damage;
        private float _headshotMultiplier;
        private float _maxDistance;
        private Vector3 _startPos;
        private bool _initialized;
        private GameObject _owner;

        private static Sprite _pixelSprite;
        private static Material _particleMat;

        public void Initialize(
            Vector2 direction,
            float speed,
            float damage,
            float headshotMultiplier,
            float maxRange,
            Color tracerColor,
            GameObject owner)
        {
            _direction = direction.normalized;
            _speed = speed;
            _damage = damage;
            _headshotMultiplier = headshotMultiplier;
            _maxDistance = maxRange;
            _startPos = transform.position;
            _owner = owner;
            _initialized = true;

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.color = tracerColor;

            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void Update()
        {
            if (!_initialized) return;

            float step = _speed * Time.deltaTime;
            RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, _direction, step);

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit2D hit = hits[i];
                if (hit.collider == null) continue;
                if (_owner != null && hit.collider.transform.IsChildOf(_owner.transform)) continue;

                if (hit.collider.GetComponent<PlatformEffector2D>() != null ||
                    hit.collider.GetComponentInParent<OneWayPlatform>() != null)
                {
                    continue;
                }

                EnemyHitZone hitZone = hit.collider.GetComponent<EnemyHitZone>();
                if (hitZone != null && hitZone.OwnerEnemy != null && !hitZone.OwnerEnemy.IsDead)
                {
                    float finalDamage = hitZone.IsHead ? _damage * _headshotMultiplier : _damage;
                    hitZone.OwnerEnemy.TakeDamage(finalDamage, hitZone.IsHead, _direction, hit.point);
                    SpawnSurfaceImpact(hit.point, hit.normal, ImpactSurfaceType.Blood, hitZone.IsHead ? 14 : 9);
                    AudioManager.Instance?.PlayImpactFlesh();
                    Destroy(gameObject);
                    return;
                }

                EnemyBase directEnemy = hit.collider.GetComponentInParent<EnemyBase>();
                if (directEnemy != null && !directEnemy.IsDead && !hit.collider.isTrigger)
                {
                    directEnemy.TakeDamage(_damage, false, _direction, hit.point);
                    SpawnSurfaceImpact(hit.point, hit.normal, ImpactSurfaceType.Blood, 9);
                    AudioManager.Instance?.PlayImpactFlesh();
                    Destroy(gameObject);
                    return;
                }

                if (!hit.collider.isTrigger)
                {
                    ImpactSurfaceType surface = ClassifySurface(hit.collider.gameObject);
                    SpawnSurfaceImpact(hit.point, hit.normal, surface, surface == ImpactSurfaceType.Concrete ? 10 : 8);

                    if (surface == ImpactSurfaceType.Metal) AudioManager.Instance?.PlayImpactMetal();
                    else AudioManager.Instance?.PlayImpactConcrete();

                    Destroy(gameObject);
                    return;
                }
            }

            transform.position += (Vector3)(_direction * step);

            if (Vector3.Distance(_startPos, transform.position) >= _maxDistance)
            {
                Destroy(gameObject);
            }
        }

        private static ImpactSurfaceType ClassifySurface(GameObject obj)
        {
            string n = obj.name.ToLowerInvariant();
            if (n.Contains("door") || n.Contains("locker") || n.Contains("generator") || n.Contains("barrel") || n.Contains("metal"))
            {
                return ImpactSurfaceType.Metal;
            }
            if (n.Contains("crate") || n.Contains("bench") || n.Contains("wood"))
            {
                return ImpactSurfaceType.Wood;
            }
            return ImpactSurfaceType.Concrete;
        }

        private void SpawnSurfaceImpact(Vector2 pos, Vector2 normal, ImpactSurfaceType surface, int count)
        {
            EnsureSharedAssets();
            Vector2 outDir = normal.sqrMagnitude > 0.01f ? normal.normalized : -_direction;

            // Spawn pixel debris / blood / sparks / concrete chips
            for (int i = 0; i < count; i++)
            {
                GameObject p = new GameObject($"ImpactChip_{surface}");
                p.transform.position = pos;

                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = _pixelSprite;
                sr.sortingOrder = 14;

                float speed;
                float size;
                float gravity;
                float lifetime;
                Color col;
                Vector2 velDir;

                switch (surface)
                {
                    case ImpactSurfaceType.Blood:
                        col = i % 3 == 0 ? new Color(0.55f, 0.04f, 0.04f, 1f) : new Color(0.84f, 0.08f, 0.08f, 1f);
                        velDir = (i % 2 == 0 ? _direction : outDir);
                        velDir = RotateVector(velDir, Random.Range(-42f, 42f));
                        speed = Random.Range(2.2f, 5.2f);
                        size = Random.Range(0.05f, 0.10f);
                        gravity = 9.5f;
                        lifetime = Random.Range(0.22f, 0.38f);
                        break;

                    case ImpactSurfaceType.Metal:
                        col = i % 2 == 0 ? new Color(1f, 0.88f, 0.38f, 1f) : new Color(1f, 0.58f, 0.18f, 1f);
                        velDir = RotateVector(outDir, Random.Range(-55f, 55f));
                        speed = Random.Range(3.5f, 6.8f);
                        size = Random.Range(0.04f, 0.07f);
                        gravity = 6.5f;
                        lifetime = Random.Range(0.14f, 0.24f);
                        break;

                    case ImpactSurfaceType.Wood:
                        col = i % 2 == 0 ? new Color(0.62f, 0.45f, 0.28f, 1f) : new Color(0.45f, 0.32f, 0.18f, 1f);
                        velDir = RotateVector(outDir, Random.Range(-48f, 48f));
                        speed = Random.Range(2.0f, 4.4f);
                        size = Random.Range(0.05f, 0.09f);
                        gravity = 8.5f;
                        lifetime = Random.Range(0.20f, 0.32f);
                        break;

                    default: // Concrete / cement chips & dust
                        col = i % 3 == 0 ? new Color(0.72f, 0.73f, 0.74f, 0.9f) : new Color(0.48f, 0.50f, 0.53f, 0.95f);
                        velDir = RotateVector(outDir, Random.Range(-60f, 60f));
                        speed = Random.Range(1.4f, 4.0f);
                        size = Random.Range(0.05f, 0.10f);
                        gravity = i % 3 == 0 ? 1.5f : 8.0f; // Some float like cement dust, some fall like chips
                        lifetime = Random.Range(0.22f, 0.38f);
                        break;
                }

                sr.color = col;
                p.transform.localScale = new Vector3(size, size, 1f);
                ImpactParticleRunner runner = p.AddComponent<ImpactParticleRunner>();
                runner.Launch(velDir * speed, gravity, lifetime, surface == ImpactSurfaceType.Concrete && i % 3 == 0);
            }

            // Extra cement dust puff for concrete wall/ground hits
            if (surface == ImpactSurfaceType.Concrete)
            {
                for (int d = 0; d < 3; d++)
                {
                    GameObject dust = new GameObject("CementDustPuff");
                    dust.transform.position = pos + outDir * 0.06f;
                    SpriteRenderer dsr = dust.AddComponent<SpriteRenderer>();
                    dsr.sprite = _pixelSprite;
                    dsr.sortingOrder = 13;
                    dsr.color = new Color(0.68f, 0.69f, 0.71f, 0.45f);
                    dust.transform.localScale = new Vector3(0.14f, 0.14f, 1f);
                    Vector2 puffVel = RotateVector(outDir, Random.Range(-35f, 35f)) * Random.Range(0.6f, 1.3f);
                    dust.AddComponent<ImpactParticleRunner>().Launch(puffVel, -0.4f, 0.35f, true);
                }
            }
        }

        private static Vector2 RotateVector(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }

        private static void EnsureSharedAssets()
        {
            if (_pixelSprite == null)
            {
                Texture2D tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                tex.filterMode = FilterMode.Point;
                _pixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            }
            if (_particleMat == null)
            {
                Shader s = Shader.Find("Sprites/Default");
                if (s != null) _particleMat = new Material(s);
            }
        }
    }

    /// <summary>
    /// Lightweight URP-safe 2D pixel particle behavior for bullet impacts (chips, dust, sparks, blood).
    /// </summary>
    public class ImpactParticleRunner : MonoBehaviour
    {
        private Vector2 _velocity;
        private float _gravity;
        private float _lifetime;
        private float _elapsed;
        private bool _expand;
        private SpriteRenderer _sr;
        private Color _startColor;
        private Vector3 _startScale;

        public void Launch(Vector2 velocity, float gravity, float lifetime, bool expandAsDust)
        {
            _velocity = velocity;
            _gravity = gravity;
            _lifetime = Mathf.Max(0.05f, lifetime);
            _expand = expandAsDust;
            _sr = GetComponent<SpriteRenderer>();
            _startColor = _sr != null ? _sr.color : Color.white;
            _startScale = transform.localScale;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _lifetime);

            _velocity.y -= _gravity * Time.deltaTime;
            transform.position += (Vector3)(_velocity * Time.deltaTime);

            if (_expand)
            {
                transform.localScale = Vector3.Lerp(_startScale, _startScale * 2.2f, t);
            }

            if (_sr != null)
            {
                _sr.color = new Color(_startColor.r, _startColor.g, _startColor.b, Mathf.Lerp(_startColor.a, 0f, t));
            }

            if (_elapsed >= _lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
