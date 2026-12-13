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
            if (key == KeyCode.None)
            {
                return;
            }

            bindings[action] = key;
        }

        public static void Load()
        {
            foreach (InputAction action in System.Enum.GetValues(typeof(InputAction)))
            {
                KeyCode loaded = (KeyCode)PlayerPrefs.GetInt(GetPreferenceKey(action), (int)GetDefaultKey(action));
                bindings[action] = loaded == KeyCode.None ? GetDefaultKey(action) : loaded;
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
