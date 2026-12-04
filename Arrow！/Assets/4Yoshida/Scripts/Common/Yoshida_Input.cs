using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace Yoshida
{
    /// <summary>
    /// インスペクターで選べる入力ボタン。
    /// シーンには数値で保存されるので、既存の値の順番は変えず、新しいボタンは必ず末尾に追加すること。
    /// </summary>
    public enum Yoshida_InputButton
    {
        None = -1,
        Space = 0,
        LeftShift = 1,
        MouseLeft = 2,
        MouseRight = 3,
        RightShift = 4,
        Enter = 5,
        LeftCtrl = 6,
        RightCtrl = 7,
        A = 8,
        D = 9,
        W = 10,
        S = 11,
        LeftArrow = 12,
        RightArrow = 13,
        UpArrow = 14,
        DownArrow = 15,
        R = 16,
        Escape = 17
    }

    /// <summary>
    /// どのシーン・どのスクリプトからでも使える入力読み取り。
    /// 新しい Input System と旧 Input Manager のどちらの設定でも動く。
    /// 例: if (Yoshida_Input.GetButtonDown(Yoshida_InputButton.Space)) { ... }
    /// </summary>
    public static class Yoshida_Input
    {
        private enum Phase
        {
            Down,
            Held,
            Up
        }

        /// <summary>このフレームで押されたら true。</summary>
        public static bool GetButtonDown(Yoshida_InputButton button)
        {
            return Read(button, Phase.Down);
        }

        /// <summary>押している間ずっと true。</summary>
        public static bool GetButton(Yoshida_InputButton button)
        {
            return Read(button, Phase.Held);
        }

        /// <summary>このフレームで離されたら true。</summary>
        public static bool GetButtonUp(Yoshida_InputButton button)
        {
            return Read(button, Phase.Up);
        }

        private static bool Read(Yoshida_InputButton button, Phase phase)
        {
            if (button == Yoshida_InputButton.None)
            {
                return false;
            }

#if ENABLE_INPUT_SYSTEM
            ButtonControl control = GetControl(button);
            if (control == null)
            {
                return false;
            }

            switch (phase)
            {
                case Phase.Down:
                    return control.wasPressedThisFrame;
                case Phase.Up:
                    return control.wasReleasedThisFrame;
                default:
                    return control.isPressed;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            KeyCode key = ToKeyCode(button);
            if (key == KeyCode.None)
            {
                return false;
            }

            switch (phase)
            {
                case Phase.Down:
                    return UnityEngine.Input.GetKeyDown(key);
                case Phase.Up:
                    return UnityEngine.Input.GetKeyUp(key);
                default:
                    return UnityEngine.Input.GetKey(key);
            }
#else
            return false;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private static ButtonControl GetControl(Yoshida_InputButton button)
        {
            if (button == Yoshida_InputButton.MouseLeft)
            {
                return Mouse.current?.leftButton;
            }

            if (button == Yoshida_InputButton.MouseRight)
            {
                return Mouse.current?.rightButton;
            }

            Keyboard keyboard = Keyboard.current;
            Key key = ToKey(button);
            if (keyboard == null || key == Key.None)
            {
                return null;
            }

            return keyboard[key];
        }

        private static Key ToKey(Yoshida_InputButton button)
        {
            switch (button)
            {
                case Yoshida_InputButton.Space: return Key.Space;
                case Yoshida_InputButton.LeftShift: return Key.LeftShift;
                case Yoshida_InputButton.RightShift: return Key.RightShift;
                case Yoshida_InputButton.Enter: return Key.Enter;
                case Yoshida_InputButton.LeftCtrl: return Key.LeftCtrl;
                case Yoshida_InputButton.RightCtrl: return Key.RightCtrl;
                case Yoshida_InputButton.A: return Key.A;
                case Yoshida_InputButton.D: return Key.D;
                case Yoshida_InputButton.W: return Key.W;
                case Yoshida_InputButton.S: return Key.S;
                case Yoshida_InputButton.LeftArrow: return Key.LeftArrow;
                case Yoshida_InputButton.RightArrow: return Key.RightArrow;
                case Yoshida_InputButton.UpArrow: return Key.UpArrow;
                case Yoshida_InputButton.DownArrow: return Key.DownArrow;
                case Yoshida_InputButton.R: return Key.R;
                case Yoshida_InputButton.Escape: return Key.Escape;
                default: return Key.None;
            }
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        private static KeyCode ToKeyCode(Yoshida_InputButton button)
        {
            switch (button)
            {
                case Yoshida_InputButton.Space: return KeyCode.Space;
                case Yoshida_InputButton.LeftShift: return KeyCode.LeftShift;
                case Yoshida_InputButton.MouseLeft: return KeyCode.Mouse0;
                case Yoshida_InputButton.MouseRight: return KeyCode.Mouse1;
                case Yoshida_InputButton.RightShift: return KeyCode.RightShift;
                case Yoshida_InputButton.Enter: return KeyCode.Return;
                case Yoshida_InputButton.LeftCtrl: return KeyCode.LeftControl;
                case Yoshida_InputButton.RightCtrl: return KeyCode.RightControl;
                case Yoshida_InputButton.A: return KeyCode.A;
                case Yoshida_InputButton.D: return KeyCode.D;
                case Yoshida_InputButton.W: return KeyCode.W;
                case Yoshida_InputButton.S: return KeyCode.S;
                case Yoshida_InputButton.LeftArrow: return KeyCode.LeftArrow;
                case Yoshida_InputButton.RightArrow: return KeyCode.RightArrow;
                case Yoshida_InputButton.UpArrow: return KeyCode.UpArrow;
                case Yoshida_InputButton.DownArrow: return KeyCode.DownArrow;
                case Yoshida_InputButton.R: return KeyCode.R;
                case Yoshida_InputButton.Escape: return KeyCode.Escape;
                default: return KeyCode.None;
            }
        }
#endif
    }
}
