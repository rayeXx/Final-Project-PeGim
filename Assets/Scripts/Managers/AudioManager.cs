using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Centralized audio manager synthesizing realistic multi-layered SFX and dark horror ambience when AudioClips are not yet assigned.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const int SampleRate = 44100;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Optional External Clips")]
        [SerializeField] private AudioClip bgmClip;
        [SerializeField] private AudioClip pistolClip;
        [SerializeField] private AudioClip rifleClip;
        [SerializeField] private AudioClip shotgunClip;
        [SerializeField] private AudioClip knifeClip;
        [SerializeField] private AudioClip reloadClip;
        [SerializeField] private AudioClip hurtClip;
        [SerializeField] private AudioClip pickupClip;
        [SerializeField] private AudioClip generatorClip;
        [SerializeField] private AudioClip doorClip;
        [SerializeField] private AudioClip uiClickClip;

        private AudioClip _procBgm;
        private AudioClip _procPistol;
        private AudioClip _procRifle;
        private AudioClip _procShotgun;
        private AudioClip _procKnifeSwing;
        private AudioClip _procKnifeHit;
        private AudioClip _procMagOut;
        private AudioClip _procMagIn;
        private AudioClip _procBoltRack;
        private AudioClip _procMedkitStart;
        private AudioClip _procMedkitFinish;
        private AudioClip[] _procFootsteps;
        private int _lastFootstepIndex = -1;
        private AudioClip _procJump;
        private AudioClip _procLand;
        private AudioClip _procZombieAttack;
        private AudioClip _procZombieHurt;
        private AudioClip _procZombieDeath;
        private AudioClip _procImpactConcrete;
        private AudioClip _procImpactMetal;
        private AudioClip _procImpactFlesh;
        private AudioClip _procHurt;
        private AudioClip _procPickup;
        private AudioClip _procDoor;
        private AudioClip _procGenerator;
        private AudioClip _procGeneratorLoop;
        private AudioClip _procUiClick;
        private AudioClip _procUiHover;
        private AudioClip _procPaperRustle;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (musicSource == null)
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.loop = true;
                musicSource.volume = 0.22f;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
                sfxSource.volume = 0.75f;
            }

            BuildProceduralClips();

            AudioClip musicToPlay = bgmClip != null ? bgmClip : _procBgm;
            if (musicToPlay != null && !musicSource.isPlaying)
            {
                musicSource.clip = musicToPlay;
                musicSource.Play();
            }
        }

        private void BuildProceduralClips()
        {
            _procBgm = CreateHorrorAmbienceClip("BGM_DarkAmbience", 6.0f);

            _procPistol = CreateGunshotClip("SFX_Pistol", 0.32f, 165f, 38f, 0.72f, false);
            _procRifle = CreateGunshotClip("SFX_M4", 0.28f, 230f, 52f, 0.85f, false);
            _procShotgun = CreateShotgunClip("SFX_Shotgun", 0.62f);

            _procKnifeSwing = CreateWhooshClip("SFX_KnifeSwing", 0.16f, 320f, 1350f);
            _procKnifeHit = CreateFleshImpactClip("SFX_KnifeHit", 0.14f, 180f);

            _procMagOut = CreateMetallicClickClip("SFX_MagOut", 0.07f, 1450f, 0.45f);
            _procMagIn = CreateThudClickClip("SFX_MagIn", 0.09f, 170f, 920f);
            _procBoltRack = CreateRackClip("SFX_BoltRack", 0.16f);

            _procMedkitStart = CreateZipperRustleClip("SFX_MedkitStart", 0.18f);
            _procMedkitFinish = CreateMedkitFinishClip("SFX_MedkitFinish", 0.26f);

            _procFootsteps = new[]
            {
                CreateFootstepClip("SFX_Footstep_0", 0.115f, 0),
                CreateFootstepClip("SFX_Footstep_1", 0.115f, 1),
                CreateFootstepClip("SFX_Footstep_2", 0.115f, 2),
                CreateFootstepClip("SFX_Footstep_3", 0.115f, 3)
            };
            _procJump = CreateWhooshClip("SFX_Jump", 0.11f, 160f, 420f);
            _procLand = CreateThudClickClip("SFX_Land", 0.10f, 110f, 280f);

            _procZombieAttack = CreateZombieClawClip("SFX_ZombieClaw", 0.34f);
            _procZombieHurt = CreateFleshImpactClip("SFX_ZombieHurt", 0.16f, 130f);
            _procZombieDeath = CreateZombieDeathClip("SFX_ZombieDeath", 0.48f);

            _procImpactConcrete = CreateMetallicClickClip("SFX_ImpactConcrete", 0.06f, 620f, 0.42f);
            _procImpactMetal = CreateMetallicClickClip("SFX_ImpactMetal", 0.11f, 2450f, 0.48f);
            _procImpactFlesh = CreateFleshImpactClip("SFX_ImpactFlesh", 0.09f, 165f);

            _procHurt = CreateFleshImpactClip("SFX_PlayerHurt", 0.20f, 115f);
            _procPickup = CreateChimeClip("SFX_Pickup", 0.12f, 660f, 990f);
            _procDoor = CreateThudClickClip("SFX_Door", 0.22f, 85f, 520f);
            _procGenerator = CreateGeneratorClip("SFX_Generator", 1.45f);
            _procGeneratorLoop = CreateGeneratorLoopClip("SFX_GeneratorLoop", 1.60f);
            _procUiClick = CreateMetallicClickClip("SFX_UIClick", 0.045f, 980f, 0.35f);
            _procUiHover = CreateMetallicClickClip("SFX_UIHover", 0.024f, 1520f, 0.18f);
            _procPaperRustle = CreateZipperRustleClip("SFX_PaperRustle", 0.12f);
        }

        public void PlayGunshot(WeaponType type)
        {
            AudioClip clip = type switch
            {
                WeaponType.Pistol => pistolClip != null ? pistolClip : _procPistol,
                WeaponType.AssaultRifle => rifleClip != null ? rifleClip : _procRifle,
                WeaponType.Shotgun => shotgunClip != null ? shotgunClip : _procShotgun,
                _ => _procPistol
            };

            float pitch = type switch
            {
                WeaponType.Pistol => Random.Range(0.96f, 1.04f),
                WeaponType.AssaultRifle => Random.Range(0.95f, 1.05f),
                WeaponType.Shotgun => Random.Range(0.94f, 1.03f),
                _ => 1f
            };

            PlaySfx(clip, pitch, 0.72f);
        }

        public void PlayKnife() => PlaySfx(knifeClip != null ? knifeClip : _procKnifeSwing, Random.Range(0.95f, 1.08f), 0.65f);
        public void PlayKnifeHit() => PlaySfx(_procKnifeHit, Random.Range(0.92f, 1.08f), 0.7f);
        public void PlayReload() => PlaySfx(reloadClip != null ? reloadClip : _procMagOut, Random.Range(0.96f, 1.04f), 0.55f);
        public void PlayReloadMagIn() => PlaySfx(_procMagIn, Random.Range(0.96f, 1.04f), 0.55f);
        public void PlayReloadRack() => PlaySfx(_procBoltRack, Random.Range(0.97f, 1.03f), 0.6f);
        public void PlayMedkitStart() => PlaySfx(_procMedkitStart, 1f, 0.45f);
        public void PlayMedkitComplete() => PlaySfx(_procMedkitFinish, 1f, 0.55f);
        public void PlayFootstep()
        {
            if (_procFootsteps == null || _procFootsteps.Length == 0) return;
            int idx = Random.Range(0, _procFootsteps.Length);
            if (_procFootsteps.Length > 1 && idx == _lastFootstepIndex)
            {
                idx = (idx + 1) % _procFootsteps.Length;
            }
            _lastFootstepIndex = idx;
            PlaySfx(_procFootsteps[idx], Random.Range(0.92f, 1.08f), Random.Range(0.26f, 0.34f));
        }
        public void PlayJump() => PlaySfx(_procJump, Random.Range(0.95f, 1.05f), 0.3f);
        public void PlayLand() => PlaySfx(_procLand, Random.Range(0.92f, 1.06f), 0.42f);
        public void PlayZombieAttack() => PlaySfx(_procZombieAttack, Random.Range(0.9f, 1.08f), 0.55f);
        public void PlayZombieHurt() => PlaySfx(_procZombieHurt, Random.Range(0.9f, 1.12f), 0.5f);
        public void PlayZombieDeath() => PlaySfx(_procZombieDeath, Random.Range(0.9f, 1.05f), 0.6f);
        public void PlayImpactConcrete() => PlaySfx(_procImpactConcrete, Random.Range(0.85f, 1.15f), 0.32f);
        public void PlayImpactMetal() => PlaySfx(_procImpactMetal, Random.Range(0.92f, 1.12f), 0.36f);
        public void PlayImpactFlesh() => PlaySfx(_procImpactFlesh, Random.Range(0.92f, 1.10f), 0.42f);
        public void PlayHurt() => PlaySfx(hurtClip != null ? hurtClip : _procHurt, Random.Range(0.92f, 1.04f), 0.68f);
        public void PlayPickup() => PlaySfx(pickupClip != null ? pickupClip : _procPickup, 1f, 0.48f);
        public AudioClip GeneratorLoopClip => _procGeneratorLoop;
        public void PlayGenerator() => PlaySfx(generatorClip != null ? generatorClip : _procGenerator, 1f, 0.78f);
        public void PlayDoor() => PlaySfx(doorClip != null ? doorClip : _procDoor, Random.Range(0.94f, 1.04f), 0.58f);
        public void PlayPaperRustle() => PlaySfx(_procPaperRustle, Random.Range(1.18f, 1.35f), 0.42f);
        public void PlayUIClick() => PlaySfx(uiClickClip != null ? uiClickClip : _procUiClick, 1f, 0.35f);
        public void PlayUIHover() => PlaySfx(_procUiHover, Random.Range(0.96f, 1.04f), 0.16f);

        private void PlaySfx(AudioClip clip, float pitch, float volume)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volume);
        }

        private static AudioClip CreateGunshotClip(string name, float duration, float startFreq, float endFreq, float punchGain, bool addPumpRack)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)count;

                // 1. Sharp supersonic crack (first 12ms)
                float crackEnv = Mathf.Exp(-t * 240f);
                float crack = Random.Range(-1f, 1f) * crackEnv * 0.9f;

                // 2. Low-end ballistic thump with fast pitch drop
                float freq = Mathf.Lerp(endFreq, startFreq, Mathf.Exp(-t * 36f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float thumpEnv = Mathf.Exp(-t * 22f);
                float thump = Mathf.Sin(phase) * thumpEnv * punchGain;

                // 3. Filtered outdoor gunshot tail
                float rawNoise = Random.Range(-1f, 1f);
                lp = Mathf.Lerp(lp, rawNoise, 0.14f);
                float tailEnv = Mathf.Exp(-t * 9.5f);
                float tail = lp * tailEnv * 0.55f;

                // 4. Optional shotgun pump rack near end
                float pump = 0f;
                if (addPumpRack)
                {
                    if (t > 0.25f && t < 0.29f)
                    {
                        float pt = (t - 0.25f) / 0.04f;
                        pump = Mathf.Sin(2f * Mathf.PI * 1350f * t) * (1f - pt) * 0.28f + Random.Range(-1f, 1f) * (1f - pt) * 0.18f;
                    }
                    else if (t > 0.34f && t < 0.39f)
                    {
                        float pt = (t - 0.34f) / 0.05f;
                        pump = Mathf.Sin(2f * Mathf.PI * 1650f * t) * (1f - pt) * 0.32f + Random.Range(-1f, 1f) * (1f - pt) * 0.18f;
                    }
                }

                float sample = Mathf.Clamp((crack + thump + tail) * (1f - norm * 0.2f) + pump, -0.98f, 0.98f);
                data[i] = sample * 0.85f;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateShotgunClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float lpLow = 0f;
            float lpMid = 0f;
            float subPhase = 0f;
            float chestPhase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float raw = Random.Range(-1f, 1f);

                // Dual-band blast noise: dark heavy low-roar + tight gritty mid-roar
                lpLow = Mathf.Lerp(lpLow, raw, 0.065f);
                lpMid = Mathf.Lerp(lpMid, raw, 0.24f);

                // 1. Massive initial powder crack (0..18ms)
                float crack = raw * Mathf.Exp(-t * 175f) * 0.95f;

                // 2. Heavy 12-gauge chest boom + sub punch (145Hz -> 36Hz)
                float subFreq = Mathf.Lerp(36f, 145f, Mathf.Exp(-t * 24f));
                subPhase += 2f * Mathf.PI * subFreq / SampleRate;
                float subPunch = Mathf.Sin(subPhase) * Mathf.Exp(-t * 14f) * 1.15f;

                float chestFreq = Mathf.Lerp(72f, 260f, Mathf.Exp(-t * 42f));
                chestPhase += 2f * Mathf.PI * chestFreq / SampleRate;
                float chestPunch = Mathf.Sin(chestPhase) * Mathf.Exp(-t * 28f) * 0.72f;

                // 3. Thick gunblast tail + concrete urban slapback echoes at 72ms and 148ms
                float mainRoar = (lpLow * 0.95f + lpMid * 0.65f) * Mathf.Exp(-t * 7.2f);
                float echo1 = t > 0.072f ? (lpLow * 0.45f) * Mathf.Exp(-(t - 0.072f) * 11f) * 0.36f : 0f;
                float echo2 = t > 0.148f ? (lpLow * 0.38f) * Mathf.Exp(-(t - 0.148f) * 10f) * 0.22f : 0f;

                // Soft tube saturation for warm ballistic punch without digital harshness
                float blast = mainRoar + crack + subPunch + chestPunch + echo1 + echo2;
                blast = Mathf.Clamp(blast * 0.85f, -1f, 1f);
                blast = blast - 0.28f * blast * blast * blast;

                // 4. Authentic dry pump-action forend rack ("CHK-CHAK" at 0.34s & 0.44s) — zero sine whistles
                float pump = 0f;
                if (t >= 0.335f && t < 0.385f)
                {
                    float pt = t - 0.335f;
                    float env = Mathf.Exp(-pt * 95f);
                    float railSlide = (lpMid - lpLow) * Mathf.Exp(-pt * 48f) * 0.65f;
                    float latch = (Mathf.Sin(2f * Mathf.PI * 640f * pt) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1420f * pt)) * Mathf.Exp(-pt * 145f) * 0.42f;
                    pump = (railSlide + latch) * env * 0.9f;
                }
                else if (t >= 0.435f && t < 0.495f)
                {
                    float pt = t - 0.435f;
                    float env = Mathf.Exp(-pt * 88f);
                    float forwardLock = (lpMid - lpLow) * Mathf.Exp(-pt * 52f) * 0.72f;
                    float boltStop = (Mathf.Sin(2f * Mathf.PI * 760f * pt) + 0.55f * Mathf.Sin(2f * Mathf.PI * 1780f * pt)) * Mathf.Exp(-pt * 150f) * 0.48f;
                    pump = (forwardLock + boltStop) * env * 0.95f;
                }

                float fadeOut = t > duration - 0.04f ? Mathf.Clamp01((duration - t) / 0.04f) : 1f;
                data[i] = Mathf.Clamp(blast * 0.92f + pump, -0.98f, 0.98f) * fadeOut;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateWhooshClip(string name, float duration, float fStart, float fEnd)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float norm = i / (float)count;
                float env = Mathf.Sin(norm * Mathf.PI);
                float freq = Mathf.Lerp(fStart, fEnd, norm);
                phase += 2f * Mathf.PI * freq / SampleRate;
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), 0.22f);
                data[i] = (lp * 0.55f + Mathf.Sin(phase) * 0.18f) * env * 0.7f;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFleshImpactClip(string name, float duration, float baseFreq)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float freq = Mathf.Lerp(45f, baseFreq, Mathf.Exp(-t * 25f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), 0.18f);
                float env = Mathf.Exp(-t * 18f);
                data[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.7f + lp * 0.5f) * env, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateMetallicClickClip(string name, float duration, float freq, float gain)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 55f);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * (freq * 1.48f) * t);
                data[i] = (tone * 0.5f + Random.Range(-1f, 1f) * 0.2f) * env * gain;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateThudClickClip(string name, float duration, float thudFreq, float clickFreq)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 26f);
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), 0.12f);
                float thud = Mathf.Sin(2f * Mathf.PI * thudFreq * t) * 0.65f;
                float click = Mathf.Sin(2f * Mathf.PI * clickFreq * t) * Mathf.Exp(-t * 60f) * 0.35f;
                data[i] = Mathf.Clamp((thud + lp * 0.4f) * env + click, -0.95f, 0.95f) * 0.75f;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateRackClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float c1 = t < 0.055f ? Mathf.Exp(-t * 50f) * Mathf.Sin(2f * Mathf.PI * 1650f * t) : 0f;
                float c2 = t > 0.075f ? Mathf.Exp(-(t - 0.075f) * 45f) * Mathf.Sin(2f * Mathf.PI * 2050f * t) : 0f;
                float grit = Random.Range(-1f, 1f) * 0.14f * (1f - i / (float)count);
                data[i] = Mathf.Clamp((c1 + c2) * 0.45f + grit, -0.9f, 0.9f);
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateZipperRustleClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float norm = i / (float)count;
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), 0.35f);
                float zip = Mathf.Sin(norm * 26f * Mathf.PI) > 0f ? 1f : 0.4f;
                data[i] = lp * zip * Mathf.Sin(norm * Mathf.PI) * 0.45f;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateMedkitFinishClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)count;
                float hiss = Random.Range(-1f, 1f) * Mathf.Exp(-t * 14f) * 0.25f;
                float chime = Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.22f + Mathf.Sin(2f * Mathf.PI * 780f * t) * 0.18f;
                data[i] = (hiss + chime * Mathf.Sin(norm * Mathf.PI)) * 0.65f;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateFootstepClip(string name, float duration, int variant)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(1337 + variant * 97);

            float lpLow = 0f;
            float lpMid = 0f;
            float heelPhase = 0f;
            float heelStartHz = 122f + variant * 9f;
            float solePitchHz = 285f + variant * 24f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);

                lpLow = Mathf.Lerp(lpLow, white, 0.08f);
                lpMid = Mathf.Lerp(lpMid, white, 0.34f);
                float gritBand = lpMid - lpLow;

                // 1. Heavy boot heel strike (0..28ms)
                float fHeel = Mathf.Lerp(42f, heelStartHz, Mathf.Exp(-t * 95f));
                heelPhase += 2f * Mathf.PI * fHeel / SampleRate;
                float heelThump = Mathf.Sin(heelPhase) * Mathf.Exp(-t * 42f) * 0.62f;

                // Crisp boot rubber sole tap on pavement
                float rubberTap = Mathf.Sin(2f * Mathf.PI * solePitchHz * t) * Mathf.Exp(-t * 165f) * 0.24f;

                // 2. Asphalt gravel/grit crunch (micro bursts during sole weight transfer 8..62ms)
                float rollEnv = Mathf.Exp(-Mathf.Pow((t - 0.024f) / 0.022f, 2f));
                float microGrain = rng.NextDouble() < 0.14 ? 1.55f : 0.72f;
                float gravel = gritBand * rollEnv * microGrain * 0.58f;

                // 3. Soft toe scuff near end of step (50..95ms)
                float toeEnv = Mathf.Exp(-Mathf.Pow((t - 0.064f) / 0.020f, 2f));
                float toeTap = Mathf.Sin(2f * Mathf.PI * (84f + variant * 5f) * t) * toeEnv * 0.18f;
                float toeBrush = lpMid * toeEnv * 0.24f;

                float fadeOut = t > duration - 0.015f ? Mathf.Clamp01((duration - t) / 0.015f) : 1f;
                data[i] = Mathf.Clamp((heelThump + rubberTap + gravel + toeTap + toeBrush) * 0.88f, -0.95f, 0.95f) * fadeOut;
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateZombieClawClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)count;
                float env = Mathf.Sin(norm * Mathf.PI);
                float growl = Mathf.Sin(2f * Mathf.PI * (88f + Mathf.Sin(t * 24f) * 14f) * t) * 0.45f;
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), 0.28f);
                float rasp = lp * 0.55f;
                data[i] = Mathf.Clamp((growl + rasp) * env, -0.95f, 0.95f) * 0.65f;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateZombieDeathClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)count;
                float freq = Mathf.Lerp(115f, 48f, norm);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float groan = Mathf.Sin(phase) * (1f - norm) * 0.42f;
                // Body hit floor around t=0.34s
                float bodyThud = (t > 0.31f && t < 0.44f)
                    ? Mathf.Sin(2f * Mathf.PI * 75f * t) * Mathf.Exp(-(t - 0.31f) * 28f) * 0.65f
                    : 0f;
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), 0.16f);
                data[i] = Mathf.Clamp(groan + lp * (1f - norm) * 0.25f + bodyThud, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChimeClip(string name, float duration, float f1, float f2)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float freq = i < count / 2 ? f1 : f2;
                float env = 1f - i / (float)count;
                data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.35f;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateGeneratorClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), 0.14f);

                float crankCycle = Mathf.Sin(2f * Mathf.PI * 5.2f * t);
                float sputter = (t < 0.68f) ? Mathf.Max(0f, crankCycle) * Mathf.Exp(-t * 1.1f) : 0f;

                float spinBlend = Mathf.Clamp01((t - 0.50f) / 0.55f);
                float freq = Mathf.Lerp(32f, 58f, spinBlend) + sputter * 12f;
                phase += 2f * Mathf.PI * freq / SampleRate;

                float piston = Mathf.Sin(phase) * 0.45f + Mathf.Sin(phase * 2f) * 0.28f + Mathf.Sin(phase * 3f) * 0.14f;
                float chug = 0.55f + 0.45f * Mathf.Sin(phase * 0.5f);
                float exhaustRattle = lp * (0.25f + sputter * 0.35f + spinBlend * 0.18f);

                float fadeIn = Mathf.Clamp01(t / 0.04f);
                float fadeOut = t > duration - 0.18f ? Mathf.Clamp01((duration - t) / 0.18f) : 1f;
                float raw = (piston * chug * (0.4f + spinBlend * 0.65f + sputter * 0.45f) + exhaustRattle) * fadeIn * fadeOut;
                data[i] = Mathf.Clamp(raw * 0.72f, -0.92f, 0.92f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateGeneratorLoopClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;
            const float cycles = 92f;

            for (int i = 0; i < count; i++)
            {
                float angle = 2f * Mathf.PI * i / count;
                float engine = Mathf.Sin(angle * cycles) * 0.40f
                             + Mathf.Sin(angle * cycles * 2f) * 0.24f
                             + Mathf.Sin(angle * cycles * 3f) * 0.12f;
                float chug = 0.70f + 0.30f * Mathf.Sin(angle * (cycles * 0.5f));
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), 0.10f);
                data[i] = Mathf.Clamp((engine * chug + lp * 0.18f) * 0.55f, -0.8f, 0.8f);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateHorrorAmbienceClip(string name, float duration)
        {
            int count = Mathf.RoundToInt(SampleRate * duration);
            float[] data = new float[count];
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float loopAngle = 2f * Mathf.PI * i / count;
                float sub = Mathf.Sin(loopAngle * 220f) * 0.14f + Mathf.Sin(loopAngle * 330f) * 0.08f;
                float pulse = 0.65f + 0.35f * Mathf.Sin(loopAngle * 2f);
                lp = Mathf.Lerp(lp, Random.Range(-1f, 1f), 0.015f);
                float wind = lp * 0.35f * (0.6f + 0.4f * Mathf.Sin(loopAngle * 3f + t * 0.1f));
                data[i] = Mathf.Clamp((sub * pulse + wind) * 0.35f, -0.5f, 0.5f);
            }
            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
