using UnityEngine;
using UnityEngine.EventSystems;

namespace HikingWorld
{
    /// <summary>Pointer-local drag works for mouse, touch and XRI UI event data.</summary>
    public sealed class CharacterPreviewDrag : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        public ArunikaMainMenu menu;
        Vector2 previous;
        public void OnBeginDrag(PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position,
                                                                    data.pressEventCamera, out previous);
        }
        public void OnDrag(PointerEventData data)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position,
                                                                         data.pressEventCamera, out var point))
                return;
            menu.RotatePreview(-(point.x - previous.x) * .65f);
            previous = point;
        }
    }
}
