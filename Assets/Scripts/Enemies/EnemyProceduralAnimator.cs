using System.Collections;
using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Smooth procedural leg stride, torso shamble, and raised-arm claw swipe animation for zombies.
    /// </summary>
    public class EnemyProceduralAnimator : MonoBehaviour
    {
        [SerializeField] private Transform visualTransform;
        [SerializeField] private Transform torsoTransform;
        [SerializeField] private Transform legFrontPivot;
        [SerializeField] private Transform legBackPivot;
        [SerializeField] private Transform attackArmPivot;

        [SerializeField] private float swayAngle = 5f;
        [SerializeField] private float bobHeight = 0.04f;
        [SerializeField] private float legCycleSpeed = 3.2f;
        [SerializeField] private float maxLegSwingAngle = 26f;

        private EnemyBase _enemy;
        private Rigidbody2D _rb;
        private Vector3 _torsoBasePos;
        private Vector3 _frontLegBasePos;
        private Vector3 _backLegBasePos;
        private Vector3 _armBasePos;
        private float _phase;
        private float _walkWeight;
        private float _attackSwipeTimer;
        private const float AttackSwipeDuration = 0.36f;

        private void Awake()
        {
            _enemy = GetComponent<EnemyBase>();
            _rb = GetComponent<Rigidbody2D>();
            if (visualTransform == null) visualTransform = transform;
            if (torsoTransform != null) _torsoBasePos = torsoTransform.localPosition;
            if (legFrontPivot != null) _frontLegBasePos = legFrontPivot.localPosition;
            if (legBackPivot != null) _backLegBasePos = legBackPivot.localPosition;
            if (attackArmPivot != null) _armBasePos = attackArmPivot.localPosition;
        }

        public void BindRig(Transform visualRoot, Transform torso, Transform frontLeg, Transform backLeg, Transform armPivot)
        {
            visualTransform = visualRoot;
            torsoTransform = torso;
            legFrontPivot = frontLeg;
            legBackPivot = backLeg;
            attackArmPivot = armPivot;

            if (torsoTransform != null) _torsoBasePos = torsoTransform.localPosition;
            if (legFrontPivot != null) _frontLegBasePos = legFrontPivot.localPosition;
            if (legBackPivot != null) _backLegBasePos = legBackPivot.localPosition;
            if (attackArmPivot != null) _armBasePos = attackArmPivot.localPosition;
        }

        public void TriggerClawSwipe()
        {
            _attackSwipeTimer = AttackSwipeDuration;
            StartCoroutine(SpawnClawArcRoutine());
        }

        private void LateUpdate()
        {
            if (_enemy == null || _enemy.IsDead || visualTransform == null) return;

            float vx = _rb != null ? Mathf.Abs(_rb.linearVelocity.x) : 0f;
            bool moving = vx > 0.1f;

            _walkWeight = Mathf.MoveTowards(_walkWeight, moving ? 1f : 0f, Time.deltaTime * 8f);

            if (moving)
            {
                _phase += vx * legCycleSpeed * Time.deltaTime;
            }
            else if (_walkWeight <= 0.01f)
            {
                _phase = 0f;
            }

            float strideSin = Mathf.Sin(_phase);
            float walkBob = Mathf.Abs(strideSin) * bobHeight * _walkWeight;
            float idleBreath = Mathf.Sin(Time.time * 2.1f) * 0.012f;

            float lungeX = 0f;
            float lungeLean = 0f;
            float armAngle = -14f + Mathf.Sin(Time.time * 2.5f) * 6f;

            if (moving)
            {
                armAngle = -6f + Mathf.Sin(_phase) * 14f;
            }

            if (_attackSwipeTimer > 0f)
            {
                _attackSwipeTimer -= Time.deltaTime;
                float norm = 1f - Mathf.Clamp01(_attackSwipeTimer / AttackSwipeDuration);

                if (norm < 0.35f)
                {
                    float w = norm / 0.35f;
                    armAngle = Mathf.Lerp(-8f, 64f, w);
                    lungeX = Mathf.Lerp(0f, -0.06f, w);
                    lungeLean = Mathf.Lerp(0f, 10f, w);
                }
                else if (norm < 0.72f)
                {
                    float s = (norm - 0.35f) / 0.37f;
                    float ease = 1f - Mathf.Pow(1f - s, 3f);
                    armAngle = Mathf.Lerp(64f, -58f, ease);
                    lungeX = Mathf.Lerp(-0.06f, 0.16f, ease);
                    lungeLean = Mathf.Lerp(10f, -14f, ease);
                }
                else
                {
                    float r = (norm - 0.72f) / 0.28f;
                    armAngle = Mathf.Lerp(-58f, -12f, r);
                    lungeX = Mathf.Lerp(0.16f, 0f, r);
                    lungeLean = Mathf.Lerp(-14f, 0f, r);
                }
            }

            if (torsoTransform != null)
            {
                float torsoLean = moving ? -swayAngle * (0.6f + 0.4f * Mathf.Sin(_phase * 2f)) : Mathf.Sin(Time.time * 1.8f) * 2f;
                Vector3 targetPos = _torsoBasePos + new Vector3(lungeX, idleBreath + walkBob, 0f);
                torsoTransform.localPosition = Vector3.Lerp(torsoTransform.localPosition, targetPos, Time.deltaTime * 18f);
                torsoTransform.localRotation = Quaternion.Slerp(torsoTransform.localRotation, Quaternion.Euler(0f, 0f, torsoLean + lungeLean), Time.deltaTime * 16f);
            }

            if (attackArmPivot != null)
            {
                attackArmPivot.localPosition = Vector3.Lerp(attackArmPivot.localPosition, _armBasePos + new Vector3(lungeX * 1.15f, idleBreath + walkBob, 0f), Time.deltaTime * 22f);
                attackArmPivot.localRotation = Quaternion.Slerp(attackArmPivot.localRotation, Quaternion.Euler(0f, 0f, armAngle), Time.deltaTime * 26f);
            }

            if (legFrontPivot != null && legBackPivot != null)
            {
                float frontAngle = Mathf.Lerp(4f, strideSin * maxLegSwingAngle, _walkWeight);
                float backAngle = Mathf.Lerp(-4f, -strideSin * maxLegSwingAngle, _walkWeight);

                float frontLift = Mathf.Max(0f, Mathf.Cos(_phase)) * 0.035f * _walkWeight;
                float backLift = Mathf.Max(0f, -Mathf.Cos(_phase)) * 0.035f * _walkWeight;

                legFrontPivot.localPosition = Vector3.Lerp(legFrontPivot.localPosition, _frontLegBasePos + new Vector3(0f, frontLift, 0f), Time.deltaTime * 18f);
                legBackPivot.localPosition = Vector3.Lerp(legBackPivot.localPosition, _backLegBasePos + new Vector3(0f, backLift, 0f), Time.deltaTime * 18f);

                legFrontPivot.localRotation = Quaternion.Slerp(legFrontPivot.localRotation, Quaternion.Euler(0f, 0f, frontAngle), Time.deltaTime * 20f);
                legBackPivot.localRotation = Quaternion.Slerp(legBackPivot.localRotation, Quaternion.Euler(0f, 0f, backAngle), Time.deltaTime * 20f);
            }
        }

        private IEnumerator SpawnClawArcRoutine()
        {
            yield return new WaitForSeconds(0.12f);
            if (_enemy == null || _enemy.IsDead) yield break;

            GameObject clawFx = new GameObject("ZombieClawArc");
            LineRenderer lr = clawFx.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.sortingOrder = 14;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startWidth = 0.08f;
            lr.endWidth = 0.02f;

            int segs = 8;
            lr.positionCount = segs;
            float facing = visualTransform != null && visualTransform.localScale.x < 0f ? -1f : 1f;
            Vector3 origin = transform.position + new Vector3(facing * 0.3f, 0.18f, 0f);

            for (int i = 0; i < segs; i++)
            {
                float t = i / (float)(segs - 1);
                float deg = Mathf.Lerp(65f, -55f, t);
                float rad = (facing > 0f ? deg : 180f - deg) * Mathf.Deg2Rad;
                lr.SetPosition(i, origin + new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f) * 0.65f);
            }

            float life = 0.16f;
            float elapsed = 0f;
            while (elapsed < life)
            {
                elapsed += Time.deltaTime;
                float a = Mathf.Lerp(0.85f, 0f, elapsed / life);
                lr.startColor = new Color(0.88f, 0.12f, 0.12f, a);
                lr.endColor = new Color(0.55f, 0.05f, 0.05f, a * 0.4f);
                yield return null;
            }
            Destroy(clawFx);
        }
    }
}
