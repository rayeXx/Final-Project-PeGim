using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace QuarantineBreach
{
    /// <summary>
    /// Brings Chapter 1's streets & rooftops to life with drifting ash/dust motes,
    /// flickering failing streetlamps, and crackling burning-barrel embers.
    /// </summary>
    public class Chapter1Atmosphere : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Transform camTransform;
        [SerializeField] private List<Light2D> flickeringStreetLamps = new List<Light2D>();
        [SerializeField] private List<Light2D> burningBarrelLights = new List<Light2D>();
        [SerializeField] private List<Vector3> burningBarrelPositions = new List<Vector3>();

        [Header("Floating Ash & Embers")]
        [SerializeField] private int ashCount = 48;
        [SerializeField] private int sparksPerBarrel = 10;

        private struct AshMote
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 Velocity;
            public float Phase;
            public float BaseAlpha;
        }

        private struct BarrelSpark
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector3 Origin;
            public float Age;
            public float Lifetime;
            public float SpeedY;
            public float Phase;
        }

        private readonly List<AshMote> _ashMotes = new List<AshMote>();
        private readonly List<BarrelSpark> _sparks = new List<BarrelSpark>();
        private float[] _lampBaseIntensities;
        private float[] _barrelBaseIntensities;
        private Sprite _pixelSprite;

        public void Configure(
            Transform cam,
            List<Light2D> streetLamps,
            List<Light2D> barrelLights,
            List<Vector3> barrelPositions)
        {
            camTransform = cam;
            flickeringStreetLamps = streetLamps ?? new List<Light2D>();
            burningBarrelLights = barrelLights ?? new List<Light2D>();
            burningBarrelPositions = barrelPositions ?? new List<Vector3>();
        }

        private void Start()
        {
            if (camTransform == null && Camera.main != null)
            {
                camTransform = Camera.main.transform;
            }

            CreatePixelSprite();
            CacheBaseIntensities();
            SpawnAshMotes();
            SpawnBarrelSparks();
        }

        private void CreatePixelSprite()
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _pixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        private void CacheBaseIntensities()
        {
            _lampBaseIntensities = new float[flickeringStreetLamps.Count];
            for (int i = 0; i < flickeringStreetLamps.Count; i++)
            {
                _lampBaseIntensities[i] = flickeringStreetLamps[i] != null ? flickeringStreetLamps[i].intensity : 0.7f;
            }

            _barrelBaseIntensities = new float[burningBarrelLights.Count];
            for (int i = 0; i < burningBarrelLights.Count; i++)
            {
                _barrelBaseIntensities[i] = burningBarrelLights[i] != null ? burningBarrelLights[i].intensity : 1.1f;
            }
        }

        private void SpawnAshMotes()
        {
            GameObject root = new GameObject("AmbientAsh");
            root.transform.SetParent(transform);

            Vector3 center = camTransform != null ? camTransform.position : Vector3.zero;
            for (int i = 0; i < ashCount; i++)
            {
                GameObject go = new GameObject($"Ash_{i}");
                go.transform.SetParent(root.transform);
                go.transform.position = new Vector3(
                    center.x + Random.Range(-11f, 11f),
                    center.y + Random.Range(-5.5f, 5.5f),
                    0f);

                float sz = Random.Range(0.025f, 0.055f);
                go.transform.localScale = new Vector3(sz, sz, 1f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _pixelSprite;
                sr.sortingOrder = 14;
                float baseAlpha = Random.Range(0.14f, 0.36f);
                sr.color = new Color(0.74f, 0.78f, 0.84f, baseAlpha);

                _ashMotes.Add(new AshMote
                {
                    Transform = go.transform,
                    Renderer = sr,
                    Velocity = new Vector2(Random.Range(-0.45f, -0.15f), Random.Range(-0.22f, 0.14f)),
                    Phase = Random.Range(0f, 6.28f),
                    BaseAlpha = baseAlpha
                });
            }
        }

        private void SpawnBarrelSparks()
        {
            if (burningBarrelPositions.Count == 0) return;

            GameObject root = new GameObject("BarrelSparks");
            root.transform.SetParent(transform);

            for (int b = 0; b < burningBarrelPositions.Count; b++)
            {
                Vector3 origin = burningBarrelPositions[b];
                for (int i = 0; i < sparksPerBarrel; i++)
                {
                    GameObject go = new GameObject($"Spark_{b}_{i}");
                    go.transform.SetParent(root.transform);
                    float sz = Random.Range(0.03f, 0.052f);
                    go.transform.localScale = new Vector3(sz, sz, 1f);

                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _pixelSprite;
                    sr.sortingOrder = 6;

                    BarrelSpark s = new BarrelSpark
                    {
                        Transform = go.transform,
                        Renderer = sr,
                        Origin = origin,
                        Lifetime = Random.Range(0.65f, 1.35f),
                        Age = Random.Range(0f, 1.1f),
                        SpeedY = Random.Range(0.75f, 1.45f),
                        Phase = Random.Range(0f, 6.28f)
                    };
                    go.transform.position = origin + new Vector3(Random.Range(-0.18f, 0.18f), 0.35f, 0f);
                    _sparks.Add(s);
                }
            }
        }

        private void Update()
        {
            float t = Time.time;
            float dt = Time.deltaTime;

            UpdateLights(t);
            UpdateAsh(t, dt);
            UpdateSparks(t, dt);
        }

        private void UpdateLights(float t)
        {
            for (int i = 0; i < flickeringStreetLamps.Count; i++)
            {
                Light2D lamp = flickeringStreetLamps[i];
                if (lamp == null) continue;
                float n = Mathf.PerlinNoise(t * 7.5f, i * 3.7f);
                // Every odd lamp sputters more noticeably like damaged city wiring
                float sputter = (i % 2 == 1 && n < 0.22f) ? 0.28f : (0.90f + n * 0.18f);
                lamp.intensity = _lampBaseIntensities[i] * sputter;
            }

            for (int i = 0; i < burningBarrelLights.Count; i++)
            {
                Light2D fire = burningBarrelLights[i];
                if (fire == null) continue;
                float n = Mathf.PerlinNoise(t * 9.2f, 12.1f + i * 2.3f);
                fire.intensity = _barrelBaseIntensities[i] * (0.78f + n * 0.42f);
            }
        }

        private void UpdateAsh(float t, float dt)
        {
            if (camTransform == null) return;
            Vector3 camPos = camTransform.position;

            for (int i = 0; i < _ashMotes.Count; i++)
            {
                AshMote m = _ashMotes[i];
                if (m.Transform == null) continue;

                Vector3 p = m.Transform.position;
                p.x += m.Velocity.x * dt;
                p.y += (m.Velocity.y + Mathf.Sin(t * 1.4f + m.Phase) * 0.12f) * dt;

                // Keep dust/ash wrapping seamlessly around active camera viewport
                if (p.x < camPos.x - 11.5f) p.x = camPos.x + 11.5f;
                else if (p.x > camPos.x + 11.5f) p.x = camPos.x - 11.5f;
                if (p.y < camPos.y - 6.0f) p.y = camPos.y + 6.0f;
                else if (p.y > camPos.y + 6.0f) p.y = camPos.y - 6.0f;

                m.Transform.position = p;
                float alpha = m.BaseAlpha * (0.65f + 0.35f * Mathf.Sin(t * 2.1f + m.Phase));
                m.Renderer.color = new Color(0.76f, 0.80f, 0.86f, alpha);
            }
        }

        private void UpdateSparks(float t, float dt)
        {
            for (int i = 0; i < _sparks.Count; i++)
            {
                BarrelSpark s = _sparks[i];
                if (s.Transform == null) continue;

                s.Age += dt;
                if (s.Age >= s.Lifetime)
                {
                    s.Age = 0f;
                    s.Lifetime = Random.Range(0.65f, 1.35f);
                    s.Transform.position = s.Origin + new Vector3(Random.Range(-0.18f, 0.18f), 0.38f, 0f);
                }

                float norm = s.Age / s.Lifetime;
                Vector3 p = s.Transform.position;
                p.y += s.SpeedY * dt;
                p.x += Mathf.Sin(t * 4.5f + s.Phase) * 0.25f * dt;
                s.Transform.position = p;

                s.Renderer.color = Color.Lerp(
                    new Color(1f, 0.78f, 0.24f, 0.9f),
                    new Color(0.95f, 0.28f, 0.05f, 0f),
                    norm);
                _sparks[i] = s;
            }
        }
    }
}
