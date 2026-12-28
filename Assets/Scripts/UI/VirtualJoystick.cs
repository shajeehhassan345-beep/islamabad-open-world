using UnityEngine;
using UnityEngine.EventSystems;

namespace IslamabadOpenWorld.UI
{
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform background;
        public RectTransform handle;
        public Vector2 Value { get; private set; }

        private float radius = 85f;

        private void Awake()
        {
            if (background == null) background = GetComponent<RectTransform>();
            if (background != null) radius = background.sizeDelta.x * 0.42f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (background == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(background, eventData.position, eventData.pressEventCamera, out Vector2 localPos))
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPos, radius);
                Value = clamped / Mathf.Max(1f, radius);
                if (handle != null) handle.anchoredPosition = clamped;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Value = Vector2.zero;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
        }
    }
}
