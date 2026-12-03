using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace QuarantineBreach
{
    /// <summary>
    /// Smooth 360-degree cursor aiming, two-handed reload & bandage-wrapping animations, and pocket-reflex Combat Knife slash.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Weapons (Pistol, M4, Shotgun)")]
        [SerializeField] private List<WeaponData> weaponConfigs = new List<WeaponData>();
        [SerializeField] private BulletProjectile bulletPrefab;

        [Header("Aim Rig & Flashlight")]
        [SerializeField] private Transform aimPivot;
        [SerializeField] private Transform weaponHoldPivot;
        [SerializeField] private Transform supportArmPivot;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Transform flashlightPivot;
        [SerializeField] private SpriteRenderer armRenderer;
        [SerializeField] private SpriteRenderer supportArmRenderer;
        [SerializeField] private SpriteRenderer weaponRenderer;
        [SerializeField] private SpriteRenderer knifeRenderer;
        [SerializeField] private SpriteRenderer medkitRenderer;
        [SerializeField] private SpriteRenderer magazineHandRenderer;
        [SerializeField] private SpriteRenderer bandageHandRenderer;
        [SerializeField] private SpriteRenderer bandageWrapRenderer;
        [SerializeField] private Light2D flashlight2D;
        [SerializeField] private Light2D muzzleFlashLight;
        [SerializeField] private float aimFollowSpeed = 24f;

        [Header("Combat Knife (Always Ready on RMB)")]
        [SerializeField] private float knifeDamage = 35f;
        [SerializeField] private float knifeRange = 1.65f;
        [SerializeField] private float knifeRadius = 0.78f;
        [SerializeField] private float knifeCooldown = 0.45f;

        public WeaponData ActiveWeapon { get; private set; }
        public int CurrentMagazineAmmo { get; private set; }
        public bool IsReloading { get; private set; }
        public Vector2 AimDirection { get; private set; } = Vector2.right;
        public bool IsFlashlightOn => !_flashlightSuppressed && _flashlightToggleOn && flashlight2D != null && flashlight2D.enabled;

        private readonly Dictionary<WeaponType, int> _magazineByType = new Dictionary<WeaponType, int>();
        private PlayerController _controller;
        private PlayerHealth _health;
        private PlayerInventory _inventory;
        private PlayerStealth _stealth;
        private Camera _mainCam;

        private float _fireCooldownTimer;
        private float _knifeTimer;
        private float _knifeAnimTimer;
        private const float KnifeAnimDuration = 0.34f;
        private float _reloadTimer;
        private float _reloadDurationTotal;
        private bool _reloadMagDropped;
        private bool _reloadMagInPlayed;
        private bool _reloadRackPlayed;
        private bool _flashlightToggleOn = true;
        private bool _flashlightSuppressed = false;
        private Coroutine _muzzleCoroutine;

        private Vector3 _aimPivotBasePos;
        private Vector3 _weaponHoldBasePos;
        private readonly Vector3 _supportArmRestPos = new Vector3(-0.06f, -0.05f, 0f);
        private float _recoilBackOffset;
        private float _recoilTiltAngle;
        private float _currentAimAngle;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _health = GetComponent<PlayerHealth>();
            _inventory = GetComponent<PlayerInventory>();
            _stealth = GetComponent<PlayerStealth>();
            _mainCam = Camera.main;

            if (aimPivot != null) _aimPivotBasePos = aimPivot.localPosition;
            if (weaponHoldPivot != null) _weaponHoldBasePos = weaponHoldPivot.localPosition;
            HideUtilityHandProps();

            EnsureDefaultMagazines();
        }

        private void Start()
        {
            if (ActiveWeapon == null && weaponConfigs.Count > 0)
            {
                EquipWeapon(WeaponType.Pistol, true);
            }
            HUDController.Instance?.RefreshAll();
        }

        private void HideUtilityHandProps()
        {
            if (knifeRenderer != null) knifeRenderer.enabled = false;
            if (medkitRenderer != null) medkitRenderer.enabled = false;
            if (magazineHandRenderer != null) magazineHandRenderer.enabled = false;
            if (bandageHandRenderer != null) bandageHandRenderer.enabled = false;
            if (bandageWrapRenderer != null) bandageWrapRenderer.enabled = false;
        }

        private void EnsureDefaultMagazines()
        {
            for (int i = 0; i < weaponConfigs.Count; i++)
            {
                WeaponData cfg = weaponConfigs[i];
                if (cfg != null && !_magazineByType.ContainsKey(cfg.weaponType))
                {
                    _magazineByType[cfg.weaponType] = cfg.baseMagazineSize;
                }
            }
        }

        public void SetWeaponConfigs(List<WeaponData> configs)
        {
            weaponConfigs = configs;
            EnsureDefaultMagazines();
            if (ActiveWeapon == null && weaponConfigs.Count > 0)
            {
                EquipWeapon(WeaponType.Pistol, true);
            }
        }

        public int GetEffectiveMagazineSize(WeaponData cfg)
        {
            if (cfg == null) return 0;
            float mult = _inventory != null ? _inventory.GetMagazineMultiplier() : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(cfg.baseMagazineSize * mult));
        }

        public int GetMagazineCount(WeaponType type)
        {
            return _magazineByType.TryGetValue(type, out int count) ? count : 0;
        }

        public void SetFlashlightSuppressed(bool suppressed)
        {
            _flashlightSuppressed = suppressed;
            UpdateFlashlightState();
        }

        private void Update()
        {
            if (_fireCooldownTimer > 0f) _fireCooldownTimer -= Time.deltaTime;
            if (_knifeTimer > 0f) _knifeTimer -= Time.deltaTime;

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                return;
            }

            if ((_health != null && _health.IsDead) || (_stealth != null && _stealth.IsHiding))
            {
                if (IsReloading) CancelReload();
                HideUtilityHandProps();
                return;
            }

            if (_health != null && _health.IsHealing)
            {
                if (IsReloading) CancelReload();
                UpdateMedkitHealPose();
                return;
            }

            if ((medkitRenderer != null && medkitRenderer.enabled) || (bandageHandRenderer != null && bandageHandRenderer.enabled))
            {
                if (medkitRenderer != null) medkitRenderer.enabled = false;
                if (bandageHandRenderer != null) bandageHandRenderer.enabled = false;
                if (bandageWrapRenderer != null) bandageWrapRenderer.enabled = false;
                if (weaponRenderer != null && _knifeAnimTimer <= 0f) weaponRenderer.enabled = true;
            }

            UpdateAimAndFlashlight();
            UpdateWeaponProceduralPose();
            HandleWeaponSwitching();
            HandleReload();
            HandleCombatInput();
        }

        private void UpdateMedkitHealPose()
        {
            int faceDir = _controller != null ? _controller.FacingDirection : 1;
            float lowerAngle = faceDir > 0 ? -24f : -156f;
            _currentAimAngle = Mathf.LerpAngle(_currentAimAngle, lowerAngle, Time.deltaTime * 10f);

            if (aimPivot != null)
            {
                aimPivot.rotation = Quaternion.Euler(0f, 0f, _currentAimAngle);
                aimPivot.localScale = faceDir < 0 ? new Vector3(1f, -1f, 1f) : Vector3.one;
                aimPivot.localPosition = Vector3.Lerp(aimPivot.localPosition, _aimPivotBasePos + new Vector3(faceDir * 0.03f, -0.08f, 0f), Time.deltaTime * 10f);
            }

            // Main arm holds wounded forearm across chest
            if (weaponHoldPivot != null)
            {
                float holdSway = Mathf.Sin(Time.time * 4.5f) * 3f;
                weaponHoldPivot.localPosition = Vector3.Lerp(weaponHoldPivot.localPosition, _weaponHoldBasePos + new Vector3(-0.04f, -0.02f, 0f), Time.deltaTime * 14f);
                weaponHoldPivot.localRotation = Quaternion.Slerp(weaponHoldPivot.localRotation, Quaternion.Euler(0f, 0f, 18f + holdSway), Time.deltaTime * 14f);
            }

            // Second arm orbits around the forearm holding the bandage roll to wrap it
            if (supportArmPivot != null)
            {
                float loopPhase = Time.time * 8.5f;
                Vector3 wrapPos = new Vector3(
                    -0.02f + Mathf.Cos(loopPhase) * 0.09f,
                    -0.01f + Mathf.Sin(loopPhase) * 0.11f,
                    0f
                );
                float wrapRot = 12f + Mathf.Sin(loopPhase) * 32f;
                supportArmPivot.localPosition = Vector3.Lerp(supportArmPivot.localPosition, wrapPos, Time.deltaTime * 22f);
                supportArmPivot.localRotation = Quaternion.Slerp(supportArmPivot.localRotation, Quaternion.Euler(0f, 0f, wrapRot), Time.deltaTime * 20f);
            }

            if (weaponRenderer != null) weaponRenderer.enabled = false;
            if (knifeRenderer != null) knifeRenderer.enabled = false;
            if (magazineHandRenderer != null) magazineHandRenderer.enabled = false;

            if (bandageHandRenderer != null)
            {
                bandageHandRenderer.enabled = true;
            }

            if (bandageWrapRenderer != null)
            {
                bandageWrapRenderer.enabled = true;
                float prog = _health != null ? Mathf.Clamp01(_health.HealProgress) : 0.5f;
                bandageWrapRenderer.transform.localScale = new Vector3(Mathf.Lerp(0.03f, 0.16f, prog), 0.10f, 1f);
            }

            if (medkitRenderer != null)
            {
                medkitRenderer.enabled = true;
                medkitRenderer.transform.localPosition = new Vector3(0.08f, -0.22f, 0f);
                float pulse = 0.62f + Mathf.Sin(Time.time * 8f) * 0.03f;
                medkitRenderer.transform.localScale = new Vector3(pulse, pulse, 1f);
            }

            Transform flTransform = flashlightPivot != null ? flashlightPivot : (flashlight2D != null ? flashlight2D.transform : null);
            if (flTransform != null)
            {
                if (flashlightPivot != null && aimPivot != null)
                {
                    flashlightPivot.position = aimPivot.position + (Vector3)(Quaternion.Euler(0f, 0f, _currentAimAngle) * Vector3.right * 0.45f);
                }
                flTransform.localScale = Vector3.one;
                flTransform.rotation = Quaternion.Euler(0f, 0f, _currentAimAngle - 90f);
            }
        }

        private void UpdateAimAndFlashlight()
        {
            if (_mainCam == null) _mainCam = Camera.main;
            Mouse mouse = Mouse.current;
            if (_mainCam == null || mouse == null) return;

            Vector3 screenPos = mouse.position.ReadValue();
            screenPos.z = Mathf.Abs(_mainCam.transform.position.z);
            Vector3 worldPos = _mainCam.ScreenToWorldPoint(screenPos);
            worldPos.z = 0f;

            Vector3 origin = aimPivot != null ? aimPivot.position : transform.position;
            Vector2 dir = ((Vector2)(worldPos - origin)).normalized;
            if (dir.sqrMagnitude > 0.001f)
            {
                AimDirection = dir;
            }

            int faceDir = worldPos.x >= transform.position.x ? 1 : -1;
            if (_controller != null)
            {
                _controller.SetFacingDirection(faceDir);
            }

            if (aimPivot != null)
            {
                float targetAngle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;
                _currentAimAngle = Mathf.LerpAngle(_currentAimAngle, targetAngle, Time.deltaTime * aimFollowSpeed);
                aimPivot.rotation = Quaternion.Euler(0f, 0f, _currentAimAngle);

                aimPivot.localScale = faceDir < 0 ? new Vector3(1f, -1f, 1f) : Vector3.one;

                float walkBob = (_controller != null && _controller.IsGrounded && _controller.IsMoving)
                    ? Mathf.Sin(Time.time * 8f) * 0.015f
                    : Mathf.Sin(Time.time * 2.4f) * 0.01f;
                aimPivot.localPosition = Vector3.Lerp(aimPivot.localPosition, _aimPivotBasePos + new Vector3(faceDir * 0.02f, walkBob, 0f), Time.deltaTime * 18f);
            }

            Transform flTransform = flashlightPivot != null ? flashlightPivot : (flashlight2D != null ? flashlight2D.transform : null);
            if (flTransform != null)
            {
                if (flashlightPivot != null)
                {
                    flashlightPivot.position = muzzlePoint != null
                        ? muzzlePoint.position
                        : (aimPivot != null ? aimPivot.position : transform.position);
                }
                flTransform.localScale = Vector3.one;
                flTransform.rotation = Quaternion.Euler(0f, 0f, _currentAimAngle - 90f);
            }

            if (KeyBindingManager.WasPressedThisFrame(GameAction.ToggleFlashlight))
            {
                _flashlightToggleOn = !_flashlightToggleOn;
                UpdateFlashlightState();
            }
        }

        private void UpdateWeaponProceduralPose()
        {
            _recoilBackOffset = Mathf.Lerp(_recoilBackOffset, 0f, Time.deltaTime * 16f);
            _recoilTiltAngle = Mathf.Lerp(_recoilTiltAngle, 0f, Time.deltaTime * 14f);

            float targetTilt = _recoilTiltAngle;
            float targetPushX = -_recoilBackOffset;
            float targetPushY = 0f;

            Vector3 supportTargetPos = _supportArmRestPos;
            float supportTargetAngle = 14f;
            bool showMagInHand = false;

            if (IsReloading && _knifeAnimTimer <= 0f)
            {
                float p = Mathf.Clamp01(_reloadTimer / Mathf.Max(0.1f, _reloadDurationTotal));

                if (p < 0.22f)
                {
                    // Stage 1: Tilt gun & pull empty magazine down out of magwell
                    float s = p / 0.22f;
                    targetTilt -= Mathf.Lerp(0f, 28f, s);
                    targetPushX -= Mathf.Lerp(0f, 0.07f, s);
                    supportTargetPos = Vector3.Lerp(_supportArmRestPos, new Vector3(0.06f, -0.22f, 0f), s);
                    supportTargetAngle = Mathf.Lerp(14f, -38f, s);
                    showMagInHand = true;
                }
                else if (p < 0.42f)
                {
                    // Stage 2: Drop empty mag, reach down to vest pouch for fresh magazine/ammo
                    float s = (p - 0.22f) / 0.20f;
                    targetTilt -= 28f;
                    targetPushX -= 0.07f;
                    supportTargetPos = Vector3.Lerp(new Vector3(0.06f, -0.22f, 0f), new Vector3(-0.14f, -0.26f, 0f), s);
                    supportTargetAngle = Mathf.Lerp(-38f, -78f, s);
                    showMagInHand = s > 0.55f;
                }
                else if (p < 0.68f)
                {
                    // Stage 3: Bring fresh mag/bullets UP into the receiver & seat firmly
                    float s = (p - 0.42f) / 0.26f;
                    float bump = s > 0.65f ? Mathf.Sin(((s - 0.65f) / 0.35f) * Mathf.PI) : 0f;
                    targetTilt -= 28f - bump * 10f;
                    targetPushX -= 0.07f;
                    targetPushY += bump * 0.045f;
                    supportTargetPos = Vector3.Lerp(new Vector3(-0.14f, -0.26f, 0f), new Vector3(0.04f, -0.04f + bump * 0.03f, 0f), Mathf.Min(1f, s * 1.35f));
                    supportTargetAngle = Mathf.Lerp(-78f, -12f, Mathf.Min(1f, s * 1.35f));
                    showMagInHand = s < 0.72f;
                }
                else if (p < 0.88f)
                {
                    // Stage 4: Two-handed bolt/slide rack backward & snap forward
                    float s = (p - 0.68f) / 0.20f;
                    float rackPull = Mathf.Sin(s * Mathf.PI);
                    targetTilt -= Mathf.Lerp(28f, 10f, s) - rackPull * 6f;
                    targetPushX -= Mathf.Lerp(0.07f, 0.02f, s) - rackPull * 0.04f;
                    supportTargetPos = new Vector3(0.02f - rackPull * 0.09f, 0.06f, 0f);
                    supportTargetAngle = 22f;
                }
                else
                {
                    // Stage 5: Smoothly return both hands to aim stance
                    float s = (p - 0.88f) / 0.12f;
                    targetTilt -= Mathf.Lerp(10f, 0f, s);
                    targetPushX -= Mathf.Lerp(0.02f, 0f, s);
                    supportTargetPos = Vector3.Lerp(new Vector3(0.02f, 0.06f, 0f), _supportArmRestPos, s);
                    supportTargetAngle = Mathf.Lerp(22f, 14f, s);
                }
            }

            if (magazineHandRenderer != null)
            {
                magazineHandRenderer.enabled = showMagInHand;
            }

            if (_knifeAnimTimer > 0f)
            {
                _knifeAnimTimer -= Time.deltaTime;
                float norm = 1f - Mathf.Clamp01(_knifeAnimTimer / KnifeAnimDuration);

                float armSwingAngle;
                float armThrustX;
                float armDipY;
                bool showKnifeBlade;

                if (norm < 0.22f)
                {
                    float w = norm / 0.22f;
                    float ease = w * w;
                    armSwingAngle = Mathf.Lerp(0f, -64f, ease);
                    armThrustX = Mathf.Lerp(0f, -0.09f, ease);
                    armDipY = Mathf.Lerp(0f, -0.09f, ease);
                    showKnifeBlade = norm > 0.10f;
                }
                else if (norm < 0.56f)
                {
                    float s = (norm - 0.22f) / 0.34f;
                    float easeOut = 1f - Mathf.Pow(1f - s, 3f);
                    armSwingAngle = Mathf.Lerp(-64f, 44f, easeOut);
                    armThrustX = Mathf.Lerp(-0.09f, 0.14f, easeOut);
                    armDipY = Mathf.Lerp(-0.09f, 0.04f, easeOut);
                    showKnifeBlade = true;
                }
                else if (norm < 0.78f)
                {
                    float r = (norm - 0.56f) / 0.22f;
                    armSwingAngle = Mathf.Lerp(44f, -45f, r);
                    armThrustX = Mathf.Lerp(0.14f, -0.06f, r);
                    armDipY = Mathf.Lerp(0.04f, -0.07f, r);
                    showKnifeBlade = true;
                }
                else
                {
                    float f = (norm - 0.78f) / 0.22f;
                    armSwingAngle = Mathf.Lerp(-45f, 0f, f);
                    armThrustX = Mathf.Lerp(-0.06f, 0f, f);
                    armDipY = Mathf.Lerp(-0.07f, 0f, f);
                    showKnifeBlade = false;
                }

                targetPushX += armThrustX;
                targetPushY += armDipY;
                targetTilt += armSwingAngle;

                // Support arm pulls back defensively during knife slash
                supportTargetPos = new Vector3(-0.14f, -0.10f, 0f);
                supportTargetAngle = -45f;

                if (weaponRenderer != null) weaponRenderer.enabled = !showKnifeBlade && norm > 0.78f;
                if (knifeRenderer != null)
                {
                    knifeRenderer.enabled = showKnifeBlade;
                    knifeRenderer.transform.localPosition = new Vector3(0.31f, 0.01f, 0f);
                    knifeRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, 10f);
                }

                if (_knifeAnimTimer <= 0f)
                {
                    if (knifeRenderer != null) knifeRenderer.enabled = false;
                    if (weaponRenderer != null) weaponRenderer.enabled = true;
                }
            }

            if (weaponHoldPivot != null)
            {
                Vector3 desiredPos = _weaponHoldBasePos + new Vector3(targetPushX, targetPushY, 0f);
                weaponHoldPivot.localPosition = Vector3.Lerp(weaponHoldPivot.localPosition, desiredPos, Time.deltaTime * 28f);
                weaponHoldPivot.localRotation = Quaternion.Slerp(weaponHoldPivot.localRotation, Quaternion.Euler(0f, 0f, targetTilt), Time.deltaTime * 24f);
            }

            if (supportArmPivot != null)
            {
                supportArmPivot.localPosition = Vector3.Lerp(supportArmPivot.localPosition, supportTargetPos, Time.deltaTime * 22f);
                supportArmPivot.localRotation = Quaternion.Slerp(supportArmPivot.localRotation, Quaternion.Euler(0f, 0f, supportTargetAngle), Time.deltaTime * 22f);
            }
        }

        private void UpdateFlashlightState()
        {
            if (flashlight2D != null)
            {
                flashlight2D.enabled = !_flashlightSuppressed && _flashlightToggleOn;
            }
        }

        private void HandleWeaponSwitching()
        {
            if (KeyBindingManager.WasPressedThisFrame(GameAction.Weapon1)) TrySwitchWeapon(WeaponType.Pistol);
            else if (KeyBindingManager.WasPressedThisFrame(GameAction.Weapon2)) TrySwitchWeapon(WeaponType.AssaultRifle);
            else if (KeyBindingManager.WasPressedThisFrame(GameAction.Weapon3)) TrySwitchWeapon(WeaponType.Shotgun);
        }

        public void TrySwitchWeapon(WeaponType targetType)
        {
            if (_inventory != null && !_inventory.IsWeaponUnlocked(targetType))
            {
                HUDController.Instance?.ShowToast($"{targetType} not unlocked yet!");
                return;
            }

            if (ActiveWeapon != null && ActiveWeapon.weaponType == targetType) return;

            if (IsReloading) CancelReload();
            EquipWeapon(targetType, false);
        }

        private void EquipWeapon(WeaponType type, bool silent)
        {
            WeaponData found = null;
            for (int i = 0; i < weaponConfigs.Count; i++)
            {
                if (weaponConfigs[i] != null && weaponConfigs[i].weaponType == type)
                {
                    found = weaponConfigs[i];
                    break;
                }
            }

            if (found == null) return;

            ActiveWeapon = found;
            if (!_magazineByType.ContainsKey(type))
            {
                _magazineByType[type] = GetEffectiveMagazineSize(found);
            }
            CurrentMagazineAmmo = _magazineByType[type];

            if (weaponRenderer != null)
            {
                if (found.weaponSprite != null)
                {
                    weaponRenderer.sprite = found.weaponSprite;
                    weaponRenderer.color = Color.white;
                }
                else
                {
                    weaponRenderer.color = found.uiTint;
                }
            }

            if (muzzlePoint != null)
            {
                muzzlePoint.localPosition = new Vector3(found.muzzleDistance > 0.1f ? found.muzzleDistance : 0.65f, 0.04f, 0f);
            }

            if (!silent)
            {
                AudioManager.Instance?.PlayUIClick();
                HUDController.Instance?.ShowToast($"Equipped: {found.displayName}");
            }
            HUDController.Instance?.RefreshAll();
        }

        private void HandleReload()
        {
            if (IsReloading)
            {
                _reloadTimer += Time.deltaTime;
                float progress = Mathf.Clamp01(_reloadTimer / Mathf.Max(0.1f, _reloadDurationTotal));
                HUDController.Instance?.SetActionProgress("Reloading...", progress);

                if (!_reloadMagDropped && progress >= 0.21f)
                {
                    _reloadMagDropped = true;
                    SpawnDroppedMagazineVisual();
                }

                if (!_reloadMagInPlayed && progress >= 0.56f)
                {
                    _reloadMagInPlayed = true;
                    AudioManager.Instance?.PlayReloadMagIn();
                }

                if (!_reloadRackPlayed && progress >= 0.76f)
                {
                    _reloadRackPlayed = true;
                    AudioManager.Instance?.PlayReloadRack();
                }

                if (_reloadTimer >= _reloadDurationTotal)
                {
                    FinishReload();
                }
                return;
            }

            if (KeyBindingManager.WasPressedThisFrame(GameAction.Reload))
            {
                TryStartReload();
            }
        }

        private void SpawnDroppedMagazineVisual()
        {
            GameObject mag = new GameObject("DroppedMagFX");
            mag.transform.position = transform.position + new Vector3(0f, -0.05f, 0f);
            SpriteRenderer sr = mag.AddComponent<SpriteRenderer>();
            sr.sprite = magazineHandRenderer != null && magazineHandRenderer.sprite != null
                ? magazineHandRenderer.sprite
                : CreateFallbackPixelSprite();
            sr.color = new Color(0.35f, 0.37f, 0.4f, 0.9f);
            sr.sortingOrder = 10;
            mag.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
            mag.AddComponent<ImpactParticleRunner>().Launch(new Vector2(-AimDirection.x * 0.6f, -0.8f), 9.5f, 0.55f, false);
        }

        private void TryStartReload()
        {
            if (ActiveWeapon == null || _inventory == null || IsReloading) return;

            int maxMag = GetEffectiveMagazineSize(ActiveWeapon);
            if (CurrentMagazineAmmo >= maxMag) return;

            int reserve = _inventory.GetReserveAmmo(ActiveWeapon.weaponType);
            if (reserve <= 0)
            {
                HUDController.Instance?.ShowToast("No reserve ammo!");
                return;
            }

            IsReloading = true;
            _reloadTimer = 0f;
            _reloadMagDropped = false;
            _reloadMagInPlayed = false;
            _reloadRackPlayed = false;
            float speedMult = _inventory.GetReloadTimeMultiplier();
            _reloadDurationTotal = ActiveWeapon.baseReloadDuration * speedMult;
            AudioManager.Instance?.PlayReload();
            HUDController.Instance?.SetActionProgress("Reloading...", 0f);
        }

        private void FinishReload()
        {
            IsReloading = false;
            if (magazineHandRenderer != null) magazineHandRenderer.enabled = false;
            HUDController.Instance?.HideActionProgress();

            if (ActiveWeapon == null || _inventory == null) return;

            int maxMag = GetEffectiveMagazineSize(ActiveWeapon);
            int needed = maxMag - CurrentMagazineAmmo;
            int loaded = _inventory.ConsumeReserveAmmo(ActiveWeapon.weaponType, needed);

            CurrentMagazineAmmo += loaded;
            _magazineByType[ActiveWeapon.weaponType] = CurrentMagazineAmmo;
            HUDController.Instance?.RefreshAll();
        }

        private void CancelReload()
        {
            IsReloading = false;
            _reloadTimer = 0f;
            if (magazineHandRenderer != null) magazineHandRenderer.enabled = false;
            HUDController.Instance?.HideActionProgress();
        }

        private void HandleCombatInput()
        {
            if (KeyBindingManager.WasPressedThisFrame(GameAction.Knife) && _knifeTimer <= 0f)
            {
                PerformKnifeAttack();
                return;
            }

            if (ActiveWeapon == null || IsReloading) return;

            bool wantsFire = ActiveWeapon.isAutomatic
                ? KeyBindingManager.IsPressed(GameAction.Shoot)
                : KeyBindingManager.WasPressedThisFrame(GameAction.Shoot);

            if (wantsFire && _fireCooldownTimer <= 0f)
            {
                TryFireWeapon();
            }
        }

        private void TryFireWeapon()
        {
            if (CurrentMagazineAmmo <= 0)
            {
                _fireCooldownTimer = 0.25f;
                TryStartReload();
                return;
            }

            CurrentMagazineAmmo--;
            _magazineByType[ActiveWeapon.weaponType] = CurrentMagazineAmmo;
            _fireCooldownTimer = 1f / Mathf.Max(0.1f, ActiveWeapon.fireRate);

            float damageMult = _inventory != null ? _inventory.GetDamageMultiplier() : 1f;
            float dmg = ActiveWeapon.baseDamage * damageMult;
            Vector3 spawnPos = muzzlePoint != null ? muzzlePoint.position : transform.position + (Vector3)(AimDirection * 0.65f);

            for (int i = 0; i < Mathf.Max(1, ActiveWeapon.pelletsPerShot); i++)
            {
                float spread = Random.Range(-ActiveWeapon.spreadAngle, ActiveWeapon.spreadAngle);
                Vector2 dir = Quaternion.Euler(0f, 0f, spread) * AimDirection;
                SpawnBullet(spawnPos, dir, dmg);
            }

            _recoilBackOffset = ActiveWeapon.weaponType == WeaponType.Shotgun ? 0.14f : 0.08f;
            _recoilTiltAngle = ActiveWeapon.weaponType == WeaponType.Shotgun ? 14f : 8f;

            AudioManager.Instance?.PlayGunshot(ActiveWeapon.weaponType);
            CameraFollow2D.Instance?.Shake(ActiveWeapon.screenShakeIntensity);
            TriggerMuzzleFlash();
            AlertEnemiesByNoise(transform.position, ActiveWeapon.noiseRadius);

            HUDController.Instance?.RefreshAll();

            if (CurrentMagazineAmmo <= 0 && _inventory != null && _inventory.GetReserveAmmo(ActiveWeapon.weaponType) > 0)
            {
                TryStartReload();
            }
        }

        private void SpawnBullet(Vector3 spawnPos, Vector2 dir, float damage)
        {
            BulletProjectile proj;
            if (bulletPrefab != null)
            {
                proj = Instantiate(bulletPrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                GameObject go = new GameObject("RuntimeBullet");
                go.transform.position = spawnPos;
                go.transform.localScale = new Vector3(0.14f, 0.035f, 1f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = CreateFallbackPixelSprite();
                proj = go.AddComponent<BulletProjectile>();
            }

            proj.Initialize(
                dir,
                ActiveWeapon.bulletSpeed,
                damage,
                ActiveWeapon.headshotMultiplier,
                ActiveWeapon.range,
                ActiveWeapon.tracerColor,
                gameObject
            );
        }

        private void PerformKnifeAttack()
        {
            _knifeTimer = knifeCooldown;
            _knifeAnimTimer = KnifeAnimDuration;
            if (weaponRenderer != null) weaponRenderer.enabled = false;
            AudioManager.Instance?.PlayKnife();

            Vector2 center = (Vector2)transform.position + AimDirection * (knifeRange * 0.68f);
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, knifeRadius);
            HashSet<EnemyBase> damagedEnemies = new HashSet<EnemyBase>();

            bool hitAny = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null) continue;
                EnemyBase enemy = hits[i].GetComponentInParent<EnemyBase>();
                if (enemy != null && !enemy.IsDead && damagedEnemies.Add(enemy))
                {
                    enemy.TakeDamage(knifeDamage, false, AimDirection, hits[i].ClosestPoint(center));
                    hitAny = true;
                }
            }

            if (hitAny)
            {
                AudioManager.Instance?.PlayKnifeHit();
                CameraFollow2D.Instance?.Shake(0.08f);
            }

            StartCoroutine(SpawnCrescentSlashRoutine(aimPivot != null ? aimPivot.position : transform.position, AimDirection));
        }

        private IEnumerator SpawnCrescentSlashRoutine(Vector3 origin, Vector2 dir)
        {
            GameObject slashObj = new GameObject("KnifeCrescentArc");
            LineRenderer lr = slashObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sortingOrder = 15;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startWidth = 0.09f;
            lr.endWidth = 0.02f;

            int segments = 10;
            lr.positionCount = segments;

            float baseAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float radius = 1.05f;

            for (int i = 0; i < segments; i++)
            {
                float t = i / (float)(segments - 1);
                float a = (baseAngle + Mathf.Lerp(-55f, 50f, t)) * Mathf.Deg2Rad;
                lr.SetPosition(i, origin + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius);
            }

            float life = 0.14f;
            float elapsed = 0f;
            while (elapsed < life)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(0.85f, 0f, elapsed / life);
                lr.startColor = new Color(0.9f, 0.96f, 1f, alpha);
                lr.endColor = new Color(0.6f, 0.8f, 1f, alpha * 0.4f);
                yield return null;
            }

            Destroy(slashObj);
        }

        private void AlertEnemiesByNoise(Vector3 origin, float radius)
        {
            EnemyBase[] enemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null && !enemies[i].IsDead)
                {
                    enemies[i].OnHearNoise(origin, radius);
                }
            }
        }

        private void TriggerMuzzleFlash()
        {
            if (muzzleFlashLight == null) return;
            if (_muzzleCoroutine != null) StopCoroutine(_muzzleCoroutine);
            _muzzleCoroutine = StartCoroutine(MuzzleFlashRoutine());
        }

        private IEnumerator MuzzleFlashRoutine()
        {
            muzzleFlashLight.enabled = true;
            yield return new WaitForSeconds(0.045f);
            muzzleFlashLight.enabled = false;
        }

        private static Sprite _cachedPixelSprite;
        private static Sprite CreateFallbackPixelSprite()
        {
            if (_cachedPixelSprite != null) return _cachedPixelSprite;
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _cachedPixelSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return _cachedPixelSprite;
        }

        public void WriteToSaveData(SaveData data)
        {
            data.activeWeapon = ActiveWeapon != null ? ActiveWeapon.weaponId : "pistol";
            data.pistolMag = GetMagazineCount(WeaponType.Pistol);
            data.rifleMag = GetMagazineCount(WeaponType.AssaultRifle);
            data.shotgunMag = GetMagazineCount(WeaponType.Shotgun);
        }

        public void LoadFromSaveData(SaveData data)
        {
            if (data == null) return;
            _magazineByType[WeaponType.Pistol] = data.pistolMag;
            _magazineByType[WeaponType.AssaultRifle] = data.rifleMag;
            _magazineByType[WeaponType.Shotgun] = data.shotgunMag;

            WeaponType activeType = PlayerInventory.IdToWeaponType(data.activeWeapon);
            EquipWeapon(activeType, true);
        }
    }
}
