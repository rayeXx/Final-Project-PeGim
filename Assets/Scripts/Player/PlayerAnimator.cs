using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Smooth procedural 2D animation for Arya: head tracking crosshair, synchronized leg stride, footsteps, Medkit crouch, and landing squash.
    /// </summary>
    public class PlayerAnimator : MonoBehaviour
    {
        [Header("Rig References")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform bodyFlipRoot;
        [SerializeField] private Transform torsoTransform;
        [SerializeField] private SpriteRenderer torsoRenderer;
        [SerializeField] private Transform headPivot;
        [SerializeField] private SpriteRenderer headRenderer;
        [SerializeField] private Transform legFrontPivot;
        [SerializeField] private SpriteRenderer legFrontRenderer;
        [SerializeField] private Transform legBackPivot;
        [SerializeField] private SpriteRenderer legBackRenderer;

        [Header("Walk Cycle Tuning")]
        [SerializeField] private float walkCycleMultiplier = 2.8f;
        [SerializeField] private float maxLegSwingAngle = 28f;
        [SerializeField] private float legLiftHeight = 0.04f;
        [SerializeField] private float torsoWalkBob = 0.03f;
        [SerializeField] private float torsoIdleBob = 0.012f;
        [SerializeField] private float moveLeanAngle = 5f;

        private PlayerController _controller;
        private PlayerHealth _health;
        private PlayerStealth _stealth;
        private PlayerCombat _combat;

        private float _walkPhase;
        private float _prevSinSign;
        private float _walkWeight;
        private float _healWeight;
        private Vector3 _torsoBasePos;
        private Vector3 _frontLegBasePos;
        private Vector3 _backLegBasePos;
        private Vector3 _visualBaseScale = Vector3.one;
        private float _squashTimer;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _health = GetComponent<PlayerHealth>();
            _stealth = GetComponent<PlayerStealth>();
            _combat = GetComponent<PlayerCombat>();

            if (torsoTransform != null) _torsoBasePos = torsoTransform.localPosition;
            if (legFrontPivot != null) _frontLegBasePos = legFrontPivot.localPosition;
            if (legBackPivot != null) _backLegBasePos = legBackPivot.localPosition;
            if (visualRoot != null) _visualBaseScale = visualRoot.localScale;
        }

        public void BindRig(
            Transform root,
            Transform flipRoot,
            Transform torso,
            SpriteRenderer torsoSr,
            Transform head,
            SpriteRenderer headSr,
            Transform frontLeg,
            SpriteRenderer frontLegSr,
            Transform backLeg,
            SpriteRenderer backLegSr)
        {
            visualRoot = root;
            bodyFlipRoot = flipRoot;
            torsoTransform = torso;
            torsoRenderer = torsoSr;
            headPivot = head;
            headRenderer = headSr;
            legFrontPivot = frontLeg;
            legFrontRenderer = frontLegSr;
            legBackPivot = backLeg;
            legBackRenderer = backLegSr;

            if (torsoTransform != null) _torsoBasePos = torsoTransform.localPosition;
            if (legFrontPivot != null) _frontLegBasePos = legFrontPivot.localPosition;
            if (legBackPivot != null) _backLegBasePos = legBackPivot.localPosition;
            if (visualRoot != null) _visualBaseScale = visualRoot.localScale;
        }

        private void LateUpdate()
        {
            if (_controller == null) return;

            int faceDir = _controller.FacingDirection >= 0 ? 1 : -1;

            if (bodyFlipRoot != null)
            {
                bodyFlipRoot.localScale = new Vector3(faceDir, 1f, 1f);
            }
            else
            {
                bool flipLeft = faceDir < 0;
                if (torsoRenderer != null) torsoRenderer.flipX = flipLeft;
                if (headRenderer != null) headRenderer.flipX = flipLeft;
                if (legFrontRenderer != null) legFrontRenderer.flipX = flipLeft;
                if (legBackRenderer != null) legBackRenderer.flipX = flipLeft;
            }

            if (_health != null && _health.IsDead)
            {
                if (visualRoot != null)
                {
                    visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.Euler(0f, 0f, faceDir < 0 ? 85f : -85f), Time.deltaTime * 10f);
                }
                return;
            }

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.identity, Time.deltaTime * 12f);
            }

            if (_controller.JustLanded)
            {
                _squashTimer = 0.16f;
            }

            bool isHealing = _health != null && _health.IsHealing;
            _healWeight = Mathf.MoveTowards(_healWeight, isHealing ? 1f : 0f, Time.deltaTime * 7f);

            if (visualRoot != null)
            {
                Vector3 targetScale = _visualBaseScale;
                if (_squashTimer > 0f)
                {
                    _squashTimer -= Time.deltaTime;
                    targetScale = new Vector3(_visualBaseScale.x * 1.06f, _visualBaseScale.y * 0.92f, _visualBaseScale.z);
                }
                else if (!_controller.IsGrounded && _controller.VerticalVelocity > 1f)
                {
                    targetScale = new Vector3(_visualBaseScale.x * 0.97f, _visualBaseScale.y * 1.04f, _visualBaseScale.z);
                }
                visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, targetScale, Time.deltaTime * 16f);
            }

            float vx = _controller.HorizontalVelocity;
            float speedRatio = Mathf.Clamp01(Mathf.Abs(vx) / Mathf.Max(0.1f, _controller.MoveSpeed));
            bool walkingOnGround = _controller.IsGrounded && Mathf.Abs(vx) > 0.08f && !isHealing && (_stealth == null || !_stealth.IsHiding);

            _walkWeight = Mathf.MoveTowards(_walkWeight, walkingOnGround ? speedRatio : 0f, Time.deltaTime * 9f);

            if (walkingOnGround)
            {
                float directionalSpeed = vx * faceDir;
                _walkPhase += directionalSpeed * walkCycleMultiplier * Time.deltaTime;

                float curSign = Mathf.Sin(_walkPhase);
                if (_prevSinSign * curSign <= 0f && Mathf.Abs(curSign) < 0.5f)
                {
                    AudioManager.Instance?.PlayFootstep();
                }
                _prevSinSign = curSign;
            }
            else if (_walkWeight <= 0.01f)
            {
                _walkPhase = 0f;
                _prevSinSign = 0f;
            }

            float idleBreath = Mathf.Sin(Time.time * 2.4f) * torsoIdleBob;
            float walkBounce = Mathf.Abs(Mathf.Sin(_walkPhase)) * torsoWalkBob * _walkWeight;
            float healDipY = (-0.065f + Mathf.Sin(Time.time * 8.5f) * 0.014f) * _healWeight;
            float healLean = (-11f + Mathf.Sin(Time.time * 8.5f) * 2.5f) * _healWeight;

            if (torsoTransform != null)
            {
                float forwardDir = Mathf.Sign(vx) * faceDir;
                float walkLean = walkingOnGround ? -forwardDir * moveLeanAngle * speedRatio : 0f;
                Vector3 targetTorsoPos = _torsoBasePos + new Vector3(0f, idleBreath + walkBounce + healDipY, 0f);
                torsoTransform.localPosition = Vector3.Lerp(torsoTransform.localPosition, targetTorsoPos, Time.deltaTime * 18f);
                torsoTransform.localRotation = Quaternion.Slerp(torsoTransform.localRotation, Quaternion.Euler(0f, 0f, walkLean + healLean), Time.deltaTime * 12f);
            }

            UpdateHeadLook(isHealing);
            UpdateLegs();
        }

        private void UpdateHeadLook(bool isHealing)
        {
            if (headPivot == null) return;

            float targetHeadPitch = 0f;
            if (isHealing)
            {
                targetHeadPitch = -22f + Mathf.Sin(Time.time * 8.5f) * 3f;
            }
            else if (_combat != null && _combat.IsReloading)
            {
                targetHeadPitch = -16f;
            }
            else if (_combat != null)
            {
                Vector2 aim = _combat.AimDirection;
                // Since bodyFlipRoot already mirrors X when facing left, positive Z rotates head UP toward crosshair
                float pitch = Mathf.Atan2(aim.y, Mathf.Max(0.05f, Mathf.Abs(aim.x))) * Mathf.Rad2Deg;
                targetHeadPitch = Mathf.Clamp(pitch, -32f, 38f);
            }

            headPivot.localRotation = Quaternion.Slerp(headPivot.localRotation, Quaternion.Euler(0f, 0f, targetHeadPitch), Time.deltaTime * 18f);
        }

        private void UpdateLegs()
        {
            if (legFrontPivot == null || legBackPivot == null) return;

            float frontAngle;
            float backAngle;
            float frontLift = 0f;
            float backLift = 0f;

            if (!_controller.IsGrounded)
            {
                float vy = Mathf.Clamp(_controller.VerticalVelocity / 10f, -1f, 1f);
                frontAngle = 18f + vy * 10f;
                backAngle = -16f - vy * 6f;
                frontLift = 0.035f;
            }
            else
            {
                float strideSin = Mathf.Sin(_walkPhase);
                float idleFront = Mathf.Lerp(4f, 14f, _healWeight);
                float idleBack = Mathf.Lerp(-4f, -14f, _healWeight);

                float walkFront = strideSin * maxLegSwingAngle;
                float walkBack = -strideSin * maxLegSwingAngle;

                frontAngle = Mathf.Lerp(idleFront, walkFront, _walkWeight);
                backAngle = Mathf.Lerp(idleBack, walkBack, _walkWeight);

                frontLift = Mathf.Max(0f, Mathf.Cos(_walkPhase)) * legLiftHeight * _walkWeight;
                backLift = Mathf.Max(0f, -Mathf.Cos(_walkPhase)) * legLiftHeight * _walkWeight;
            }

            float healKneeDrop = -0.025f * _healWeight;
            Vector3 frontTargetPos = _frontLegBasePos + new Vector3(0f, frontLift + healKneeDrop, 0f);
            Vector3 backTargetPos = _backLegBasePos + new Vector3(0f, backLift + healKneeDrop, 0f);

            legFrontPivot.localPosition = Vector3.Lerp(legFrontPivot.localPosition, frontTargetPos, Time.deltaTime * 20f);
            legBackPivot.localPosition = Vector3.Lerp(legBackPivot.localPosition, backTargetPos, Time.deltaTime * 20f);

            legFrontPivot.localRotation = Quaternion.Slerp(legFrontPivot.localRotation, Quaternion.Euler(0f, 0f, frontAngle), Time.deltaTime * 22f);
            legBackPivot.localRotation = Quaternion.Slerp(legBackPivot.localRotation, Quaternion.Euler(0f, 0f, backAngle), Time.deltaTime * 22f);
        }
    }
}
