using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    /// <summary>
    /// Easing functions & coroutine helpers matching Figma Smart Animate / motion curves.
    /// Safe against inactive objects and uses unscaledDeltaTime so UI remains snappy.
    /// </summary>
    public static class NyawangUIAnimator
    {
        public static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float EaseInOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        /// <summary>
        /// Approximates Figma cubic-bezier(0.7, -0.4, 0.4, 1.4) / crisp springy overshoot.
        /// </summary>
        public static float EaseOutBack(float t, float overshoot = 1.35f)
        {
            t = Mathf.Clamp01(t);
            float t1 = t - 1f;
            return 1f + (overshoot + 1f) * t1 * t1 * t1 + overshoot * t1 * t1;
        }

        public static CanvasGroup EnsureCanvasGroup(GameObject go)
        {
            if (go == null) return null;
            CanvasGroup cg = go.GetComponent<CanvasGroup>();
            if (cg == null) cg = go.AddComponent<CanvasGroup>();
            return cg;
        }

        public static IEnumerator AnimateFadeSlide(
            RectTransform target,
            CanvasGroup group,
            float fromAlpha,
            float toAlpha,
            Vector2 fromOffset,
            Vector2 toOffset,
            float duration,
            float delay = 0f,
            bool useBackEase = false,
            Action onComplete = null)
        {
            if (group != null) group.alpha = fromAlpha;
            if (target != null) target.anchoredPosition = fromOffset;

            if (delay > 0f)
            {
                float d = 0f;
                while (d < delay)
                {
                    d += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            float elapsed = 0f;
            float dur = Mathf.Max(0.01f, duration);
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(elapsed / dur);
                float ease = useBackEase ? EaseOutBack(n, 1.1f) : EaseOutCubic(n);
                float alphaEase = EaseOutCubic(n);
                if (group != null) group.alpha = Mathf.LerpUnclamped(fromAlpha, toAlpha, alphaEase);
                if (target != null) target.anchoredPosition = Vector2.LerpUnclamped(fromOffset, toOffset, ease);
                yield return null;
            }

            if (group != null) group.alpha = toAlpha;
            if (target != null) target.anchoredPosition = toOffset;
            onComplete?.Invoke();
        }

        public static IEnumerator AnimateScaleFade(
            RectTransform target,
            CanvasGroup group,
            float fromScale,
            float toScale,
            float fromAlpha,
            float toAlpha,
            float duration,
            float delay = 0f,
            bool useBackEase = true)
        {
            if (group != null) group.alpha = fromAlpha;
            if (target != null) target.localScale = Vector3.one * fromScale;

            if (delay > 0f)
            {
                float d = 0f;
                while (d < delay)
                {
                    d += Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            float elapsed = 0f;
            float dur = Mathf.Max(0.01f, duration);
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(elapsed / dur);
                float sEase = useBackEase ? EaseOutBack(n, 1.25f) : EaseOutCubic(n);
                float aEase = EaseOutCubic(n);
                if (group != null) group.alpha = Mathf.Lerp(fromAlpha, toAlpha, aEase);
                if (target != null) target.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, toScale, sEase);
                yield return null;
            }

            if (group != null) group.alpha = toAlpha;
            if (target != null) target.localScale = Vector3.one * toScale;
        }
    }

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
            if (_rt != null) _rt.localScale = _baseScale;
            ApplyVisualState();
        }

        private void Update()
        {
            if (_rt == null) return;
            float goal = _isPressed ? pressScale : (_isHovered ? hoverScale : 1f);
            if (Mathf.Abs(_currentScale - goal) > 0.0005f)
            {
                _currentScale = Mathf.Lerp(_currentScale, goal, Time.unscaledDeltaTime * lerpSpeed);
                _rt.localScale = _baseScale * _currentScale;
            }
            else if (Mathf.Abs(_currentScale - goal) > 0f)
            {
                _currentScale = goal;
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

    /// <summary>
    /// Gentle looping pulse or float animation (used on notification badge, CTA arrow, rotate hint).
    /// </summary>
    public sealed class NyawangIdleMotion : MonoBehaviour
    {
        public enum MotionKind { ScalePulse, HorizontalNudge, VerticalFloat }

        [SerializeField] private MotionKind kind = MotionKind.ScalePulse;
        [SerializeField] private float amplitude = 0.08f;
        [SerializeField] private float speed = 3.2f;

        private RectTransform _rt;
        private Vector2 _basePos;
        private Vector3 _baseScale = Vector3.one;
        private bool _captured;

        public void Configure(MotionKind motionKind, float motionAmplitude, float motionSpeed)
        {
            kind = motionKind;
            amplitude = motionAmplitude;
            speed = motionSpeed;
            CaptureBase();
        }

        private void OnEnable()
        {
            CaptureBase();
        }

        private void CaptureBase()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_rt != null && !_captured)
            {
                _basePos = _rt.anchoredPosition;
                _baseScale = _rt.localScale;
                _captured = true;
            }
        }

        private void Update()
        {
            if (_rt == null) return;
            float wave = Mathf.Sin(Time.unscaledTime * speed);
            switch (kind)
            {
                case MotionKind.ScalePulse:
                    float s = 1f + Mathf.Max(0f, wave) * amplitude;
                    _rt.localScale = _baseScale * s;
                    break;
                case MotionKind.HorizontalNudge:
                    _rt.anchoredPosition = _basePos + new Vector2(wave * amplitude, 0f);
                    break;
                case MotionKind.VerticalFloat:
                    _rt.anchoredPosition = _basePos + new Vector2(0f, wave * amplitude);
                    break;
            }
        }
    }
}
