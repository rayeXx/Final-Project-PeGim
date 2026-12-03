using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace QuarantineBreach
{
    /// <summary>
    /// Animates the Main Menu right-side storm diorama: diagonal rain, puddles/splashes, full-width fence + unlit streetlamp,
    /// prowling zombie silhouettes with glowing eyes, double-flicker lightning + thunder, mouse parallax, and click-to-strike lightning.
    /// </summary>
    public class MainMenuAtmosphereController : MonoBehaviour
    {
        [System.Serializable]
        public class MenuZombieRig
        {
            public Transform root;
            public Transform torso;
            public Transform legFront;
            public Transform legBack;
            public Transform arm;
            public float speed = 0.6f;
            public float phaseOffset = 0f;
            public float minX = -5.2f;
            public float maxX = 10.2f;
            [HideInInspector] public SpriteRenderer[] renderers;
            [HideInInspector] public SpriteRenderer[] eyeRenderers;
        }

        [Header("Backdrop & Flash")]
        [SerializeField] private SpriteRenderer backdropRenderer;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Transform dioramaParallaxLayer;
        [SerializeField] private List<SpriteRenderer> stormLitProps = new List<SpriteRenderer>();
        [SerializeField] private Color skyBaseColor = new Color(0.018f, 0.024f, 0.038f, 1f);
        [SerializeField] private Color skyFlashColor = new Color(0.32f, 0.42f, 0.58f, 1f);
        [SerializeField] private Color backdropBaseTint = new Color(0.06f, 0.08f, 0.12f, 1f);
        [SerializeField] private Color backdropFlashTint = new Color(0.78f, 0.86f, 1f, 1f);
        [SerializeField] private Color propBaseTint = new Color(0.14f, 0.17f, 0.22f, 0.96f);
        [SerializeField] private Color propFlashTint = new Color(0.84f, 0.90f, 0.98f, 1f);

        [Header("Zombie Silhouettes")]
        [SerializeField] private List<MenuZombieRig> zombies = new List<MenuZombieRig>();
        [SerializeField] private Color zombieSilhouetteColor = new Color(0.015f, 0.02f, 0.03f, 0.98f);
        [SerializeField] private Color zombieLitColor = new Color(0.85f, 0.92f, 1f, 1f);

        [Header("Rain")]
        [SerializeField] private int rainDropCount = 150;
        [SerializeField] private float rainSpeed = 13.5f;
        [SerializeField] private float groundSurfaceY = -3.42f;

        private readonly List<Transform> _rainDrops = new List<Transform>();
        private readonly List<float> _rainSpeeds = new List<float>();
        private readonly List<SpriteRenderer> _splashes = new List<SpriteRenderer>();
        private readonly List<float> _splashTimers = new List<float>();

        private Sprite _pixelSprite;
        private LineRenderer _lightningBolt;
        private AudioSource _rainSource;
        private AudioSource _thunderSource;
        private AudioClip _thunderClip;
        private float _flashIntensity;
        private float _nextLightningTimer = 1.4f;
        private bool _isFlashing;
        private Vector3 _baseCamPos;
        private Vector3 _baseParallaxPos;

        public void Configure(
            SpriteRenderer backdrop,
            Camera cam,
            List<MenuZombieRig> rigs,
            Transform parallaxLayer = null,
            List<SpriteRenderer> litProps = null)
        {
            backdropRenderer = backdrop;
            targetCamera = cam;
            zombies = rigs ?? new List<MenuZombieRig>();
            dioramaParallaxLayer = parallaxLayer;
            stormLitProps = litProps ?? new List<SpriteRenderer>();
        }

        private void Awake()
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera != null) _baseCamPos = targetCamera.transform.position;
            if (dioramaParallaxLayer != null) _baseParallaxPos = dioramaParallaxLayer.localPosition;

            foreach (var z in zombies)
            {
                if (z == null || z.root == null) continue;
                var all = z.root.GetComponentsInChildren<SpriteRenderer>(true);
                var bodyList = new List<SpriteRenderer>();
                var eyeList = new List<SpriteRenderer>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name.Contains("Eye")) eyeList.Add(all[i]);
                    else bodyList.Add(all[i]);
                }
                z.renderers = bodyList.ToArray();
                z.eyeRenderers = eyeList.ToArray();
            }

            CreatePixelSprite();
            CreateRainDrops();
            CreateLightningRenderer();
            SetupAmbienceAudio();
        }

        private void CreatePixelSprite()
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _pixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        private void CreateRainDrops()
        {
            GameObject rainRoot = new GameObject("RainSystem");
            rainRoot.transform.SetParent(transform);

            for (int i = 0; i < rainDropCount; i++)
            {
                GameObject drop = new GameObject($"RainDrop_{i}");
                drop.transform.SetParent(rainRoot.transform);
                drop.transform.position = new Vector3(Random.Range(-9.5f, 11.5f), Random.Range(groundSurfaceY, 5.8f), 0f);
                drop.transform.rotation = Quaternion.Euler(0f, 0f, -9f);

                float len = Random.Range(0.18f, 0.36f);
                float width = Random.Range(0.006f, 0.009f);
                drop.transform.localScale = new Vector3(width, len, 1f);

                SpriteRenderer sr = drop.AddComponent<SpriteRenderer>();
                sr.sprite = _pixelSprite;
                sr.color = new Color(0.68f, 0.78f, 0.92f, Random.Range(0.10f, 0.22f));
                sr.sortingOrder = 15;

                _rainDrops.Add(drop.transform);
                _rainSpeeds.Add(rainSpeed * Random.Range(0.85f, 1.25f));
            }

            // Subtle raindrop splashes along the street surface
            for (int i = 0; i < 24; i++)
            {
                GameObject sp = new GameObject($"RainSplash_{i}");
                sp.transform.SetParent(rainRoot.transform);
                sp.transform.position = new Vector3(Random.Range(-1f, 9.2f), groundSurfaceY + Random.Range(-0.04f, 0.06f), 0f);
                sp.transform.localScale = new Vector3(0.07f, 0.015f, 1f);

                SpriteRenderer ssr = sp.AddComponent<SpriteRenderer>();
                ssr.sprite = _pixelSprite;
                ssr.color = new Color(0.7f, 0.8f, 0.95f, 0f);
                ssr.sortingOrder = 15;

                _splashes.Add(ssr);
                _splashTimers.Add(Random.Range(0f, 0.4f));
            }
        }

        private void CreateLightningRenderer()
        {
            GameObject boltGo = new GameObject("LightningBolt");
            boltGo.transform.SetParent(transform);
            _lightningBolt = boltGo.AddComponent<LineRenderer>();
            _lightningBolt.useWorldSpace = true;
            _lightningBolt.sortingOrder = -2;
            _lightningBolt.material = new Material(Shader.Find("Sprites/Default"));
            _lightningBolt.startWidth = 0.08f;
            _lightningBolt.endWidth = 0.02f;
            _lightningBolt.startColor = new Color(0.88f, 0.94f, 1f, 0.95f);
            _lightningBolt.endColor = new Color(0.65f, 0.82f, 1f, 0.4f);
            _lightningBolt.enabled = false;
        }

        private void SetupAmbienceAudio()
        {
            const int sr = 22050;
            // Soft continuous rain loop
            int rainSamples = sr * 3;
            float[] rainData = new float[rainSamples];
            float lp = 0f;
            for (int i = 0; i < rainSamples; i++)
            {
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), 0.22f);
                float patter = (Random.value < 0.008f) ? Random.Range(-0.25f, 0.25f) : 0f;
                rainData[i] = Mathf.Clamp((lp * 0.28f + patter) * 0.4f, -0.5f, 0.5f);
            }
            AudioClip rainClip = AudioClip.Create("MenuRain", rainSamples, 1, sr, false);
            rainClip.SetData(rainData, 0);

            _rainSource = gameObject.AddComponent<AudioSource>();
            _rainSource.clip = rainClip;
            _rainSource.loop = true;
            _rainSource.volume = 0.22f;
            _rainSource.Play();

            // Distant thunder rumble
            int thSamples = Mathf.RoundToInt(sr * 1.8f);
            float[] thData = new float[thSamples];
            float tlp = 0f;
            for (int i = 0; i < thSamples; i++)
            {
                float t = i / (float)sr;
                float norm = i / (float)thSamples;
                float crack = Mathf.Exp(-t * 14f) * 0.7f;
                float rumble = Mathf.Sin(2f * Mathf.PI * (42f + Mathf.Sin(t * 7f) * 10f) * t) * (1f - norm) * 0.45f;
                tlp = Mathf.Lerp(tlp, Random.Range(-1f, 1f), 0.08f);
                thData[i] = Mathf.Clamp((tlp * (1f - norm) * 0.75f + rumble) * (0.4f + crack), -0.9f, 0.9f);
            }
            _thunderClip = AudioClip.Create("MenuThunder", thSamples, 1, sr, false);
            _thunderClip.SetData(thData, 0);

            _thunderSource = gameObject.AddComponent<AudioSource>();
            _thunderSource.playOnAwake = false;
            _thunderSource.volume = 0.45f;
        }

        private void Update()
        {
            UpdateMouseInteractivityAndParallax();
            UpdateRain();
            UpdateZombies();
            UpdateLightning();
        }

        private void UpdateMouseInteractivityAndParallax()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || targetCamera == null) return;

            Vector2 mousePos = mouse.position.ReadValue();
            float vx = Mathf.Clamp01(mousePos.x / Mathf.Max(1f, Screen.width));
            float vy = Mathf.Clamp01(mousePos.y / Mathf.Max(1f, Screen.height));
            float nx = (vx - 0.5f) * 2f;
            float ny = (vy - 0.5f) * 2f;

            Vector3 targetCam = _baseCamPos + new Vector3(nx * 0.14f, ny * 0.07f, 0f);
            targetCamera.transform.position = Vector3.Lerp(
                targetCamera.transform.position,
                targetCam,
                1f - Mathf.Exp(-5.5f * Time.unscaledDeltaTime));

            if (dioramaParallaxLayer != null)
            {
                Vector3 targetLayer = _baseParallaxPos + new Vector3(-nx * 0.24f, -ny * 0.09f, 0f);
                dioramaParallaxLayer.localPosition = Vector3.Lerp(
                    dioramaParallaxLayer.localPosition,
                    targetLayer,
                    1f - Mathf.Exp(-5.5f * Time.unscaledDeltaTime));
            }

            // Clicking on the open right-side diorama (not over UI buttons) triggers lightning + thunder
            if (mouse.leftButton.wasPressedThisFrame && vx > 0.34f && !_isFlashing)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!overUi)
                {
                    Vector3 worldClick = targetCamera.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, 0f));
                    _nextLightningTimer = Random.Range(3.6f, 6.6f);
                    StartCoroutine(LightningFlashRoutine(Mathf.Clamp(worldClick.x, 0.2f, 7.8f)));
                }
            }
        }

        private void UpdateRain()
        {
            // Natural slight wind angle (-9 degrees) matching drop rotation so rain reaches the street everywhere
            Vector3 vel = new Vector3(-0.16f, -1f, 0f).normalized;
            for (int i = 0; i < _rainDrops.Count; i++)
            {
                Transform t = _rainDrops[i];
                if (t == null) continue;
                t.position += vel * (_rainSpeeds[i] * Time.unscaledDeltaTime);

                if (t.position.y <= groundSurfaceY || t.position.x < -10.5f)
                {
                    t.position = new Vector3(Random.Range(-9.5f, 11.5f), Random.Range(5.1f, 6.4f), 0f);
                }
            }

            for (int i = 0; i < _splashes.Count; i++)
            {
                SpriteRenderer sr = _splashes[i];
                if (sr == null) continue;

                _splashTimers[i] -= Time.unscaledDeltaTime;
                if (_splashTimers[i] <= 0f)
                {
                    _splashTimers[i] = Random.Range(0.18f, 0.45f);
                    sr.transform.position = new Vector3(Random.Range(-0.5f, 9.2f), groundSurfaceY + Random.Range(-0.04f, 0.06f), 0f);
                }

                float t = Mathf.Clamp01(_splashTimers[i] / 0.25f);
                float scaleW = Mathf.Lerp(0.11f, 0.03f, t);
                sr.transform.localScale = new Vector3(scaleW, 0.012f, 1f);
                float alpha = Mathf.Sin(t * Mathf.PI) * (0.14f + _flashIntensity * 0.22f);
                sr.color = new Color(0.72f, 0.82f, 0.96f, alpha);
            }
        }

        private void UpdateZombies()
        {
            Color targetColor = Color.Lerp(zombieSilhouetteColor, zombieLitColor, _flashIntensity);
            float t = Time.unscaledTime;

            for (int i = 0; i < zombies.Count; i++)
            {
                MenuZombieRig z = zombies[i];
                if (z == null || z.root == null) continue;

                // Walk from off-screen right all the way off the left edge/behind sidebar so they disappear naturally
                Vector3 pos = z.root.position;
                pos.x -= z.speed * Time.unscaledDeltaTime;
                if (pos.x < z.minX) pos.x = z.maxX;
                z.root.position = pos;

                float phase = t * (2.6f + z.speed * 2.4f) + z.phaseOffset;
                float swing = Mathf.Sin(phase) * 24f;
                float bob = Mathf.Abs(Mathf.Sin(phase)) * 0.035f;

                if (z.torso != null)
                {
                    z.torso.localPosition = new Vector3(0f, 0.28f + bob, 0f);
                    z.torso.localRotation = Quaternion.Euler(0f, 0f, -6f + Mathf.Sin(phase * 2f) * 3f);
                }
                if (z.legFront != null) z.legFront.localRotation = Quaternion.Euler(0f, 0f, swing);
                if (z.legBack != null) z.legBack.localRotation = Quaternion.Euler(0f, 0f, -swing);
                if (z.arm != null) z.arm.localRotation = Quaternion.Euler(0f, 0f, -12f + Mathf.Sin(phase) * 16f);

                if (z.renderers != null)
                {
                    for (int r = 0; r < z.renderers.Length; r++)
                    {
                        if (z.renderers[r] != null)
                        {
                            float shade = z.renderers[r].name.Contains("Back") ? 0.72f : 1f;
                            z.renderers[r].color = new Color(targetColor.r * shade, targetColor.g * shade, targetColor.b * shade, targetColor.a);
                        }
                    }
                }

                if (z.eyeRenderers != null)
                {
                    float eyePulse = 0.62f + 0.24f * Mathf.Sin(t * 2.1f + z.phaseOffset);
                    Color eyeCol = Color.Lerp(
                        new Color(0.84f, 0.90f, 0.96f, eyePulse),
                        new Color(1f, 1f, 1f, 1f),
                        _flashIntensity);
                    for (int e = 0; e < z.eyeRenderers.Length; e++)
                    {
                        if (z.eyeRenderers[e] != null) z.eyeRenderers[e].color = eyeCol;
                    }
                }
            }
        }

        private void UpdateLightning()
        {
            _nextLightningTimer -= Time.unscaledDeltaTime;
            if (_nextLightningTimer <= 0f)
            {
                _nextLightningTimer = Random.Range(3.4f, 6.8f);
                StartCoroutine(LightningFlashRoutine(Random.Range(1.8f, 6.8f)));
            }

            _flashIntensity = Mathf.MoveTowards(_flashIntensity, 0f, Time.unscaledDeltaTime * 2.6f);

            if (targetCamera != null)
            {
                targetCamera.backgroundColor = Color.Lerp(skyBaseColor, skyFlashColor, _flashIntensity);
            }
            if (backdropRenderer != null)
            {
                backdropRenderer.color = Color.Lerp(backdropBaseTint, backdropFlashTint, _flashIntensity);
            }

            Color propTint = Color.Lerp(propBaseTint, propFlashTint, _flashIntensity * 0.85f);
            for (int i = 0; i < stormLitProps.Count; i++)
            {
                if (stormLitProps[i] != null) stormLitProps[i].color = propTint;
            }
        }

        private IEnumerator LightningFlashRoutine(float startX)
        {
            _isFlashing = true;
            BuildRandomBolt(startX);
            _lightningBolt.enabled = true;
            _flashIntensity = 1f;
            yield return new WaitForSecondsRealtime(0.07f);

            _lightningBolt.enabled = false;
            _flashIntensity = 0.2f;
            yield return new WaitForSecondsRealtime(0.06f);

            BuildRandomBolt(startX + Random.Range(-0.35f, 0.35f));
            _lightningBolt.enabled = true;
            _flashIntensity = 0.95f;
            if (_thunderSource != null && _thunderClip != null)
            {
                _thunderSource.pitch = Random.Range(0.92f, 1.08f);
                _thunderSource.PlayOneShot(_thunderClip, 0.55f);
            }
            yield return new WaitForSecondsRealtime(0.11f);

            _lightningBolt.enabled = false;
            _isFlashing = false;
        }

        private void BuildRandomBolt(float x)
        {
            if (_lightningBolt == null) return;
            int points = 9;
            _lightningBolt.positionCount = points;
            float yTop = 5.4f;
            float yBot = -1.6f;

            for (int i = 0; i < points; i++)
            {
                float t = i / (float)(points - 1);
                float px = x + (i == 0 ? 0f : Random.Range(-0.55f, 0.55f));
                float py = Mathf.Lerp(yTop, yBot, t);
                _lightningBolt.SetPosition(i, new Vector3(px, py, 0f));
                x = px;
            }
        }
    }
}
