using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace QuarantineBreach
{
    /// <summary>
    /// Safehouse generator that powers area lighting, plays ignition + continuous hum audio, and saves a Checkpoint Snapshot (PRD 11.2 & 15.2).
    /// </summary>
    public class GeneratorCheckpoint : MonoBehaviour, IInteractable
    {
        [SerializeField] private string checkpointId = "Safehouse_01";
        [SerializeField] private Light2D[] safehouseLights;
        [SerializeField] private Transform respawnAnchor;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private bool _activated;
        private AudioSource _humSource;
        private Coroutine _humStartRoutine;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            SetupHumSource();
        }

        private void SetupHumSource()
        {
            _humSource = GetComponent<AudioSource>();
            if (_humSource == null) _humSource = gameObject.AddComponent<AudioSource>();
            _humSource.playOnAwake = false;
            _humSource.loop = true;
            _humSource.volume = 0.24f;
            _humSource.spatialBlend = 0.72f;
            _humSource.rolloffMode = AudioRolloffMode.Linear;
            _humSource.minDistance = 10.5f;
            _humSource.maxDistance = 24f;
        }

        private void Start()
        {
            SyncWithCheckpoint();
        }

        private void Update()
        {
            if (_humSource == null) return;
            bool shouldPause = Time.timeScale <= 0.01f;
            if (shouldPause && _humSource.isPlaying)
            {
                _humSource.Pause();
            }
            else if (!shouldPause && _activated && _humStartRoutine == null && _humSource.clip != null && !_humSource.isPlaying)
            {
                _humSource.UnPause();
                if (!_humSource.isPlaying) _humSource.Play();
            }
        }

        public void Configure(string id, Light2D[] lights, Transform anchor = null)
        {
            checkpointId = id;
            safehouseLights = lights;
            respawnAnchor = anchor;
            SyncWithCheckpoint();
        }

        public void SyncWithCheckpoint()
        {
            _activated = GameManager.Instance != null && GameManager.Instance.IsGeneratorActivated(checkpointId);
            ApplyLighting();
            if (_activated)
            {
                StartHumImmediate();
            }
            else if (_humSource != null && _humSource.isPlaying)
            {
                _humSource.Stop();
            }
        }

        public bool CanInteract(PlayerInteraction player) => true;

        public string GetInteractionPrompt(PlayerInteraction player)
        {
            return _activated ? "Press F to Save at Generator" : "Press F to Activate Generator";
        }

        public void Interact(PlayerInteraction player)
        {
            bool wasAlreadyActive = _activated;
            _activated = true;
            GameManager.Instance?.RegisterActivatedGenerator(checkpointId);
            ApplyLighting();

            if (!wasAlreadyActive)
            {
                AudioManager.Instance?.PlayGenerator();
                if (_humStartRoutine != null) StopCoroutine(_humStartRoutine);
                _humStartRoutine = StartCoroutine(StartHumAfterIgnition());
            }
            else
            {
                AudioManager.Instance?.PlayUIClick();
                StartHumImmediate();
            }

            Vector3 spawnPos = respawnAnchor != null ? respawnAnchor.position : player.transform.position;
            GameManager.Instance?.SaveCheckpoint(checkpointId, spawnPos);
        }

        private IEnumerator StartHumAfterIgnition()
        {
            yield return new WaitForSeconds(1.1f);
            _humStartRoutine = null;
            if (_activated) StartHumImmediate();
        }

        private void StartHumImmediate()
        {
            if (_humSource == null || AudioManager.Instance == null) return;
            if (_humSource.clip == null) _humSource.clip = AudioManager.Instance.GeneratorLoopClip;
            if (_humSource.clip != null && !_humSource.isPlaying)
            {
                _humSource.Play();
            }
        }

        private void ApplyLighting()
        {
            if (safehouseLights != null)
            {
                for (int i = 0; i < safehouseLights.Length; i++)
                {
                    if (safehouseLights[i] != null)
                    {
                        safehouseLights[i].enabled = _activated;
                    }
                }
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = _activated ? new Color(0.4f, 1f, 0.55f, 1f) : new Color(0.85f, 0.65f, 0.25f, 1f);
            }
        }
    }
}
