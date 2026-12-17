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
}
