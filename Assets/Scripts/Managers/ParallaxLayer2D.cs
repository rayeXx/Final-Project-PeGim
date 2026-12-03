using UnityEngine;

namespace QuarantineBreach
{
    /// <summary>
    /// Multi-layer 2D parallax controller with seamless horizontal wrap-around tiling across infinite scroll distances.
    /// Executes after CameraFollow2D so layers never jitter by 1 frame.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class ParallaxLayer2D : MonoBehaviour
    {
        [SerializeField] private Transform camTransform;
        [SerializeField] private Vector2 parallaxFactor = new Vector2(0.5f, 0.2f);
        [SerializeField] private float tileWidth = 20f;
        [SerializeField] private bool infiniteHorizontal = true;

        private Vector3 _startCamPos;
        private Vector3 _baseOrigin;
        private bool _initialized;

        public void Configure(Transform cam, Vector2 factor, float width, bool infinite = true)
        {
            camTransform = cam;
            parallaxFactor = factor;
            tileWidth = width;
            infiniteHorizontal = infinite;
        }

        private void Start()
        {
            if (camTransform == null && Camera.main != null)
            {
                camTransform = Camera.main.transform;
            }

            if (camTransform != null)
            {
                _startCamPos = camTransform.position;
                _baseOrigin = transform.position;
                _initialized = true;
            }
        }

        private void LateUpdate()
        {
            if (!_initialized)
            {
                if (camTransform == null && Camera.main != null) camTransform = Camera.main.transform;
                if (camTransform == null) return;
                _startCamPos = camTransform.position;
                _baseOrigin = transform.position;
                _initialized = true;
            }

            Vector3 camPos = camTransform.position;
            float posX = _baseOrigin.x + (camPos.x - _startCamPos.x) * parallaxFactor.x;
            float posY = _baseOrigin.y + (camPos.y - _startCamPos.y) * parallaxFactor.y;

            if (infiniteHorizontal && tileWidth > 0.01f)
            {
                float offsetFromCam = camPos.x - posX;
                if (Mathf.Abs(offsetFromCam) > tileWidth * 0.5f)
                {
                    float shift = Mathf.Round(offsetFromCam / tileWidth) * tileWidth;
                    _baseOrigin.x += shift;
                    posX += shift;
                }
            }

            transform.position = new Vector3(posX, posY, transform.position.z);
        }
    }
}
