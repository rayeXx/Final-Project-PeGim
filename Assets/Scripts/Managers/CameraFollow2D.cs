using UnityEngine;
using UnityEngine.InputSystem;

namespace QuarantineBreach
{
    /// <summary>
    /// Smooth 2D side-scrolling camera with mouse look-ahead and trauma-based screen shake (PRD 16.4).
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        public static CameraFollow2D Instance { get; private set; }

        [Header("Follow Settings")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 1.2f, -10f);
        [SerializeField] private float smoothTime = 0.14f;

        [Header("Mouse Look-Ahead")]
        [SerializeField] private float maxLookAheadX = 1.6f;
        [SerializeField] private float maxLookAheadY = 0.7f;

        [Header("Camera Bounds (Optional)")]
        [SerializeField] private bool useBounds = false;
        [SerializeField] private Vector2 minBounds = new Vector2(-50f, -10f);
        [SerializeField] private Vector2 maxBounds = new Vector2(150f, 30f);

        private Vector3 _velocity;
        private float _shakeTrauma;
        private Camera _cam;

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        public void Shake(float intensity)
        {
            _shakeTrauma = Mathf.Clamp01(_shakeTrauma + intensity);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) target = player.transform;
                else return;
            }

            Vector3 lookOffset = Vector3.zero;
            if (_cam != null && Mouse.current != null)
            {
                Vector2 mousePos = Mouse.current.position.ReadValue();
                Vector2 normalized = new Vector2(
                    Mathf.Clamp((mousePos.x / Mathf.Max(1, Screen.width)) * 2f - 1f, -1f, 1f),
                    Mathf.Clamp((mousePos.y / Mathf.Max(1, Screen.height)) * 2f - 1f, -1f, 1f)
                );
                lookOffset = new Vector3(normalized.x * maxLookAheadX, normalized.y * maxLookAheadY, 0f);
            }

            Vector3 desired = target.position + offset + lookOffset;
            desired.z = offset.z;

            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);

            if (useBounds)
            {
                smoothed.x = Mathf.Clamp(smoothed.x, minBounds.x, maxBounds.x);
                smoothed.y = Mathf.Clamp(smoothed.y, minBounds.y, maxBounds.y);
            }

            if (_shakeTrauma > 0.001f)
            {
                float shake = _shakeTrauma * _shakeTrauma * 0.45f;
                smoothed += new Vector3(Random.Range(-shake, shake), Random.Range(-shake, shake), 0f);
                _shakeTrauma = Mathf.Max(0f, _shakeTrauma - Time.unscaledDeltaTime * 2.4f);
            }

            transform.position = smoothed;
        }
    }
}
