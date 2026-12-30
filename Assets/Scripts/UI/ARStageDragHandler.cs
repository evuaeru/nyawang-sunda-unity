using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NyawangSunda.UI
{
    public sealed class ARStageDragHandler : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler, IScrollHandler
    {
        public event Action<Vector2> OnDragged;
        public event Action OnDoubleTapped;
        public event Action OnInteractionStart;
        public event Action OnInteractionEnd;
        public event Action<float> OnZoomDelta;

        private readonly Dictionary<int, Vector2> _activePointers = new Dictionary<int, Vector2>();
        private float _lastTapTime = -10f;
        private float _prevPinchDistance = -1f;

        public void OnPointerDown(PointerEventData eventData)
        {
            _activePointers[eventData.pointerId] = eventData.position;

            if (_activePointers.Count == 1)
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
                OnInteractionStart?.Invoke();
            }
            else if (_activePointers.Count >= 2)
            {
                _lastTapTime = -10f;
                _prevPinchDistance = GetTwoPointerDistance();
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            _activePointers[eventData.pointerId] = eventData.position;

            if (_activePointers.Count >= 2)
            {
                float currDist = GetTwoPointerDistance();
                if (_prevPinchDistance > 1f)
                {
                    float denom = Mathf.Max(200f, Mathf.Min(Screen.width, Screen.height));
                    float normDelta = (currDist - _prevPinchDistance) / denom;
                    OnZoomDelta?.Invoke(normDelta * 2.4f);
                }
                _prevPinchDistance = currDist;
                return;
            }

            OnDragged?.Invoke(eventData.delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _activePointers.Remove(eventData.pointerId);

            if (_activePointers.Count < 2)
            {
                _prevPinchDistance = -1f;
            }

            if (_activePointers.Count == 0)
            {
                OnInteractionEnd?.Invoke();
            }
        }

        public void OnScroll(PointerEventData eventData)
        {
            if (Mathf.Abs(eventData.scrollDelta.y) > 0.001f)
            {
                OnZoomDelta?.Invoke(eventData.scrollDelta.y * 0.14f);
            }
        }

        private void OnDisable()
        {
            if (_activePointers.Count > 0)
            {
                _activePointers.Clear();
                _prevPinchDistance = -1f;
                OnInteractionEnd?.Invoke();
            }
        }

        private float GetTwoPointerDistance()
        {
            Vector2 first = Vector2.zero;
            Vector2 second = Vector2.zero;
            int idx = 0;
            foreach (KeyValuePair<int, Vector2> kvp in _activePointers)
            {
                if (idx == 0) first = kvp.Value;
                else if (idx == 1)
                {
                    second = kvp.Value;
                    break;
                }
                idx++;
            }
            return Vector2.Distance(first, second);
        }
    }
}
