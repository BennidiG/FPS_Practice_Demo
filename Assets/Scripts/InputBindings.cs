using System.Collections.Generic;
using UnityEngine;

namespace FpsPractice
{
    public enum InputAction
    {
        Jump,
        Sprint,
        Crouch,
        Reload,
        Inspect,
        NextScenario,
        ResetTraining,
        Summary,
        Performance,
        Settings,
        NextWeapon,
        PreviousWeapon,
        QualityPreset,
        ClearHistory,
        UiPage
    }

    public static class InputBindings
    {
        private static readonly Dictionary<InputAction, KeyCode> bindings = new Dictionary<InputAction, KeyCode>();

        static InputBindings()
        {
            ResetToDefaults();
        }

        public static KeyCode GetKey(InputAction action)
        {
            return bindings[action];
        }

        public static void SetKey(InputAction action, KeyCode key)
        {
            InputAction conflict;
            TrySetKey(action, key, out conflict);
        }

        public static bool TrySetKey(InputAction action, KeyCode key, out InputAction conflict)
        {
            conflict = action;
            if (key == KeyCode.None) return false;
            foreach (KeyValuePair<InputAction, KeyCode> binding in bindings)
            {
                if (binding.Key != action && binding.Value == key)
                {
                    conflict = binding.Key;
                    return false;
                }
            }

            bindings[action] = key;
            return true;
        }

        public static void Load()
        {
            foreach (InputAction action in System.Enum.GetValues(typeof(InputAction)))
            {
                KeyCode loaded = (KeyCode)PlayerPrefs.GetInt(GetPreferenceKey(action), (int)GetDefaultKey(action));
                bindings[action] = loaded == KeyCode.None ? GetDefaultKey(action) : loaded;
            }

            foreach (InputAction action in System.Enum.GetValues(typeof(InputAction)))
            {
                KeyCode key = bindings[action];
                InputAction conflict;
                if (!TrySetKey(action, key, out conflict) && conflict != action)
                {
                    bindings[action] = GetDefaultKey(action);
                }
            }
        }

        public static void Save()
        {
            foreach (InputAction action in bindings.Keys)
            {
                PlayerPrefs.SetInt(GetPreferenceKey(action), (int)bindings[action]);
            }

            PlayerPrefs.Save();
        }

        public static void ResetToDefaults()
        {
            foreach (InputAction action in System.Enum.GetValues(typeof(InputAction)))
            {
                bindings[action] = GetDefaultKey(action);
            }
        }

        public static KeyCode GetDefaultKey(InputAction action)
        {
            switch (action)
            {
                case InputAction.Jump: return KeyCode.Space;
                case InputAction.Sprint: return KeyCode.LeftShift;
                case InputAction.Crouch: return KeyCode.LeftControl;
                case InputAction.Reload: return KeyCode.R;
                case InputAction.Inspect: return KeyCode.G;
                case InputAction.NextScenario: return KeyCode.F3;
                case InputAction.ResetTraining: return KeyCode.F4;
                case InputAction.Summary: return KeyCode.F6;
                case InputAction.Performance: return KeyCode.F8;
                case InputAction.Settings: return KeyCode.Escape;
                case InputAction.NextWeapon: return KeyCode.Q;
                case InputAction.PreviousWeapon: return KeyCode.E;
                case InputAction.QualityPreset: return KeyCode.F9;
                case InputAction.ClearHistory: return KeyCode.Delete;
                case InputAction.UiPage: return KeyCode.F7;
                default: return KeyCode.None;
            }
        }

        private static string GetPreferenceKey(InputAction action)
        {
            return "FpsPractice.Bind." + action;
        }
    }
}
