using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    /// <summary>
    /// Easing curves and coroutine helpers modeled after Android Material 3 motion
    /// (Emphasized Decelerate / Accelerate) and Figma Smart Animate springs.
    /// Uses unscaledDeltaTime so UI glides smoothly even if timeScale varies.
    /// </summary>
    public static class NyawangUIAnimator
    {
        public static float CubicBezierY(float t, float x1, float y1, float x2, float y2)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;

            // Solve x(u) = t with 6 Newton-Raphson iterations, then evaluate y(u)
            float u = t;
            float ax = 3f * x1 - 3f * x2 + 1f;
            float bx = 3f * x2 - 6f * x1;
            float cx = 3f * x1;

            for (int i = 0; i < 6; i++)
            {
                float xEst = ((ax * u + bx) * u + cx) * u - t;
                float dx = (3f * ax * u + 2f * bx) * u + cx;
                if (Mathf.Abs(dx) < 1e-5f) break;
                u = Mathf.Clamp01(u - xEst / dx);
            }

            float ay = 3f * y1 - 3f * y2 + 1f;
            float by = 3f * y2 - 6f * y1;
            float cy = 3f * y1;
            return ((ay * u + by) * u + cy) * u;
        }

        /// <summary>
        /// Material 3 Emphasized Decelerate: rapid initial responsiveness settling into a silky tail.
        /// </summary>
        public static float EmphasizedDecelerate(float t)
        {
            return CubicBezierY(t, 0.05f, 0.70f, 0.10f, 1.00f);
        }

        /// <summary>
        /// Material 3 Emphasized Accelerate: brisk departure for closing sheets/dialogs.
        /// </summary>
        public static float EmphasizedAccelerate(float t)
        {
            return CubicBezierY(t, 0.30f, 0.00f, 0.80f, 0.15f);
        }

        public static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float EaseOutQuint(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - inv * inv * inv * inv * inv;
        }

        public static float EaseInOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        public static float EaseOutBack(float t, float overshoot = 1.15f)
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
                float ease = useBackEase ? EaseOutBack(n, 0.95f) : EmphasizedDecelerate(n);
                float alphaEase = EaseOutCubic(Mathf.Clamp01(n * 1.18f));
                if (group != null) group.alpha = Mathf.Lerp(fromAlpha, toAlpha, alphaEase);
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
                float sEase = useBackEase ? EaseOutBack(n, 1.05f) : EmphasizedDecelerate(n);
                float aEase = EaseOutCubic(Mathf.Clamp01(n * 1.25f));
                if (group != null) group.alpha = Mathf.Lerp(fromAlpha, toAlpha, aEase);
                if (target != null) target.localScale = Vector3.one * Mathf.LerpUnclamped(fromScale, toScale, sEase);
                yield return null;
            }

            if (group != null) group.alpha = toAlpha;
            if (target != null) target.localScale = Vector3.one * toScale;
        }

        public static IEnumerator AnimateCardSpringIn(
            RectTransform target,
            CanvasGroup group,
            Vector2 fromPos,
            Vector2 toPos,
            float duration,
            float delay = 0f,
            float startScale = 0.94f)
        {
            if (group != null) group.alpha = 0f;
            if (target != null)
            {
                target.anchoredPosition = fromPos;
                target.localScale = Vector3.one * startScale;
            }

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
                float posEase = EmphasizedDecelerate(n);
                float scaleEase = EaseOutBack(n, 0.85f);
                float alphaEase = EaseOutCubic(Mathf.Clamp01(n * 1.35f));

                if (group != null) group.alpha = alphaEase;
                if (target != null)
                {
                    target.anchoredPosition = Vector2.LerpUnclamped(fromPos, toPos, posEase);
                    target.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, scaleEase);
                }
                yield return null;
            }

            if (group != null) group.alpha = 1f;
            if (target != null)
            {
                target.anchoredPosition = toPos;
                target.localScale = Vector3.one;
            }
        }
    }
}
