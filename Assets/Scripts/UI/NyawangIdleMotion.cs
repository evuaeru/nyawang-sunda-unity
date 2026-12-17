using UnityEngine;

namespace NyawangSunda.UI
{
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
