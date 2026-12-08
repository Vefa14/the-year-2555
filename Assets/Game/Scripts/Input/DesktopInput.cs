using UnityEngine;
using UnityEngine.InputSystem;
using Y2555.Core;

namespace Y2555.Input
{
    /// <summary>Tastatur, Maus und Gamepad. Aktionen entstehen im Code, damit keine Asset-Datei nötig ist.</summary>
    public class DesktopInput : MonoBehaviour, IPlayerInput
    {
        public float mouseSensitivity = 0.11f;
        public float stickSensitivity = 160f;

        InputAction move, look, lookStick, sprint, crouch, jump, fire, aim, reload, interact, appease, throwCapsule, sendFriends, callMount, map, pause, holster, scroll;
        InputAction[] slots;
        InputActionMap mapActions;

        public bool Enabled { get; set; } = true;

        void Awake()
        {
            mapActions = new InputActionMap("Spiel");
            move = mapActions.AddAction("Bewegen", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");
            look = mapActions.AddAction("Blick", InputActionType.Value, "<Mouse>/delta");
            lookStick = mapActions.AddAction("BlickStick", InputActionType.Value, "<Gamepad>/rightStick");
            sprint = Button("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            crouch = Button("Ducken", "<Keyboard>/leftCtrl", "<Gamepad>/buttonEast");
            jump = Button("Springen", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            fire = Button("Feuer", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            aim = Button("Zielen", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            reload = Button("Nachladen", "<Keyboard>/r", "<Gamepad>/buttonWest");
            interact = Button("Interagieren", "<Keyboard>/e", "<Gamepad>/buttonNorth");
            appease = Button("Besaenftigen", "<Keyboard>/b", "<Gamepad>/dpad/up");
            throwCapsule = Button("Kapsel", "<Keyboard>/q", "<Gamepad>/rightShoulder");
            sendFriends = Button("Freunde", "<Keyboard>/f", "<Gamepad>/leftShoulder");
            callMount = Button("Nova", "<Keyboard>/v", "<Gamepad>/dpad/down");
            map = Button("Karte", "<Keyboard>/m", "<Gamepad>/select");
            pause = Button("Pause", "<Keyboard>/escape", "<Gamepad>/start");
            holster = Button("Holster", "<Keyboard>/h", "<Gamepad>/dpad/left");
            scroll = mapActions.AddAction("Rad", InputActionType.Value, "<Mouse>/scroll/y");
            slots = new InputAction[4];
            for (int i = 0; i < 4; i++) slots[i] = Button("Platz" + (i + 1), "<Keyboard>/" + (i + 1), null);
            mapActions.Enable();
            Game.Input = this;
        }

        InputAction Button(string name, string a, string b)
        {
            var action = mapActions.AddAction(name, InputActionType.Button, a);
            if (b != null) action.AddBinding(b);
            return action;
        }

        void OnDestroy()
        {
            mapActions?.Disable();
            mapActions?.Dispose();
            if (ReferenceEquals(Game.Input, this)) Game.Input = null;
        }

        bool On => Enabled && !Game.Paused;

        public Vector2 Move => On ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        public Vector2 Look
        {
            get
            {
                if (!On) return Vector2.zero;
                Vector2 m = look.ReadValue<Vector2>() * mouseSensitivity;
                Vector2 s = lookStick.ReadValue<Vector2>();
                s = s * s.magnitude * stickSensitivity * Time.unscaledDeltaTime;
                return m + s;
            }
        }
        public bool Sprint => On && sprint.IsPressed();
        public bool Crouch => On && crouch.IsPressed();
        public bool CrouchPressed => On && crouch.WasPressedThisFrame();
        public bool JumpPressed => On && jump.WasPressedThisFrame();
        public bool JumpHeld => On && jump.IsPressed();
        public bool Fire => On && fire.IsPressed();
        public bool FirePressed => On && fire.WasPressedThisFrame();
        public bool Aim => On && aim.IsPressed();
        public bool ReloadPressed => On && reload.WasPressedThisFrame();
        public bool InteractPressed => On && interact.WasPressedThisFrame();
        public bool AppeaseHeld => On && appease.IsPressed();
        public bool AppeasePressed => On && appease.WasPressedThisFrame();
        public bool ThrowPressed => On && throwCapsule.WasPressedThisFrame();
        public bool SendFriendsPressed => On && sendFriends.WasPressedThisFrame();
        public bool CallMountPressed => On && callMount.WasPressedThisFrame();
        public bool MapPressed => !Game.Paused && map.WasPressedThisFrame();
        public bool PausePressed => pause.WasPressedThisFrame();
        public bool HolsterPressed => On && holster.WasPressedThisFrame();
        public float Scroll => Enabled ? scroll.ReadValue<float>() : 0f;
        public int SlotPressed
        {
            get
            {
                if (!On) return -1;
                for (int i = 0; i < slots.Length; i++) if (slots[i].WasPressedThisFrame()) return i;
                return -1;
            }
        }
    }
}
