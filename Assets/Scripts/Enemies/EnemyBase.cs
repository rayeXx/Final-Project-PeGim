using System.Collections;
using UnityEngine;

namespace QuarantineBreach
{
    public enum EnemyState
    {
        Idle,
        Patrol,
        Detect,
        Chase,
        Attack,
        Hurt,
        Dead
    }

    /// <summary>
    /// Base Finite State Machine and multi-factor detection AI for Quarantine Breach zombies (PRD Section 8).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyBase : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] protected string enemyId = "";

        [Header("Stats")]
        [SerializeField] protected float maxHealth = 60f;
        [SerializeField] protected float patrolSpeed = 1.4f;
        [SerializeField] protected float chaseSpeed = 2.6f;
        [SerializeField] protected float attackDamage = 15f;
        [SerializeField] protected float attackRange = 1.35f;
        [SerializeField] protected float attackCooldown = 1.15f;
        [SerializeField] protected float bodyDamageMultiplier = 1f;

        [Header("Detection (PRD 8.3)")]
        [SerializeField] protected float visionRange = 7.5f;
        [SerializeField] protected float proximityDetectRange = 2.4f;
        [SerializeField] protected float flashlightDetectRange = 9.5f;
        [SerializeField] protected float loseTargetTime = 5.0f;
        [SerializeField] protected LayerMask obstacleLayer;

        [Header("Patrol")]
        [SerializeField] protected float patrolRange = 3.5f;

        [Header("Drop")]
        [SerializeField] protected int scrapDropAmount = 6;
        [SerializeField] protected int bonusPistolAmmoDrop = 0;
        [SerializeField] protected int bonusRifleAmmoDrop = 0;
        [SerializeField] protected int bonusMedkitDrop = 0;
        [SerializeField] protected Sprite lootDropSprite;

        [Header("Visuals")]
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected Transform visualTransform;

        public EnemyState CurrentState { get; protected set; } = EnemyState.Patrol;
        public bool IsDead => CurrentState == EnemyState.Dead;

        protected Rigidbody2D Rb;
        protected Transform PlayerTransform;
        protected PlayerHealth PlayerHealthComp;
        protected PlayerStealth PlayerStealthComp;
        protected PlayerCombat PlayerCombatComp;

        protected float CurrentHealth;
        protected Vector3 SpawnPosition;
        protected int FacingDir = 1;
        protected float AttackTimer;
        protected float LoseTargetTimer;
        protected Vector3 LastKnownPlayerPos;
        protected bool HasInvestigateTarget;

        private Color _originalColor = Color.white;
        private SpriteRenderer[] _allRenderers;
        private Color[] _originalColors;
        private EnemyProceduralAnimator _proceduralAnimator;
        private float _hurtTimer;
        private Vector2 _lastHitDir = Vector2.right;

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            _proceduralAnimator = GetComponent<EnemyProceduralAnimator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (visualTransform == null && spriteRenderer != null) visualTransform = spriteRenderer.transform;
            if (spriteRenderer != null) _originalColor = spriteRenderer.color;

            _allRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            _originalColors = new Color[_allRenderers.Length];
            for (int i = 0; i < _allRenderers.Length; i++)
            {
                _originalColors[i] = _allRenderers[i] != null ? _allRenderers[i].color : Color.white;
            }
            SpawnPosition = transform.position;
            CurrentHealth = maxHealth;

            if (string.IsNullOrEmpty(enemyId))
            {
                enemyId = $"{gameObject.name}_{transform.position.x:F1}_{transform.position.y:F1}";
            }

            int groundLayer = LayerMask.NameToLayer("Ground");
            int obsLayer = LayerMask.NameToLayer("Obstacle");
            int mask = 0;
            if (groundLayer >= 0) mask |= 1 << groundLayer;
            if (obsLayer >= 0) mask |= 1 << obsLayer;
            if (mask != 0) obstacleLayer = mask;
        }

        protected virtual void Start()
        {
            CachePlayer();
            SyncWithCheckpoint();
        }

        public void SyncWithCheckpoint()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsEnemyDefeated(enemyId))
            {
                CurrentState = EnemyState.Dead;
                gameObject.SetActive(false);
            }
        }

        private void CachePlayer()
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                PlayerTransform = p.transform;
                PlayerHealthComp = p.GetComponent<PlayerHealth>();
                PlayerStealthComp = p.GetComponent<PlayerStealth>();
                PlayerCombatComp = p.GetComponent<PlayerCombat>();
            }
        }

        protected virtual void Update()
        {
            if (IsDead) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing) return;

            if (PlayerTransform == null) CachePlayer();
            if (AttackTimer > 0f) AttackTimer -= Time.deltaTime;

            if (_hurtTimer > 0f)
            {
                _hurtTimer -= Time.deltaTime;
                if (_hurtTimer <= 0f && !IsDead)
                {
                    CurrentState = EnemyState.Chase;
                }
                return;
            }

            UpdateFSM();
        }

        protected virtual void UpdateFSM()
        {
            bool playerVisible = CanCurrentlySeePlayer() || IsAlertedByFlashlight();

            if (playerVisible && PlayerTransform != null)
            {
                LastKnownPlayerPos = PlayerTransform.position;
                HasInvestigateTarget = true;
                LoseTargetTimer = loseTargetTime;

                float dist = Vector2.Distance(transform.position, PlayerTransform.position);
                if (dist <= attackRange)
                {
                    CurrentState = EnemyState.Attack;
                }
                else
                {
                    CurrentState = EnemyState.Chase;
                }
            }
            else if (CurrentState == EnemyState.Chase || CurrentState == EnemyState.Attack || CurrentState == EnemyState.Detect)
            {
                LoseTargetTimer -= Time.deltaTime;
                if (LoseTargetTimer <= 0f || (PlayerStealthComp != null && PlayerStealthComp.IsHiding && !PlayerStealthComp.WasSpottedEntering))
                {
                    HasInvestigateTarget = false;
                    CurrentState = EnemyState.Patrol;
                }
            }

            switch (CurrentState)
            {
                case EnemyState.Idle:
                    Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                    break;

                case EnemyState.Patrol:
                    DoPatrol();
                    break;

                case EnemyState.Detect:
                case EnemyState.Chase:
                    DoChase();
                    break;

                case EnemyState.Attack:
                    DoAttack();
                    break;
            }
        }

        protected virtual void DoPatrol()
        {
            float leftBound = SpawnPosition.x - patrolRange;
            float rightBound = SpawnPosition.x + patrolRange;

            if (transform.position.x <= leftBound) FacingDir = 1;
            else if (transform.position.x >= rightBound) FacingDir = -1;

            ApplyHorizontalMove(FacingDir * patrolSpeed);
        }

        protected virtual void DoChase()
        {
            Vector3 targetPos = (PlayerTransform != null && CanCurrentlySeePlayer())
                ? PlayerTransform.position
                : (HasInvestigateTarget ? LastKnownPlayerPos : transform.position);

            float dx = targetPos.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.25f)
            {
                FacingDir = dx > 0f ? 1 : -1;
                ApplyHorizontalMove(FacingDir * chaseSpeed);
            }
            else
            {
                Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
                if (!CanCurrentlySeePlayer())
                {
                    HasInvestigateTarget = false;
                }
            }
        }

        protected virtual void DoAttack()
        {
            Rb.linearVelocity = new Vector2(0f, Rb.linearVelocity.y);
            if (PlayerTransform != null)
            {
                FacingDir = PlayerTransform.position.x >= transform.position.x ? 1 : -1;
                UpdateVisualFacing();
            }

            if (AttackTimer <= 0f)
            {
                AttackTimer = attackCooldown;
                _proceduralAnimator?.TriggerClawSwipe();
                AudioManager.Instance?.PlayZombieAttack();
                if (PlayerTransform != null &&
                    Vector2.Distance(transform.position, PlayerTransform.position) <= attackRange + 0.35f &&
                    (PlayerStealthComp == null || !PlayerStealthComp.IsHiding || PlayerStealthComp.WasSpottedEntering))
                {
                    PlayerHealthComp?.TakeDamage(attackDamage);
                }
            }
        }

        protected void ApplyHorizontalMove(float vx)
        {
            Rb.linearVelocity = new Vector2(vx, Rb.linearVelocity.y);
            UpdateVisualFacing();
        }

        protected void UpdateVisualFacing()
        {
            if (visualTransform != null && visualTransform != transform)
            {
                Vector3 s = visualTransform.localScale;
                s.x = Mathf.Abs(s.x) * (FacingDir >= 0 ? 1f : -1f);
                visualTransform.localScale = s;
            }
            else if (spriteRenderer != null)
            {
                spriteRenderer.flipX = FacingDir < 0;
            }
        }

        public virtual bool CanCurrentlySeePlayer()
        {
            if (PlayerTransform == null || (PlayerHealthComp != null && PlayerHealthComp.IsDead)) return false;

            if (PlayerStealthComp != null && PlayerStealthComp.IsHiding && !PlayerStealthComp.WasSpottedEntering)
            {
                return false;
            }

            Vector2 toPlayer = PlayerTransform.position - transform.position;
            float dist = toPlayer.magnitude;

            if (dist <= proximityDetectRange)
            {
                return HasLineOfSight(PlayerTransform.position);
            }

            if (dist <= visionRange)
            {
                bool inFront = (FacingDir > 0 && toPlayer.x >= -0.5f) || (FacingDir < 0 && toPlayer.x <= 0.5f);
                if (inFront)
                {
                    return HasLineOfSight(PlayerTransform.position);
                }
            }

            return false;
        }

        private bool IsAlertedByFlashlight()
        {
            if (PlayerTransform == null || PlayerCombatComp == null || !PlayerCombatComp.IsFlashlightOn) return false;
            if (PlayerStealthComp != null && PlayerStealthComp.IsHiding) return false;

            Vector2 fromPlayer = transform.position - PlayerTransform.position;
            float dist = fromPlayer.magnitude;
            if (dist > flashlightDetectRange) return false;

            float dot = Vector2.Dot(fromPlayer.normalized, PlayerCombatComp.AimDirection.normalized);
            if (dot > 0.72f && HasLineOfSight(PlayerTransform.position))
            {
                return true;
            }

            return false;
        }

        private bool HasLineOfSight(Vector3 targetPos)
        {
            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.3f;
            Vector2 target = (Vector2)targetPos + Vector2.up * 0.3f;
            if (obstacleLayer.value == 0) return true;

            RaycastHit2D hit = Physics2D.Linecast(origin, target, obstacleLayer);
            return hit.collider == null;
        }

        public void OnHearNoise(Vector3 noiseOrigin, float radius)
        {
            if (IsDead) return;
            if (Vector2.Distance(transform.position, noiseOrigin) <= radius)
            {
                LastKnownPlayerPos = noiseOrigin;
                HasInvestigateTarget = true;
                LoseTargetTimer = loseTargetTime;
                if (CurrentState == EnemyState.Idle || CurrentState == EnemyState.Patrol)
                {
                    CurrentState = EnemyState.Detect;
                }
            }
        }

        public virtual void TakeDamage(float rawDamage, bool isHeadshot, Vector2 hitDir, Vector2 hitPoint)
        {
            if (IsDead) return;

            _lastHitDir = hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : Vector2.right;
            float effectiveDamage = isHeadshot ? rawDamage : rawDamage * bodyDamageMultiplier;
            CurrentHealth -= effectiveDamage;

            LastKnownPlayerPos = PlayerTransform != null ? PlayerTransform.position : transform.position - (Vector3)hitDir;
            HasInvestigateTarget = true;
            LoseTargetTimer = loseTargetTime;

            Rb.linearVelocity = new Vector2(Mathf.Sign(_lastHitDir.x) * 2.5f, Rb.linearVelocity.y);
            _hurtTimer = 0.14f;
            CurrentState = EnemyState.Hurt;
            AudioManager.Instance?.PlayZombieHurt();

            StartCoroutine(HitFlashRoutine(isHeadshot));

            if (CurrentHealth <= 0f)
            {
                Die();
            }
        }

        protected virtual void Die()
        {
            CurrentState = EnemyState.Dead;
            AudioManager.Instance?.PlayZombieDeath();
            float knockDir = Mathf.Abs(_lastHitDir.x) > 0.05f ? Mathf.Sign(_lastHitDir.x) : -FacingDir;
            Rb.linearVelocity = new Vector2(knockDir * 2.8f, 1.4f);

            Collider2D[] cols = GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < cols.Length; i++)
            {
                // Keep main non-trigger body collider slightly disabled from blocking player, disable hitboxes
                cols[i].enabled = false;
            }
            Rb.gravityScale = 0f;

            GameManager.Instance?.RegisterDefeatedEnemy(enemyId);
            SpawnLootDrop();
            StartCoroutine(DeathCollapseRoutine(knockDir));
        }

        private void SpawnLootDrop()
        {
            string dropId = $"Drop_{enemyId}";
            if (GameManager.Instance != null && GameManager.Instance.IsItemCollected(dropId)) return;

            int pistolAmmo = bonusPistolAmmoDrop > 0 ? bonusPistolAmmoDrop : (Random.value < 0.45f ? 4 : 0);
            int rifleAmmo = bonusRifleAmmoDrop;
            int medkits = bonusMedkitDrop;

            if (scrapDropAmount <= 0 && pistolAmmo <= 0 && rifleAmmo <= 0 && medkits <= 0) return;

            GameObject dropGo = new GameObject($"LootDrop_{enemyId}");
            dropGo.transform.position = transform.position + new Vector3(0f, -0.1f, 0f);
            CorpseLootDrop drop = dropGo.AddComponent<CorpseLootDrop>();
            Material mat = spriteRenderer != null ? spriteRenderer.sharedMaterial : null;
            drop.Initialize(dropId, scrapDropAmount, pistolAmmo, rifleAmmo, medkits, lootDropSprite, mat);
        }

        private IEnumerator HitFlashRoutine(bool isHeadshot)
        {
            if (_allRenderers != null && _allRenderers.Length > 0)
            {
                Color flashCol = isHeadshot ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(1f, 0.35f, 0.35f, 1f);
                for (int i = 0; i < _allRenderers.Length; i++)
                {
                    if (_allRenderers[i] != null) _allRenderers[i].color = flashCol;
                }
                yield return new WaitForSeconds(0.1f);
                if (!IsDead)
                {
                    for (int i = 0; i < _allRenderers.Length; i++)
                    {
                        if (_allRenderers[i] != null) _allRenderers[i].color = _originalColors[i];
                    }
                }
            }
        }

        private IEnumerator DeathCollapseRoutine(float fallDirectionSign)
        {
            Transform targetVisual = visualTransform != null ? visualTransform : transform;
            Vector3 startLocalPos = targetVisual.localPosition;
            Quaternion startRot = targetVisual.localRotation;

            // Compensate for visual localScale.x flip so zombie always falls away from shot direction
            float scaleSign = targetVisual != transform ? Mathf.Sign(targetVisual.localScale.x) : 1f;
            float staggerAngle = (fallDirectionSign > 0f ? -18f : 18f) * scaleSign;
            float finalAngle = (fallDirectionSign > 0f ? -88f : 88f) * scaleSign;

            Quaternion staggerRot = Quaternion.Euler(0f, 0f, staggerAngle);
            Quaternion endRot = Quaternion.Euler(0f, 0f, finalAngle);
            Vector3 staggerPos = new Vector3(startLocalPos.x + fallDirectionSign * 0.08f * scaleSign, startLocalPos.y - 0.12f, startLocalPos.z);
            Vector3 groundLocalPos = new Vector3(startLocalPos.x + fallDirectionSign * 0.30f * scaleSign, -0.54f, startLocalPos.z);

            // Stage 1: Stagger backward & knees buckle (0.28s)
            float stage1Time = 0.28f;
            float e1 = 0f;
            while (e1 < stage1Time)
            {
                e1 += Time.deltaTime;
                float t = Mathf.Clamp01(e1 / stage1Time);
                float ease = 1f - Mathf.Pow(1f - t, 2f);

                Rb.linearVelocity = Vector2.Lerp(Rb.linearVelocity, Vector2.zero, Time.deltaTime * 6f);
                targetVisual.localRotation = Quaternion.Slerp(startRot, staggerRot, ease);
                targetVisual.localPosition = Vector3.Lerp(startLocalPos, staggerPos, ease);
                yield return null;
            }

            // Stage 2: Heavy accelerating collapse to floor (0.46s)
            float stage2Time = 0.46f;
            float e2 = 0f;
            while (e2 < stage2Time)
            {
                e2 += Time.deltaTime;
                float t = Mathf.Clamp01(e2 / stage2Time);
                float gravityCurve = t * t;

                targetVisual.localRotation = Quaternion.Slerp(staggerRot, endRot, gravityCurve);
                targetVisual.localPosition = Vector3.Lerp(staggerPos, groundLocalPos, gravityCurve);

                if (_allRenderers != null)
                {
                    for (int i = 0; i < _allRenderers.Length; i++)
                    {
                        if (_allRenderers[i] != null)
                        {
                            _allRenderers[i].color = Color.Lerp(_originalColors[i], new Color(0.55f, 0.48f, 0.48f, 0.95f), t);
                        }
                    }
                }
                yield return null;
            }

            // Stage 3: Impact settle bounce (0.14s)
            float stage3Time = 0.14f;
            float e3 = 0f;
            while (e3 < stage3Time)
            {
                e3 += Time.deltaTime;
                float t = Mathf.Clamp01(e3 / stage3Time);
                float bounce = Mathf.Sin(t * Mathf.PI) * 5f * scaleSign * (fallDirectionSign > 0f ? 1f : -1f);
                targetVisual.localRotation = Quaternion.Euler(0f, 0f, finalAngle + bounce);
                yield return null;
            }

            Rb.linearVelocity = Vector2.zero;
            Rb.simulated = false;
            targetVisual.localRotation = endRot;
            targetVisual.localPosition = groundLocalPos;

            yield return new WaitForSeconds(2.5f);

            float fadeTime = 0.8f;
            float ft = 0f;
            while (ft < fadeTime)
            {
                ft += Time.deltaTime;
                float alpha = Mathf.Lerp(0.95f, 0f, ft / fadeTime);
                if (_allRenderers != null)
                {
                    for (int i = 0; i < _allRenderers.Length; i++)
                    {
                        if (_allRenderers[i] != null)
                        {
                            Color c = _allRenderers[i].color;
                            _allRenderers[i].color = new Color(c.r, c.g, c.b, alpha);
                        }
                    }
                }
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
