using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineBreach
{
    /// <summary>
    /// Manages Arya's HP, damage response, death respawn trigger, and stationary Medkit channel (PRD 10.3 & 15.3).
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField] private float baseMaxHealth = 100f;
        [SerializeField] private float invulnerabilityDuration = 0.55f;

        [Header("Medkit Healing")]
        [SerializeField] private float medkitHealAmount = 50f;
        [SerializeField] private float medkitUseDuration = 1.4f;

        [Header("Visual Feedback")]
        [SerializeField] private SpriteRenderer bodyRenderer;

        public float BaseMaxHealth => baseMaxHealth;
        public float MaxHealth => baseMaxHealth + (_inventory != null ? _inventory.GetUpgradeLevel(UpgradeType.MaxHealth) * 20f : 0f);
        public float CurrentHealth { get; private set; }
        public bool IsDead { get; private set; }
        public bool IsHealing { get; private set; }
        public float HealProgress { get; private set; }

        private PlayerInventory _inventory;
        private PlayerController _controller;
        private PlayerStealth _stealth;
        private Rigidbody2D _rb;
        private SpriteRenderer[] _allRenderers;
        private Color[] _originalColors;
        private float _invulnTimer;

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _controller = GetComponent<PlayerController>();
            _stealth = GetComponent<PlayerStealth>();
            _rb = GetComponent<Rigidbody2D>();
            CacheRenderers();

            CurrentHealth = MaxHealth;
        }

        private void CacheRenderers()
        {
            _allRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            _originalColors = new Color[_allRenderers.Length];
            for (int i = 0; i < _allRenderers.Length; i++)
            {
                _originalColors[i] = _allRenderers[i] != null ? _allRenderers[i].color : Color.white;
            }
        }

        private void Update()
        {
            if (_invulnTimer > 0f) _invulnTimer -= Time.deltaTime;

            if (IsDead || (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing))
            {
                return;
            }

            if (_stealth != null && _stealth.IsHiding) return;

            if (KeyBindingManager.WasPressedThisFrame(GameAction.UseMedkit) && !IsHealing)
            {
                TryStartMedkit();
            }

            if (IsHealing)
            {
                // Cancel if player attempts to move or jump
                if (KeyBindingManager.IsPressed(GameAction.MoveLeft) ||
                    KeyBindingManager.IsPressed(GameAction.MoveRight) ||
                    KeyBindingManager.IsPressed(GameAction.Jump))
                {
                    CancelMedkit("Healing cancelled: moved!");
                    return;
                }

                HealProgress += Time.deltaTime / medkitUseDuration;
                HUDController.Instance?.SetActionProgress("Using Medkit...", HealProgress);

                if (HealProgress >= 1f)
                {
                    CompleteMedkit();
                }
            }
        }

        private void TryStartMedkit()
        {
            if (_inventory == null || _inventory.Medkits <= 0)
            {
                HUDController.Instance?.ShowToast("No Medkits left!");
                return;
            }

            if (CurrentHealth >= MaxHealth - 0.1f)
            {
                HUDController.Instance?.ShowToast("HP already full.");
                return;
            }

            bool stationary = (_rb == null || _rb.linearVelocity.magnitude < 0.15f) &&
                              (_controller == null || _controller.IsGrounded);
            if (!stationary)
            {
                HUDController.Instance?.ShowToast("Stand still to use Medkit!");
                return;
            }

            IsHealing = true;
            HealProgress = 0f;
            AudioManager.Instance?.PlayMedkitStart();
            HUDController.Instance?.SetActionProgress("Using Medkit...", 0f);
        }

        private void CompleteMedkit()
        {
            IsHealing = false;
            HealProgress = 0f;
            if (_inventory.ConsumeMedkit())
            {
                CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + medkitHealAmount);
                AudioManager.Instance?.PlayMedkitComplete();
                SpawnHealBurst();
                HUDController.Instance?.ShowToast($"+{medkitHealAmount:0} HP Restored");
            }
            HUDController.Instance?.HideActionProgress();
            HUDController.Instance?.RefreshAll();
        }

        private void SpawnHealBurst()
        {
            GameObject fx = new GameObject("HealBurstFX");
            fx.transform.position = transform.position;
            ParticleSystem ps = fx.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.4f;
            main.loop = false;
            main.startLifetime = 0.45f;
            main.startSpeed = 1.8f;
            main.startSize = 0.11f;
            main.startColor = new Color(0.35f, 0.95f, 0.45f, 0.9f);
            main.gravityModifier = -0.35f;
            var emission = ps.emission;
            emission.enabled = false;
            ps.Emit(12);
            Destroy(fx, 0.7f);
        }

        private void CancelMedkit(string reason)
        {
            if (!IsHealing) return;
            IsHealing = false;
            HealProgress = 0f;
            HUDController.Instance?.HideActionProgress();
            HUDController.Instance?.ShowToast(reason);
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || _invulnTimer > 0f) return;

            if (IsHealing)
            {
                CancelMedkit("Healing interrupted!");
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
            _invulnTimer = invulnerabilityDuration;

            AudioManager.Instance?.PlayHurt();
            CameraFollow2D.Instance?.Shake(0.32f);
            StartCoroutine(HurtFlashRoutine());

            HUDController.Instance?.RefreshAll();

            if (CurrentHealth <= 0f)
            {
                Die();
            }
        }

        public void HealInstant(float amount)
        {
            if (IsDead) return;
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            HUDController.Instance?.RefreshAll();
        }

        public void OnMaxHealthUpgraded(float bonusHp)
        {
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + bonusHp);
            HUDController.Instance?.RefreshAll();
        }

        public void LoadFromSaveData(SaveData data)
        {
            if (data == null) return;
            baseMaxHealth = data.maxPlayerHealth > 0f ? data.maxPlayerHealth : 100f;
            CurrentHealth = Mathf.Clamp(data.playerHealth, 1f, MaxHealth);
            IsDead = false;
            IsHealing = false;
            HealProgress = 0f;
        }

        private void Die()
        {
            if (IsDead) return;
            IsDead = true;
            CancelMedkit("");
            GameManager.Instance?.HandlePlayerDeath();
        }

        private IEnumerator HurtFlashRoutine()
        {
            if (_allRenderers == null || _allRenderers.Length == 0) CacheRenderers();

            for (int i = 0; i < _allRenderers.Length; i++)
            {
                if (_allRenderers[i] != null)
                {
                    Color orig = _originalColors[i];
                    _allRenderers[i].color = new Color(1f, 0.28f, 0.28f, orig.a);
                }
            }
            yield return new WaitForSeconds(0.14f);
            for (int i = 0; i < _allRenderers.Length; i++)
            {
                if (_allRenderers[i] != null)
                {
                    _allRenderers[i].color = _originalColors[i];
                }
            }
        }
    }
}
