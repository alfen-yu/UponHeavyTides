using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace UponHeavyTides.Core
{
    public enum PadButton
    {
        South, East, West, North,
        LeftStick, RightStick,
        RightShoulder, RightTrigger,
        Select, Start
    }

    // One place that answers "was this action pressed?" for keyboard, mouse and controller.
    // Movement, jump and look already come from InputSystem_Actions (they have gamepad bindings).
    public static class GameInput
    {
        // Set by prompts that use the same keys as the notebook (e.g. the Y/N portal prompt).
        public static bool BlockNotebook { get; set; }

        private static bool deviceLoggingStarted;

        private static Keyboard Kb => Keyboard.current;
        private static Gamepad Pad => Gamepad.current;

        public static bool PadConnected => Pad != null;

        public static Vector2 Look => Pad != null ? Pad.rightStick.ReadValue() : Vector2.zero;

        public static bool InteractPressed =>
            (Kb != null && Kb.eKey.wasPressedThisFrame) ||
            (Pad != null && Pad.buttonWest.wasPressedThisFrame);

        public static bool SkipPressed =>
            (Kb != null && Kb.tabKey.wasPressedThisFrame) ||
            (Pad != null && Pad.buttonEast.wasPressedThisFrame);

        public static bool SubmitPressed =>
            (Kb != null && (Kb.enterKey.wasPressedThisFrame || Kb.numpadEnterKey.wasPressedThisFrame)) ||
            (Pad != null && Pad.buttonSouth.wasPressedThisFrame);

        public static bool YesPressed =>
            (Kb != null && Kb.yKey.wasPressedThisFrame) ||
            (Pad != null && Pad.buttonSouth.wasPressedThisFrame);

        public static bool NoPressed =>
            (Kb != null && Kb.nKey.wasPressedThisFrame) ||
            (Pad != null && Pad.buttonEast.wasPressedThisFrame);

        public static bool PadStartPressed => Pad != null && Pad.startButton.wasPressedThisFrame;

        public static bool PausePressed =>
            (Kb != null && Kb.escapeKey.wasPressedThisFrame) || PadStartPressed;

        public static bool HudTogglePressed =>
            (Kb != null && Kb.hKey.wasPressedThisFrame) ||
            (Pad != null && Pad.dpad.up.wasPressedThisFrame);

        // Same button as jump on purpose: once the shell shield is unlocked it replaces jumping.
        public static bool ShieldHeld =>
            (Kb != null && Kb.spaceKey.isPressed) ||
            (Pad != null && Pad.buttonSouth.isPressed);

        public static bool PunchPressed => Pad != null && Pad.rightTrigger.wasPressedThisFrame;

        public static bool KickPressed => Pad != null && Pad.rightShoulder.wasPressedThisFrame;

        public static bool PowerStrikePressed =>
            (Kb != null && Kb.pKey.wasPressedThisFrame) ||
            (Pad != null && Pad.buttonNorth.wasPressedThisFrame);

        public static bool RollPressed => Pad != null && Pad.buttonEast.wasPressedThisFrame;

        // Gives a menu button keyboard/controller focus so the d-pad or stick can move between buttons.
        public static void FocusFirstButton(GameObject root)
        {
            var es = EventSystem.current;
            if (es == null || root == null) return;
            var button = root.GetComponentInChildren<Button>(false);
            if (button != null) es.SetSelectedGameObject(button.gameObject);
        }

        // Button names as printed on the controller that is plugged in.
        public static string Label(PadButton button)
        {
            var pad = Pad;
            if (pad == null) return button.ToString();

            if (IsSwitchLike(pad))
            {
                switch (button)
                {
                    case PadButton.South: return "B";
                    case PadButton.East: return "A";
                    case PadButton.West: return "Y";
                    case PadButton.North: return "X";
                    case PadButton.LeftStick: return "L Stick";
                    case PadButton.RightStick: return "R Stick";
                    case PadButton.RightShoulder: return "R";
                    case PadButton.RightTrigger: return "ZR";
                    case PadButton.Select: return "-";
                    case PadButton.Start: return "+";
                }
            }

            string layout = pad.layout ?? "";
            if (layout.Contains("DualShock") || layout.Contains("DualSense"))
            {
                switch (button)
                {
                    case PadButton.South: return "Cross";
                    case PadButton.East: return "Circle";
                    case PadButton.West: return "Square";
                    case PadButton.North: return "Triangle";
                    case PadButton.LeftStick: return "L Stick";
                    case PadButton.RightStick: return "R Stick";
                    case PadButton.RightShoulder: return "R1";
                    case PadButton.RightTrigger: return "R2";
                    case PadButton.Select: return "Share";
                    case PadButton.Start: return "Options";
                }
            }

            switch (button)
            {
                case PadButton.South: return "A";
                case PadButton.East: return "B";
                case PadButton.West: return "X";
                case PadButton.North: return "Y";
                case PadButton.LeftStick: return "L Stick";
                case PadButton.RightStick: return "R Stick";
                case PadButton.RightShoulder: return "RB";
                case PadButton.RightTrigger: return "RT";
                case PadButton.Select: return "View";
                case PadButton.Start: return "Menu";
            }
            return button.ToString();
        }

        // "keyboard text" normally, "keyboard text / pad text" when a controller is connected.
        public static string WithPad(string keyboardText, string padText)
        {
            return Pad != null ? keyboardText + " / " + padText : keyboardText;
        }

        private static bool IsSwitchLike(Gamepad pad)
        {
            string text = ((pad.description.manufacturer ?? "") + " " + (pad.description.product ?? "") + " " +
                           (pad.displayName ?? "") + " " + (pad.layout ?? "")).ToLowerInvariant();
            return text.Contains("nintendo") || text.Contains("switch") || text.Contains("pdp") || text.Contains("faceoff");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void StartDeviceLogging()
        {
            if (deviceLoggingStarted) return;
            deviceLoggingStarted = true;

            foreach (var device in InputSystem.devices) LogDevice("found", device);
            InputSystem.onDeviceChange += (device, change) =>
            {
                if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected)
                    LogDevice("connected", device);
            };
        }

        private static void LogDevice(string what, InputDevice device)
        {
            if (device is Keyboard || device is Mouse || device is Pointer) return;

            Debug.Log("[GameInput] " + what + ": " + device.displayName + " | layout=" + device.layout +
                      " | type=" + device.GetType().Name + (device is Gamepad ? " | usable as gamepad" : " | NOT recognised as a gamepad"));

            if (!(device is Gamepad))
            {
                int shown = 0;
                foreach (var control in device.allControls)
                {
                    if (shown++ >= 40) break;
                    Debug.Log("[GameInput]    " + control.path);
                }
            }
        }
    }
}
