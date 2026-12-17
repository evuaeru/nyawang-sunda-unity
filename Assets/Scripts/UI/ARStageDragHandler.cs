using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NyawangSunda.UI
{
    public sealed class ARStageDragHandler : MonoBehaviour, IDragHandler, IPointerDownHandler
    {
        public event Action<Vector2> OnDragged;
        public event Action OnDoubleTapped;

        private float _lastTapTime = -10f;

        public void OnPointerDown(PointerEventData eventData)
        {
            float now = Time.unscaledTime;
            if (now - _lastTapTime < 0.28f)
            {
                OnDoubleTapped?.Invoke();
                _lastTapTime = -10f;
            }
            else
            {
                _lastTapTime = now;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            OnDragged?.Invoke(eventData.delta);
        }
    }
}
