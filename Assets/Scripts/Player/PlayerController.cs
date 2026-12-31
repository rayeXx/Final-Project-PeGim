using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineBreach
{
    /// <summary>
    /// 2D side-scrolling tactical movement controller for Arya with smooth acceleration and Coyote Time (PRD 6.1).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement (Tactical Survival Pace)")]
        [SerializeField] private float moveSpeed = 3.1f;
        [SerializeField] private float groundAcceleration = 26f;
        [SerializeField] private float groundDeceleration = 34f;
        [SerializeField] private float airAcceleration = 16f;
        [SerializeField] private float jumpForce = 11.8f;

        [Header("Coyote Time & Ground Check")]
        [SerializeField] private float coyoteTimeDuration = 0.15f;
        [SerializeField] private float jumpBufferDuration = 0.12f;
        [SerializeField] private Transform groundCheckPoint;
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.42f, 0.16f);
        [SerializeField] private LayerMask groundLayer = ~0;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer bodyRenderer;

        public bool IsGrounded { get; private set; }
        public bool WasGroundedLastFrame { get; private set; }
        public bool JustLanded => IsGrounded && !WasGroundedLastFrame;

        public bool fallThrough;
        public bool IsMoving => Mathf.Abs(_rb.linearVelocity.x) > 0.1f;
        public float HorizontalVelocity => _rb != null ? _rb.linearVelocity.x : 0f;
        public float VerticalVelocity => _rb != null ? _rb.linearVelocity.y : 0f;
        public float MoveSpeed => moveSpeed;
        public int FacingDirection { get; private set; } = 1;

        private Rigidbody2D _rb;
        private PlayerHealth _health;
        private PlayerStealth _stealth;
        private PlayerAnimator _animator;

        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _moveInput;
        private bool _cutsceneWalkActive;
        private float _cutsceneWalkInput;

        public void SetCutsceneMove(bool active, float inputX)
        {
            _cutsceneWalkActive = active;
            _cutsceneWalkInput = Mathf.Clamp(inputX, -1f, 1f);
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _health = GetComponent<PlayerHealth>();
            _stealth = GetComponent<PlayerStealth>();
            _animator = GetComponent<PlayerAnimator>();
            if (bodyRenderer == null) bodyRenderer = GetComponent<SpriteRenderer>();

            int playerLayer = LayerMask.NameToLayer("Player");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int excludeMask = 0;
            if (playerLayer >= 0) excludeMask |= 1 << playerLayer;
            if (enemyLayer >= 0) excludeMask |= 1 << enemyLayer;
            groundLayer = ~excludeMask;
        }

        private void Update()
        {
            WasGroundedLastFrame = IsGrounded;

            if (Keyboard.current.downArrowKey.isPressed)
            {
                fallThrough = true;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                _moveInput = 0f;
                fallThrough = false;
                return;
            }

            if ((_health != null && (_health.IsDead || _health.IsHealing)) ||
                (_stealth != null && _stealth.IsHiding))
            {
                _moveInput = 0f;
                fallThrough = false;
                return;
            }

            if (_cutsceneWalkActive)
            {
                _moveInput = _cutsceneWalkInput;
                fallThrough = false;
                CheckGround();
                if (Mathf.Abs(_moveInput) > 0.01f)
                {
                    FacingDirection = _moveInput > 0f ? 1 : -1;
                }
                return;
            }

            fallThrough = Keyboard.current != null &&
                  (Keyboard.current.downArrowKey.isPressed || Keyboard.current.sKey.isPressed);

            float input = 0f;
            if (KeyBindingManager.IsPressed(GameAction.MoveLeft)) input -= 1f;
            if (KeyBindingManager.IsPressed(GameAction.MoveRight)) input += 1f;
            _moveInput = input;

            CheckGround();

            if (IsGrounded)
                _coyoteTimer = coyoteTimeDuration;
            else
                _coyoteTimer -= Time.deltaTime;

            if (KeyBindingManager.WasPressedThisFrame(GameAction.Jump))
                _jumpBufferTimer = jumpBufferDuration;
            else
                _jumpBufferTimer -= Time.deltaTime;

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
                _coyoteTimer = 0f;
                _jumpBufferTimer = 0f;
                AudioManager.Instance?.PlayJump();
            }

            if (JustLanded && _rb.linearVelocity.y <= 0.5f)
            {
                AudioManager.Instance?.PlayLand();
            }

            // Variable jump height when releasing Jump early
            if (KeyBindingManager.WasReleasedThisFrame(GameAction.Jump) && _rb.linearVelocity.y > 0f)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * 0.55f);
            }
        }

        private void FixedUpdate()
        {
            if (_health != null && (_health.IsDead || _health.IsHealing))
            {
                float stoppedX = Mathf.MoveTowards(_rb.linearVelocity.x, 0f, groundDeceleration * Time.fixedDeltaTime);
                _rb.linearVelocity = new Vector2(stoppedX, _rb.linearVelocity.y);
                return;
            }

            if (_stealth != null && _stealth.IsHiding)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            float targetVx = _moveInput * moveSpeed;
            float rate = IsGrounded
                ? (Mathf.Abs(targetVx) > 0.01f ? groundAcceleration : groundDeceleration)
                : airAcceleration;

            float nextVx = Mathf.MoveTowards(_rb.linearVelocity.x, targetVx, rate * Time.fixedDeltaTime);
            _rb.linearVelocity = new Vector2(nextVx, _rb.linearVelocity.y);
        }

        public void SetFacingDirection(int dir)
        {
            if (dir == 0) return;
            FacingDirection = dir > 0 ? 1 : -1;
            if (_animator == null && bodyRenderer != null)
            {
                bodyRenderer.flipX = FacingDirection < 0;
            }
        }

        public void TeleportTo(Vector3 worldPos)
        {
            transform.position = worldPos;
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }

        private void CheckGround()
        {
            Vector2 checkPos = groundCheckPoint != null
                ? (Vector2)groundCheckPoint.position
                : (Vector2)transform.position + new Vector2(0f, -0.78f);

            Collider2D[] hits = Physics2D.OverlapBoxAll(checkPos, groundCheckSize, 0f, groundLayer);
            IsGrounded = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null &&
                    !hits[i].isTrigger &&
                    hits[i].gameObject != gameObject &&
                    !hits[i].transform.IsChildOf(transform))
                {
                    IsGrounded = true;
                    break;
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            Vector2 checkPos = groundCheckPoint != null
                ? (Vector2)groundCheckPoint.position
                : (Vector2)transform.position + new Vector2(0f, -0.78f);
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(checkPos, groundCheckSize);
        }
    }
}
