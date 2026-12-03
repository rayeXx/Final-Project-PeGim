using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace QuarantineBreach
{
    public enum GameAction
    {
        MoveLeft,
        MoveRight,
        Jump,
        Shoot,
        Knife,
        Reload,
        UseMedkit,
        Interact,
        ToggleFlashlight,
        Weapon1,
        Weapon2,
        Weapon3,
        Pause
    }

    [Serializable]
    public struct InputBindingSlot
    {
        public bool isMouse;
        public int mouseButton; // 0 = Left, 1 = Right, 2 = Middle
        public Key key;

        public static InputBindingSlot FromKey(Key k) => new InputBindingSlot { isMouse = false, mouseButton = 0, key = k };
        public static InputBindingSlot FromMouse(int btn) => new InputBindingSlot { isMouse = true, mouseButton = btn, key = Key.None };
    }

    [Serializable]
    internal class KeyBindingSaveEntry
    {
        public int action;
        public bool isMouse;
        public int mouseButton;
        public int key;
    }

    [Serializable]
    internal class KeyBindingSaveWrapper
    {
        public List<KeyBindingSaveEntry> entries = new List<KeyBindingSaveEntry>();
    }

    /// <summary>
    /// Stores, queries, and persists customizable keyboard and mouse bindings (PRD Section 14 + Options).
    /// </summary>
    public static class KeyBindingManager
    {
        private const string PrefsKey = "QB_KeyBindings_v1";
        private static readonly Dictionary<GameAction, InputBindingSlot> _bindings = new Dictionary<GameAction, InputBindingSlot>();
        private static bool _initialized;

        public static event Action OnBindingsChanged;

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            ApplyDefaults(false);
            LoadFromPrefs();
        }

        public static void ApplyDefaults(bool save = true)
        {
            _bindings[GameAction.MoveLeft] = InputBindingSlot.FromKey(Key.A);
            _bindings[GameAction.MoveRight] = InputBindingSlot.FromKey(Key.D);
            _bindings[GameAction.Jump] = InputBindingSlot.FromKey(Key.Space);
            _bindings[GameAction.Shoot] = InputBindingSlot.FromMouse(0);
            _bindings[GameAction.Knife] = InputBindingSlot.FromMouse(1);
            _bindings[GameAction.Reload] = InputBindingSlot.FromKey(Key.R);
            _bindings[GameAction.UseMedkit] = InputBindingSlot.FromKey(Key.E);
            _bindings[GameAction.Interact] = InputBindingSlot.FromKey(Key.F);
            _bindings[GameAction.ToggleFlashlight] = InputBindingSlot.FromKey(Key.T);
            _bindings[GameAction.Weapon1] = InputBindingSlot.FromKey(Key.Digit1);
            _bindings[GameAction.Weapon2] = InputBindingSlot.FromKey(Key.Digit2);
            _bindings[GameAction.Weapon3] = InputBindingSlot.FromKey(Key.Digit3);
            _bindings[GameAction.Pause] = InputBindingSlot.FromKey(Key.Escape);

            if (save)
            {
                SaveToPrefs();
                OnBindingsChanged?.Invoke();
            }
        }

        public static InputBindingSlot GetBinding(GameAction action)
        {
            EnsureInitialized();
            return _bindings.TryGetValue(action, out InputBindingSlot slot) ? slot : InputBindingSlot.FromKey(Key.None);
        }

        public static void SetKeyBinding(GameAction action, Key key)
        {
            EnsureInitialized();
            _bindings[action] = InputBindingSlot.FromKey(key);
            SaveToPrefs();
            OnBindingsChanged?.Invoke();
        }

        public static void SetMouseBinding(GameAction action, int mouseButton)
        {
            EnsureInitialized();
            _bindings[action] = InputBindingSlot.FromMouse(mouseButton);
            SaveToPrefs();
            OnBindingsChanged?.Invoke();
        }

        public static bool IsPressed(GameAction action)
        {
            EnsureInitialized();
            if (!_bindings.TryGetValue(action, out InputBindingSlot slot)) return false;

            if (slot.isMouse)
            {
                ButtonControl btn = GetMouseButton(slot.mouseButton);
                return btn != null && btn.isPressed;
            }

            KeyControl kc = GetKeyControl(slot.key);
            return kc != null && kc.isPressed;
        }

        public static bool WasPressedThisFrame(GameAction action)
        {
            EnsureInitialized();
            if (!_bindings.TryGetValue(action, out InputBindingSlot slot)) return false;

            if (slot.isMouse)
            {
                ButtonControl btn = GetMouseButton(slot.mouseButton);
                return btn != null && btn.wasPressedThisFrame;
            }

            KeyControl kc = GetKeyControl(slot.key);
            return kc != null && kc.wasPressedThisFrame;
        }

        public static bool WasReleasedThisFrame(GameAction action)
        {
            EnsureInitialized();
            if (!_bindings.TryGetValue(action, out InputBindingSlot slot)) return false;

            if (slot.isMouse)
            {
                ButtonControl btn = GetMouseButton(slot.mouseButton);
                return btn != null && btn.wasReleasedThisFrame;
            }

            KeyControl kc = GetKeyControl(slot.key);
            return kc != null && kc.wasReleasedThisFrame;
        }

        public static string GetKeyLabel(GameAction action)
        {
            InputBindingSlot slot = GetBinding(action);
            if (slot.isMouse)
            {
                return slot.mouseButton switch
                {
                    0 => "Left Click",
                    1 => "Right Click",
                    2 => "Middle Click",
                    _ => $"Mouse {slot.mouseButton}"
                };
            }

            return slot.key switch
            {
                Key.Digit1 => "1",
                Key.Digit2 => "2",
                Key.Digit3 => "3",
                Key.Digit4 => "4",
                Key.LeftShift => "L-Shift",
                Key.RightShift => "R-Shift",
                Key.LeftCtrl => "L-Ctrl",
                Key.Escape => "Esc",
                _ => slot.key.ToString()
            };
        }

        public static string GetShortLabel(GameAction action)
        {
            InputBindingSlot slot = GetBinding(action);
            if (slot.isMouse)
            {
                return slot.mouseButton switch
                {
                    0 => "LMB",
                    1 => "RMB",
                    2 => "MMB",
                    _ => $"M{slot.mouseButton}"
                };
            }

            return GetKeyLabel(action);
        }

        public static string GetActionDisplayName(GameAction action)
        {
            return action switch
            {
                GameAction.MoveLeft => "Move Left",
                GameAction.MoveRight => "Move Right",
                GameAction.Jump => "Jump",
                GameAction.Shoot => "Shoot / Fire",
                GameAction.Knife => "Combat Knife",
                GameAction.Reload => "Reload",
                GameAction.UseMedkit => "Use Medkit",
                GameAction.Interact => "Interact",
                GameAction.ToggleFlashlight => "Toggle Flashlight",
                GameAction.Weapon1 => "Equip Pistol (Slot 1)",
                GameAction.Weapon2 => "Equip M4 (Slot 2)",
                GameAction.Weapon3 => "Equip Shotgun (Slot 3)",
                GameAction.Pause => "Pause Menu",
                _ => action.ToString()
            };
        }

        private static KeyControl GetKeyControl(Key k)
        {
            if (Keyboard.current == null || k == Key.None) return null;
            return Keyboard.current[k];
        }

        private static ButtonControl GetMouseButton(int idx)
        {
            if (Mouse.current == null) return null;
            return idx switch
            {
                0 => Mouse.current.leftButton,
                1 => Mouse.current.rightButton,
                2 => Mouse.current.middleButton,
                _ => null
            };
        }

        private static void SaveToPrefs()
        {
            KeyBindingSaveWrapper wrapper = new KeyBindingSaveWrapper();
            foreach (var kvp in _bindings)
            {
                wrapper.entries.Add(new KeyBindingSaveEntry
                {
                    action = (int)kvp.Key,
                    isMouse = kvp.Value.isMouse,
                    mouseButton = kvp.Value.mouseButton,
                    key = (int)kvp.Value.key
                });
            }
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(wrapper));
            PlayerPrefs.Save();
        }

        private static void LoadFromPrefs()
        {
            if (!PlayerPrefs.HasKey(PrefsKey)) return;
            try
            {
                string json = PlayerPrefs.GetString(PrefsKey);
                KeyBindingSaveWrapper wrapper = JsonUtility.FromJson<KeyBindingSaveWrapper>(json);
                if (wrapper == null || wrapper.entries == null) return;

                foreach (var entry in wrapper.entries)
                {
                    if (Enum.IsDefined(typeof(GameAction), entry.action))
                    {
                        GameAction act = (GameAction)entry.action;
                        _bindings[act] = new InputBindingSlot
                        {
                            isMouse = entry.isMouse,
                            mouseButton = entry.mouseButton,
                            key = (Key)entry.key
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[KeyBindingManager] Failed to load bindings: {ex.Message}");
            }
        }
    }
}
