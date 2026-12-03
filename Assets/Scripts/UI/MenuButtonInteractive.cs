using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuarantineBreach
{
    public class MenuButtonInteractive : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [Header("UI References")]
        [SerializeField] private Button targetButton;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image borderImage;
        [SerializeField] private Text labelText;
        [SerializeField] private RectTransform labelRect;
        [SerializeField] private Image accentIcon;
        [SerializeField] private RectTransform knifePointer;

        [Header("Colors & Motion")]
        [SerializeField] private Color normalFill = new Color(0.11f, 0.13f, 0.14f, 0.84f);
        [SerializeField] private Color hoverFill = new Color(0.36f, 0.08f, 0.09f, 0.94f);
        [SerializeField] private Color disabledFill = new Color(0.08f, 0.09f, 0.10f, 0.50f);
        [SerializeField] private Color normalBorder = new Color(0.24f, 0.27f, 0.28f, 0.65f);
        [SerializeField] private Color hoverBorder = new Color(0.76f, 0.22f, 0.21f, 1f);
        [SerializeField] private Color normalTextColor = new Color(0.84f, 0.85f, 0.84f, 1f);
        [SerializeField] private Color hoverTextColor = new Color(0.98f, 0.96f, 0.95f, 1f);
        [SerializeField] private Color disabledTextColor = new Color(0.45f, 0.47f, 0.48f, 0.72f);
        [SerializeField] private float hoverSlideX = 10f;
        [SerializeField] private float transitionSpeed = 16f;
        [SerializeField] private float knifePointerXOffset = -12f;
        [SerializeField] private bool isDefaultFocused;

        private static MenuButtonInteractive s_currentFocused;

        private RectTransform _selfRect;
        private Vector2 _baseLabelAnchoredPos;
        private bool _basePosCaptured;
        private float _blend;

        public void Configure(
            Button btn,
            Image bg,
            Image border,
            Text txt,
            RectTransform lblRect,
            Image icon,
            RectTransform knife,
            bool defaultFocus = false)
        {
            targetButton = btn;
            backgroundImage = bg;
            borderImage = border;
            labelText = txt;
            labelRect = lblRect;
            accentIcon = icon;
            knifePointer = knife;
            isDefaultFocused = defaultFocus;
        }

        private void Awake()
        {
            _selfRect = GetComponent<RectTransform>();
            if (targetButton == null) targetButton = GetComponent<Button>();
            if (backgroundImage == null) backgroundImage = GetComponent<Image>();
            if (labelRect != null)
            {
                _baseLabelAnchoredPos = labelRect.anchoredPosition;
                _basePosCaptured = true;
            }
        }

        private void Start()
        {
            if (isDefaultFocused && (s_currentFocused == null || !s_currentFocused.gameObject.activeInHierarchy))
            {
                SetFocused(false);
                _blend = 1f;
                ApplyVisuals(1f);
                SnapKnifeImmediate();
            }
            else
            {
                ApplyVisuals(0f);
            }
        }

        private void OnEnable()
        {
            if (labelRect != null && !_basePosCaptured)
            {
                _baseLabelAnchoredPos = labelRect.anchoredPosition;
                _basePosCaptured = true;
            }
        }

        private void Update()
        {
            bool interactable = targetButton == null || targetButton.interactable;
            bool isFocused = interactable && s_currentFocused == this;

            float targetBlend = isFocused ? 1f : 0f;
            _blend = Mathf.MoveTowards(_blend, targetBlend, transitionSpeed * Time.unscaledDeltaTime);

            ApplyVisuals(_blend);

            if (isFocused && knifePointer != null && _selfRect != null)
            {
                Vector3 worldLeft = _selfRect.TransformPoint(new Vector3(_selfRect.rect.xMin, _selfRect.rect.center.y, 0f));
                Vector3 localInKnifeParent = knifePointer.parent != null
                    ? knifePointer.parent.InverseTransformPoint(worldLeft)
                    : worldLeft;

                float bob = Mathf.Sin(Time.unscaledTime * 5.2f) * 2.5f * _blend;
                Vector3 targetLocal = new Vector3(
                    localInKnifeParent.x + knifePointerXOffset + bob,
                    localInKnifeParent.y,
                    knifePointer.localPosition.z);

                knifePointer.localPosition = Vector3.Lerp(
                    knifePointer.localPosition,
                    targetLocal,
                    1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            SetFocused(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            // Keep focus until another interactable button is hovered/selected for arcade menu feel
        }

        public void OnSelect(BaseEventData eventData)
        {
            SetFocused(true);
        }

        public void OnDeselect(BaseEventData eventData)
        {
        }

        private void SetFocused(bool playSfx)
        {
            if (targetButton != null && !targetButton.interactable) return;
            if (s_currentFocused == this) return;

            s_currentFocused = this;
            if (playSfx && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayUIHover();
            }
        }

        private void SnapKnifeImmediate()
        {
            if (knifePointer == null || _selfRect == null) return;
            Vector3 worldLeft = _selfRect.TransformPoint(new Vector3(_selfRect.rect.xMin, _selfRect.rect.center.y, 0f));
            Vector3 localInKnifeParent = knifePointer.parent != null
                ? knifePointer.parent.InverseTransformPoint(worldLeft)
                : worldLeft;
            knifePointer.localPosition = new Vector3(
                localInKnifeParent.x + knifePointerXOffset,
                localInKnifeParent.y,
                knifePointer.localPosition.z);
        }

        private void ApplyVisuals(float t)
        {
            bool interactable = targetButton == null || targetButton.interactable;

            if (backgroundImage != null)
            {
                backgroundImage.color = interactable
                    ? Color.Lerp(normalFill, hoverFill, t)
                    : disabledFill;
            }

            if (borderImage != null)
            {
                borderImage.color = interactable
                    ? Color.Lerp(normalBorder, hoverBorder, t)
                    : new Color(normalBorder.r, normalBorder.g, normalBorder.b, 0.25f);
            }

            if (labelText != null)
            {
                labelText.color = interactable
                    ? Color.Lerp(normalTextColor, hoverTextColor, t)
                    : disabledTextColor;
            }

            if (labelRect != null && _basePosCaptured)
            {
                labelRect.anchoredPosition = _baseLabelAnchoredPos + new Vector2(hoverSlideX * t, 0f);
            }

            if (accentIcon != null)
            {
                Color iconCol = Color.Lerp(new Color(0.80f, 0.78f, 0.76f, 0.78f), new Color(1f, 0.92f, 0.82f, 1f), t);
                accentIcon.color = interactable ? iconCol : new Color(0.4f, 0.4f, 0.4f, 0.35f);
                accentIcon.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, t);
            }
        }
    }
}
