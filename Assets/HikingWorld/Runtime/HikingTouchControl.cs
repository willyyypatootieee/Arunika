using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HikingWorld
{
    public sealed class HikingTouchControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        public enum Command
        {
            Move,
            Look,
            Jump,
            Crouch,
            Use,
            Activate,
            Sprint,
            Push,
            Pull,
            Journal
        }
        public Command command;
        public HikingInput input;
        public MountainPlayer player;
        public RectTransform thumb;
        int pointer = int.MinValue;
        Vector2 last;
        public void OnInitializePotentialDrag(PointerEventData data)
        {
            // Joystick/look input must not wait for the EventSystem drag threshold.
            data.useDragThreshold = false;
        }
        public void OnPointerDown(PointerEventData data)
        {
            if (pointer != int.MinValue)
                return;
            pointer = data.pointerId;
            last = data.position;
            switch (command)
            {
            case Command.Jump:
                input.RequestJump();
                break;
            case Command.Crouch:
                input.ToggleCrouch();
                break;
            case Command.Use:
                input.RequestUse();
                break;
            case Command.Activate:
                input.RequestActivate();
                break;
            case Command.Sprint:
                input.SetSprint(true);
                break;
            case Command.Push:
                input.SetPush(1);
                break;
            case Command.Pull:
                input.SetPush(-1);
                break;
            case Command.Journal:
                player.ToggleTravel();
                break;
            }
            if (command == Command.Move)
                Move(data);
        }
        void Move(PointerEventData data)
        {
            var rect = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera,
                                                                    out var local);
            Vector2 value = Vector2.ClampMagnitude(local / (rect.rect.width * .35f), 1);
            input.SetMove(value);
            if (thumb != null)
                thumb.anchoredPosition = value * rect.rect.width * .3f;
        }
        public void OnDrag(PointerEventData data)
        {
            if (data.pointerId != pointer)
                return;
            if (command == Command.Move)
                Move(data);
            if (command == Command.Look)
                input.AddLook((data.position - last) * (100f / Mathf.Max(300, Screen.height)));
            last = data.position;
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (data.pointerId == pointer)
                Release();
        }
        void OnDisable()
        {
            Release();
        }
        void Release()
        {
            pointer = int.MinValue;
            if (input == null)
                return;
            if (command == Command.Move)
            {
                input.SetMove(Vector2.zero);
                if (thumb != null)
                    thumb.anchoredPosition = Vector2.zero;
            }
            if (command == Command.Sprint)
                input.SetSprint(false);
            if (command == Command.Push || command == Command.Pull)
                input.SetPush(0);
        }
    }
}
