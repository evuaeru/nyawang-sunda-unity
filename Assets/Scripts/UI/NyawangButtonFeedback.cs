using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    /// <summary>
    /// Tactile hover & press micro-interaction for cards, buttons, pills, and taskbar items.
    /// </summary>
    public sealed class NyawangButtonFeedback : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private float hoverScale = 1.02f;
        [SerializeField] private float pressScale = 0.95f;
        [SerializeField] private float lerpSpeed = 16f;
        [SerializeField] private Image targetImage;
        [SerializeField] private Sprite defaultSprite;
        [SerializeField] private Sprite hoverSprite;
        [SerializeField] private bool invertOnHover;

        private RectTransform _rt;
        private Vector3 _baseScale = Vector3.one;
        private bool _isHovered;
        private bool _isPressed;
        private float _currentScale = 1f;
        private float _scaleVelocity;

        public void Configure(
            float hover = 1.02f,
            float press = 0.95f,
            Image img = null,
            Sprite normalSpr = null,
            Sprite hovSpr = null)
        {
            hoverScale = hover;
            pressScale = press;
            targetImage = img;
            defaultSprite = normalSpr;
            hoverSprite = hovSpr;
        }

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            if (_rt != null) _baseScale = _rt.localScale;
        }

        private void OnDisable()
        {
            _isHovered = false;
            _isPressed = false;
            _currentScale = 1f;
            _scaleVelocity = 0f;
            if (_rt != null) _rt.localScale = _baseScale;
            ApplyVisualState();
        }

        private void Update()
        {
            if (_rt == null) return;
            float goal = _isPressed ? pressScale : (_isHovered ? hoverScale : 1f);
            if (Mathf.Abs(_currentScale - goal) > 0.0004f || Mathf.Abs(_scaleVelocity) > 0.001f)
            {
                float smoothTime = _isPressed ? 0.055f : 0.085f;
                _currentScale = Mathf.SmoothDamp(
                    _currentScale,
                    goal,
                    ref _scaleVelocity,
                    smoothTime,
                    Mathf.Infinity,
                    Time.unscaledDeltaTime);
                _rt.localScale = _baseScale * _currentScale;
            }
            else if (Mathf.Abs(_currentScale - goal) > 0f)
            {
                _currentScale = goal;
                _scaleVelocity = 0f;
                _rt.localScale = _baseScale * _currentScale;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
            ApplyVisualState();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
            ApplyVisualState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            ApplyVisualState();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            ApplyVisualState();
        }

        private void ApplyVisualState()
        {
            if (targetImage != null && defaultSprite != null && hoverSprite != null)
            {
                bool activeHover = invertOnHover ? !(_isHovered || _isPressed) : (_isHovered || _isPressed);
                targetImage.sprite = activeHover ? hoverSprite : defaultSprite;
            }
        }
    }
}
