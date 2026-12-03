using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace QuarantineBreach
{
    /// <summary>
    /// Interactive keybinding remapper UI used in both Main Menu Options and Pause Menu (supports Keyboard & Mouse).
    /// </summary>
    public class KeyBindingOptionsUI : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Text headerHintText;
        [SerializeField] private List<GameAction> boundActions = new List<GameAction>();
        [SerializeField] private List<Text> bindingValueTexts = new List<Text>();

        private bool _isListening;
        private int _listeningIndex = -1;
        private float _armDelayTimer;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            KeyBindingManager.OnBindingsChanged += RefreshLabels;
        }

        private void OnDisable()
        {
            KeyBindingManager.OnBindingsChanged -= RefreshLabels;
            _isListening = false;
            _listeningIndex = -1;
        }

        public void Bind(GameObject root, Text hint, List<GameAction> actions, List<Text> valueTexts)
        {
            panelRoot = root;
            headerHintText = hint;
            boundActions = actions;
            bindingValueTexts = valueTexts;
            if (panelRoot != null) panelRoot.SetActive(false);
            RefreshLabels();
        }

        public void Open()
        {
            _isListening = false;
            _listeningIndex = -1;
            if (panelRoot != null) panelRoot.SetActive(true);
            RefreshLabels();
            SetHint("Click any button to rebind a key or mouse button.");
        }

        public void Close()
        {
            _isListening = false;
            _listeningIndex = -1;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void StartRebind(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= boundActions.Count) return;
            AudioManager.Instance?.PlayUIClick();

            _isListening = true;
            _listeningIndex = rowIndex;
            _armDelayTimer = 0.12f; // Prevent the click that triggered this button from immediately binding LMB
            RefreshLabels();
            SetHint($"Press any Key or Mouse button for '{KeyBindingManager.GetActionDisplayName(boundActions[rowIndex])}' (Esc to cancel)...");
        }

        public void ResetToDefaults()
        {
            AudioManager.Instance?.PlayUIClick();
            _isListening = false;
            _listeningIndex = -1;
            KeyBindingManager.ApplyDefaults(true);
            RefreshLabels();
            SetHint("All keybindings reset to defaults.");
        }

        private void Update()
        {
            if (!_isListening || _listeningIndex < 0 || _listeningIndex >= boundActions.Count) return;

            if (_armDelayTimer > 0f)
            {
                _armDelayTimer -= Time.unscaledDeltaTime;
                return;
            }

            GameAction targetAction = boundActions[_listeningIndex];

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame && targetAction != GameAction.Pause)
                {
                    _isListening = false;
                    _listeningIndex = -1;
                    RefreshLabels();
                    SetHint("Rebind cancelled.");
                    return;
                }

                var keys = kb.allKeys;
                for (int i = 0; i < keys.Count; i++)
                {
                    KeyControl kc = keys[i];
                    if (kc != null && kc.wasPressedThisFrame && kc.keyCode != Key.None)
                    {
                        KeyBindingManager.SetKeyBinding(targetAction, kc.keyCode);
                        FinishCapture(targetAction);
                        return;
                    }
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    KeyBindingManager.SetMouseBinding(targetAction, 0);
                    FinishCapture(targetAction);
                    return;
                }
                if (mouse.rightButton.wasPressedThisFrame)
                {
                    KeyBindingManager.SetMouseBinding(targetAction, 1);
                    FinishCapture(targetAction);
                    return;
                }
                if (mouse.middleButton.wasPressedThisFrame)
                {
                    KeyBindingManager.SetMouseBinding(targetAction, 2);
                    FinishCapture(targetAction);
                    return;
                }
            }
        }

        private void FinishCapture(GameAction act)
        {
            _isListening = false;
            _listeningIndex = -1;
            AudioManager.Instance?.PlayPickup();
            RefreshLabels();
            SetHint($"Bound '{KeyBindingManager.GetActionDisplayName(act)}' to [{KeyBindingManager.GetKeyLabel(act)}].");
        }

        public void RefreshLabels()
        {
            for (int i = 0; i < boundActions.Count && i < bindingValueTexts.Count; i++)
            {
                Text txt = bindingValueTexts[i];
                if (txt == null) continue;

                if (_isListening && i == _listeningIndex)
                {
                    txt.text = "< Press Key... >";
                    txt.color = new Color(1f, 0.86f, 0.3f, 1f);
                }
                else
                {
                    txt.text = KeyBindingManager.GetKeyLabel(boundActions[i]);
                    txt.color = Color.white;
                }
            }
        }

        private void SetHint(string msg)
        {
            if (headerHintText != null) headerHintText.text = msg;
        }
    }
}
