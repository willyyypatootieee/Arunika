using UnityEngine;
using UnityEngine.InputSystem;

namespace HikingWorld
{
    /// <summary>Shared frame input; UI queues commands without requiring a hardware keyboard.</summary>
    [DefaultExecutionOrder(-11000)]
    public sealed class HikingInput : MonoBehaviour
    {
        public bool previewTouchControls;
        public bool blockGameplay;
        public bool TouchControls => Application.isMobilePlatform || previewTouchControls;
        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool Jump { get; private set; }
        public bool Crouch { get; private set; }
        public bool Use { get; private set; }
        public bool Activate { get; private set; }
        public bool Sprint { get; private set; }
        public float Push { get; private set; }
        Vector2 touchMove, touchLook;
        HikingSettings preferences;
        bool jumpQueued, useQueued, activateQueued, crouchToggle, sprint;
        float touchPush;
        InputAction xrJump, xrCrouch, xrSprint;
        void Awake()
        {
            xrJump = new InputAction("Trail jump", InputActionType.Button, "<XRController>{RightHand}/primaryButton");
            xrCrouch =
                new InputAction("Trail crouch", InputActionType.Button, "<XRController>{RightHand}/secondaryButton");
            xrCrouch.performed += OnXRCrouch;
            xrSprint = new InputAction("Trail brisk walk", InputActionType.Button,
                                       "<XRController>{LeftHand}/primary2DAxisClick");
        }
        void OnEnable()
        {
            xrJump.Enable();
            xrCrouch.Enable();
            xrSprint.Enable();
        }
        void OnDisable()
        {
            xrJump.Disable();
            xrCrouch.Disable();
            xrSprint.Disable();
            ClearTouch();
        }
        void OnDestroy()
        {
            xrJump.Dispose();
            xrCrouch.Dispose();
            xrSprint.Dispose();
        }
        void OnApplicationFocus(bool focused)
        {
            if (!focused)
                ClearTouch();
        }
        public void ClearTouch()
        {
            touchMove = touchLook = Vector2.zero;
            touchPush = 0;
            sprint = false;
            jumpQueued = useQueued = activateQueued = false;
        }
        public void SetMove(Vector2 value)
        {
            touchMove = value;
        }
        public void AddLook(Vector2 value)
        {
            touchLook += value;
        }
        public void RequestJump()
        {
            jumpQueued = true;
        }
        public void RequestUse()
        {
            useQueued = true;
        }
        public void RequestActivate()
        {
            activateQueued = true;
        }
        public void ToggleCrouch()
        {
            crouchToggle = !crouchToggle;
        }
        void OnXRCrouch(InputAction.CallbackContext context)
        {
            if (!blockGameplay)
                ToggleCrouch();
        }
        public void SetSprint(bool value)
        {
            sprint = value;
        }
        public void SetPush(float value)
        {
            touchPush = value;
        }
        void Update()
        {
            if (blockGameplay)
            {
                Move = Look = Vector2.zero;
                Jump = Use = Activate = Sprint = Crouch = false;
                Push = 0;
                ClearTouch();
                return;
            }
            var k = Keyboard.current;
            var m = Mouse.current;
            Vector2 keyboard = new Vector2((HikingBindings.Held(3)?1:0)-(HikingBindings.Held(2)?1:0),
                (HikingBindings.Held(0)?1:0)-(HikingBindings.Held(1)?1:0));
            Move = Vector2.ClampMagnitude(keyboard + touchMove, 1);
            Look = touchLook + (!TouchControls && m != null && Cursor.lockState == CursorLockMode.Locked
                                    ? m.delta.ReadValue() * .09f
                                    : Vector2.zero);
            Jump = jumpQueued || HikingBindings.Down(4) || xrJump.WasPressedThisFrame();
            Crouch = crouchToggle || HikingBindings.Held(5);
            Use = useQueued || HikingBindings.Down(7);
            Activate = activateQueued || (!TouchControls && m != null && m.leftButton.wasPressedThisFrame);
            Sprint = sprint || HikingBindings.Held(6) || xrSprint.IsPressed();
            Push = touchPush + (HikingBindings.Held(8)?1:0)-(HikingBindings.Held(9)?1:0);
            jumpQueued = useQueued = activateQueued = false;
            if (preferences == null) preferences = GetComponent<HikingSettings>();
            Look *= preferences != null ? preferences.sensitivity : 1;
            touchLook = Vector2.zero;
        }
    }
}
