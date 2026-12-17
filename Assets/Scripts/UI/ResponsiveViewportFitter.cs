using UnityEngine;

namespace NyawangSunda.UI
{
    /// <summary>
    /// Enforces a genuine smartphone portrait aspect ratio (412x917) in Editor, Desktop, and wide screens,
    /// framing the viewport cleanly with 4 surrounding panels so the center stays open for Vuforia ARCamera.
    /// </summary>
    [ExecuteAlways]
    public class ResponsiveViewportFitter : MonoBehaviour
    {
        [SerializeField] private RectTransform viewportRoot;
        [SerializeField] private GameObject desktopBackdrop;
        [SerializeField] private RectTransform backdropLeft;
        [SerializeField] private RectTransform backdropRight;
        [SerializeField] private RectTransform backdropTop;
        [SerializeField] private RectTransform backdropBottom;
        [SerializeField] private RectTransform phoneFrameBorder;
        [SerializeField] private float referenceWidth = 412f;
        [SerializeField] private float referenceHeight = 917f;

        private int _lastWidth = -1;
        private int _lastHeight = -1;
        private Vector2 _lastParentSize = new Vector2(-1f, -1f);

        private void OnEnable()
        {
            ApplyFit();
        }

        private void OnRectTransformDimensionsChange()
        {
            ApplyFit();
        }

        private void Update()
        {
            Vector2 parentSize = GetParentSize();
            if (Screen.width != _lastWidth ||
                Screen.height != _lastHeight ||
                (parentSize - _lastParentSize).sqrMagnitude > 0.01f)
            {
                ApplyFit();
            }
        }

        public void Configure(RectTransform targetViewport, GameObject backdrop)
        {
            viewportRoot = targetViewport;
            desktopBackdrop = backdrop;
            ApplyFit();
        }

        public void ConfigureFramePanels(
            RectTransform left,
            RectTransform right,
            RectTransform top,
            RectTransform bottom,
            RectTransform frameBorder)
        {
            backdropLeft = left;
            backdropRight = right;
            backdropTop = top;
            backdropBottom = bottom;
            phoneFrameBorder = frameBorder;
            ApplyFit();
        }

        public void ForceRefresh()
        {
            ApplyFit();
        }

        private Vector2 GetParentSize()
        {
            if (viewportRoot != null && viewportRoot.parent is RectTransform p)
            {
                return p.rect.size;
            }
            return Vector2.zero;
        }

        private void ApplyFit()
        {
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            Vector2 parentSize = GetParentSize();
            _lastParentSize = parentSize;

            if (viewportRoot == null)
            {
                return;
            }

            float targetAspect = referenceWidth / Mathf.Max(1f, referenceHeight);
            float parentW = parentSize.x;
            float parentH = parentSize.y;

            if ((!Application.isPlaying && Application.isBatchMode) || parentW <= 1f || parentH <= 1f)
            {
                viewportRoot.anchorMin = new Vector2(0.5f, 0.5f);
                viewportRoot.anchorMax = new Vector2(0.5f, 0.5f);
                viewportRoot.pivot = new Vector2(0.5f, 0.5f);
                viewportRoot.anchoredPosition = Vector2.zero;
                viewportRoot.sizeDelta = new Vector2(referenceWidth, referenceHeight);
                viewportRoot.localScale = Vector3.one;
                SetSurroundingPanels(0f, 0f, referenceWidth, referenceHeight, 1f, false);
                return;
            }

            float parentAspect = parentW / parentH;
            bool forcePhoneAspect = Application.isEditor || !Application.isMobilePlatform || parentAspect > 0.56f;

            float fitW;
            float fitH;
            float frameScale = 1f;
            bool framed;

            if (forcePhoneAspect && Mathf.Abs(parentAspect - targetAspect) > 0.008f)
            {
                framed = true;
                if (parentAspect > targetAspect)
                {
                    fitH = parentH;
                    fitW = fitH * targetAspect;
                    // On wide desktop/tablet aspect ratios, reserve a 12px outer bezel around all 4 edges
                    // via uniform scale so PhoneFrameBorder never clips while keeping inner 412x917 layout unclipped.
                    if (parentAspect > 0.65f && parentH > 120f)
                    {
                        frameScale = Mathf.Clamp((parentH - 24f) / parentH, 0.85f, 1f);
                    }
                }
                else
                {
                    fitW = parentW;
                    fitH = fitW / targetAspect;
                }
            }
            else
            {
                framed = false;
                fitW = parentW;
                fitH = parentH;
            }

            viewportRoot.anchorMin = new Vector2(0.5f, 0.5f);
            viewportRoot.anchorMax = new Vector2(0.5f, 0.5f);
            viewportRoot.pivot = new Vector2(0.5f, 0.5f);
            viewportRoot.anchoredPosition = Vector2.zero;
            viewportRoot.sizeDelta = new Vector2(fitW, fitH);
            viewportRoot.localScale = new Vector3(frameScale, frameScale, 1f);

            SetSurroundingPanels(parentW, parentH, fitW, fitH, frameScale, framed);
        }

        private void SetSurroundingPanels(float parentW, float parentH, float fitW, float fitH, float frameScale, bool framed)
        {
            if (desktopBackdrop != null)
            {
                desktopBackdrop.SetActive(framed);
            }

            if (phoneFrameBorder != null)
            {
                phoneFrameBorder.gameObject.SetActive(framed);
                if (framed)
                {
                    phoneFrameBorder.anchorMin = new Vector2(0.5f, 0.5f);
                    phoneFrameBorder.anchorMax = new Vector2(0.5f, 0.5f);
                    phoneFrameBorder.pivot = new Vector2(0.5f, 0.5f);
                    phoneFrameBorder.anchoredPosition = Vector2.zero;
                    phoneFrameBorder.sizeDelta = new Vector2(fitW + 8f, fitH + 8f);
                    phoneFrameBorder.localScale = new Vector3(frameScale, frameScale, 1f);
                }
            }

            if (backdropLeft == null || backdropRight == null || backdropTop == null || backdropBottom == null)
            {
                return;
            }

            if (!framed)
            {
                backdropLeft.gameObject.SetActive(false);
                backdropRight.gameObject.SetActive(false);
                backdropTop.gameObject.SetActive(false);
                backdropBottom.gameObject.SetActive(false);
                return;
            }

            float visualW = fitW * frameScale;
            float visualH = fitH * frameScale;
            float sideW = Mathf.Max(0f, (parentW - visualW) * 0.5f);
            float vertH = Mathf.Max(0f, (parentH - visualH) * 0.5f);

            backdropLeft.gameObject.SetActive(sideW > 0.5f);
            backdropRight.gameObject.SetActive(sideW > 0.5f);
            backdropTop.gameObject.SetActive(vertH > 0.5f);
            backdropBottom.gameObject.SetActive(vertH > 0.5f);

            if (backdropLeft.childCount > 0)
            {
                backdropLeft.GetChild(0).gameObject.SetActive(sideW >= 150f);
            }

            // Left strip
            backdropLeft.anchorMin = new Vector2(0f, 0f);
            backdropLeft.anchorMax = new Vector2(0f, 1f);
            backdropLeft.pivot = new Vector2(0f, 0.5f);
            backdropLeft.anchoredPosition = Vector2.zero;
            backdropLeft.sizeDelta = new Vector2(sideW, 0f);

            // Right strip
            backdropRight.anchorMin = new Vector2(1f, 0f);
            backdropRight.anchorMax = new Vector2(1f, 1f);
            backdropRight.pivot = new Vector2(1f, 0.5f);
            backdropRight.anchoredPosition = Vector2.zero;
            backdropRight.sizeDelta = new Vector2(sideW, 0f);

            // Top strip
            backdropTop.anchorMin = new Vector2(0f, 1f);
            backdropTop.anchorMax = new Vector2(1f, 1f);
            backdropTop.pivot = new Vector2(0.5f, 1f);
            backdropTop.anchoredPosition = Vector2.zero;
            backdropTop.sizeDelta = new Vector2(0f, vertH);

            // Bottom strip
            backdropBottom.anchorMin = new Vector2(0f, 0f);
            backdropBottom.anchorMax = new Vector2(1f, 0f);
            backdropBottom.pivot = new Vector2(0.5f, 0f);
            backdropBottom.anchoredPosition = Vector2.zero;
            backdropBottom.sizeDelta = new Vector2(0f, vertH);
        }
    }
}
