using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;
using NinjaThea.Steamworks.NET;
using Steamworks;

namespace NinjaThea.Util
{
    // Builds TMP rich text for an action's bindings on the currently used device, using the
    // InputIcons sprite asset (TMP default sprite asset). Anything without an icon falls back to text.
    public static class InputIcons
    {
        public static event Action OnInputDeviceChanged;

        public static InputDevice CurrentDevice { get; private set; }

        private const string KeyboardUnknown = "keyboard_unknown";
        private const string GamepadUnknown = "gamepad_unknown";
        // "/" between icons, with narrow (still breakable) spaces
        private const string Separator = "<size=40%> </size>/<size=40%> </size>";

        private static readonly Dictionary<string, bool> spriteExists = new Dictionary<string, bool>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            CurrentDevice = Gamepad.current != null ? Gamepad.current : Keyboard.current;
            spriteExists.Clear();
            InputSystem.onActionChange -= OnActionChange;
            InputSystem.onActionChange += OnActionChange;
        }

        private static void OnActionChange(object obj, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed) return;
            InputDevice device = (obj as InputAction)?.activeControl?.device;
            if (device == null || device == CurrentDevice) return;
            CurrentDevice = device;
            OnInputDeviceChanged?.Invoke();
        }

        /// <summary>Icons for the action's bindings on the current device, joined by " / ".
        /// Returns <paramref name="fallback"/> when nothing can be resolved.</summary>
        public static string GetActionText(InputAction action, string fallback = "")
        {
            if (action == null) return fallback;

            bool gamepad = CurrentDevice is Gamepad;
            List<string> parts = BuildParts(action, gamepad);
            // Current device has no bindings for this action: show keyboard/mouse ones instead
            if (parts.Count == 0 && gamepad)
                parts = BuildParts(action, false);

            return parts.Count > 0 ? string.Join(Separator, parts) : fallback;
        }

        private static List<string> BuildParts(InputAction action, bool gamepad)
        {
            List<string> parts = new List<string>();
            int mouseBindings = 0;
            foreach (InputBinding binding in action.bindings)
                if (!binding.isComposite && IsLayout(binding.effectivePath, "Mouse")) mouseBindings++;

            foreach (InputBinding binding in action.bindings)
            {
                if (binding.isComposite) continue;
                string path = binding.effectivePath;
                if (string.IsNullOrEmpty(path)) continue;

                string text;
                if (IsLayout(path, "Gamepad"))
                {
                    if (!gamepad) continue;
                    text = GetGamepadText(path);
                }
                else if (IsLayout(path, "Mouse"))
                {
                    if (gamepad) continue;
                    // Several mouse buttons on one action: show a single generic mouse icon
                    text = GetMouseText(path, mouseBindings > 1);
                }
                else if (IsLayout(path, "Keyboard"))
                {
                    if (gamepad) continue;
                    text = GetKeyboardText(path);
                }
                else continue;

                if (!string.IsNullOrEmpty(text) && !parts.Contains(text))
                    parts.Add(text);
            }
            return parts;
        }

        private static string GetKeyboardText(string path)
        {
            string control = Control(path);
            string sprite = control switch
            {
                "space" => "keyboard_space",
                "leftshift" or "rightshift" or "shift" => "keyboard_shift",
                "escape" => "keyboard_esc",
                "leftarrow" => "keyboard_left_arrow",
                "rightarrow" => "keyboard_right_arrow",
                _ when control.Length == 1 && char.IsLetter(control[0]) => $"keyboard_{control}",
                _ => null
            };
            return Resolve(sprite, path, KeyboardUnknown);
        }

        private static string GetMouseText(string path, bool generic)
        {
            string control = Control(path);
            string sprite = generic ? "mouse" : control switch
            {
                "leftbutton" => "mouse_left",
                "rightbutton" => "mouse_right",
                _ => "mouse"
            };
            return Resolve(sprite, path, "mouse");
        }

        private static string GetGamepadText(string path)
        {
            string control = Control(path);
            GamepadFamily family = GetGamepadFamily();
            bool ps = family == GamepadFamily.PlayStation;

            // No Nintendo icons: show the button's own label (Switch "B" sits where Xbox "A" does)
            if (family == GamepadFamily.Nintendo && (control == "buttonsouth" || control == "buttonwest"))
            {
                string label = GetNintendoLabel(path, control);
                if (!string.IsNullOrEmpty(label)) return Bold(label);
            }

            string sprite = control switch
            {
                "buttonsouth" => ps ? "ps_cross" : "xbox_a",
                "buttonwest" => ps ? "ps_square" : "xbox_x",
                "start" => "gamepad_start",
                "dpad/left" => "dpad_left",
                "dpad/right" => "dpad_right",
                _ when control.StartsWith("leftstick") => "left_stick",
                _ => null
            };
            return Resolve(sprite, path, GamepadUnknown);
        }

        private enum GamepadFamily { Xbox, PlayStation, Nintendo }

        private static GamepadFamily GetGamepadFamily()
        {
            // Controller Unity talks to directly (Steam Input off for it)
#if !UNITY_STANDALONE_LINUX
            if (CurrentDevice is DualShockGamepad) return GamepadFamily.PlayStation;
#endif
            if (CurrentDevice is SwitchProControllerHID) return GamepadFamily.Nintendo;

            // Otherwise it may be Steam Input's emulated Xbox pad: ask Steam what's really behind it
            return SteamControllerType.Get() switch
            {
                ESteamInputType.k_ESteamInputType_PS3Controller or
                ESteamInputType.k_ESteamInputType_PS4Controller or
                ESteamInputType.k_ESteamInputType_PS5Controller => GamepadFamily.PlayStation,
                ESteamInputType.k_ESteamInputType_SwitchProController or
                ESteamInputType.k_ESteamInputType_SwitchJoyConPair or
                ESteamInputType.k_ESteamInputType_SwitchJoyConSingle => GamepadFamily.Nintendo,
                _ => GamepadFamily.Xbox
            };
        }

        private static string GetNintendoLabel(string path, string control)
        {
            // Read directly by Unity: its Switch layout carries the printed labels
            if (CurrentDevice is SwitchProControllerHID)
                return InputControlPath.TryFindControl(CurrentDevice, path)?.displayName;
            // Through Steam Input: Steam knows which Switch button feeds this Xbox button
            return SteamControllerType.GetSwitchLabel(
                control == "buttonsouth" ? EXboxOrigin.k_EXboxOrigin_A : EXboxOrigin.k_EXboxOrigin_X);
        }

        // Icon if available; otherwise the control's readable name; otherwise the "unknown" icon.
        private static string Resolve(string sprite, string path, string unknownSprite)
        {
            if (sprite != null && HasSprite(sprite))
                return Sprite(sprite);

            string readable = InputControlPath.ToHumanReadableString(
                path, InputControlPath.HumanReadableStringOptions.OmitDevice);
            if (!string.IsNullOrWhiteSpace(readable))
                return Bold(readable);

            return HasSprite(unknownSprite) ? Sprite(unknownSprite) : Bold("?");
        }

        private static bool HasSprite(string name)
        {
            if (spriteExists.TryGetValue(name, out bool exists)) return exists;
            TMP_SpriteAsset asset = TMP_Settings.defaultSpriteAsset;
            exists = asset != null && asset.GetSpriteIndexFromName(name) != -1;
            if (!exists) Debug.LogWarning($"InputIcons: no sprite '{name}' in the default TMP sprite asset");
            spriteExists[name] = exists;
            return exists;
        }

        private static bool IsLayout(string path, string baseLayout)
        {
            string layout = InputControlPath.TryGetDeviceLayout(path);
            if (string.IsNullOrEmpty(layout)) return false;
            if (string.Equals(layout, baseLayout, StringComparison.OrdinalIgnoreCase)) return true;
            try { return InputSystem.IsFirstLayoutBasedOnSecond(layout, baseLayout); }
            catch (ArgumentException) { return false; }
        }

        // "<Gamepad>/dpad/left" -> "dpad/left"
        private static string Control(string path)
        {
            int slash = path.IndexOf('/');
            return slash >= 0 ? path.Substring(slash + 1).ToLowerInvariant() : path.ToLowerInvariant();
        }

        private static string Sprite(string name) => $"<sprite name=\"{name}\">";

        public static string Bold(string s) => $"<b><#000000>{s}</color></b>";
    }
}
