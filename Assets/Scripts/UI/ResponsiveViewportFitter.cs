using System;
using UnityEngine;

namespace NyawangSunda.UI
{
    public enum ViewportOrientationMode
    {
        Auto = 0,
        Portrait = 1,
        Landscape = 2
    }

    /// <summary>
    /// Enforces smartphone aspect ratio (412x917 in Portrait, 917x412 in Landscape when enabled)
    /// across Editor, Desktop, and mobile devices, keeping the center unobstructed for camera feeds.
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
        private bool _allowLandscape;
        private ViewportOrientationMode _orientationMode = ViewportOrientationMode.Auto;
        private bool _isLandscapeActive;
        private DeviceOrientation _lastDeviceOrientation = DeviceOrientation.Unknown;

        public bool AllowLandscapeOrientation => _allowLandscape;
        public ViewportOrientationMode OrientationMode => _orientationMode;
        public bool IsLandscapeActive => _isLandscapeActive;

        public event Action<bool> OnOrientationChanged;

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
            DeviceOrientation devOrient = Application.isPlaying ? Input.deviceOrientation : DeviceOrientation.Unknown;
            bool deviceChanged = _allowLandscape && _orientationMode == ViewportOrientationMode.Auto &&
                                 devOrient != _lastDeviceOrientation && IsConcreteDeviceOrientation(devOrient);

            if (Screen.width != _lastWidth ||
                Screen.height != _lastHeight ||
                deviceChanged ||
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

        public void SetAllowLandscape(bool allowLandscape, ViewportOrientationMode mode = ViewportOrientationMode.Auto)
        {
            _allowLandscape = allowLandscape;
            _orientationMode = allowLandscape ? mode : ViewportOrientationMode.Portrait;
            ApplyFit();
        }

        public void SetOrientationMode(ViewportOrientationMode mode)
        {
            _orientationMode = mode;
            ApplyFit();
        }

        public void ForceRefresh()
        {
            ApplyFit();
        }

        private static bool IsConcreteDeviceOrientation(DeviceOrientation o)
        {
            return o == DeviceOrientation.Portrait ||
                   o == DeviceOrientation.PortraitUpsideDown ||
                   o == DeviceOrientation.LandscapeLeft ||
                   o == DeviceOrientation.LandscapeRight;
        }

        private bool ResolveShouldBeLandscape()
        {
            if (!_allowLandscape) return false;
            if (_orientationMode == ViewportOrientationMode.Landscape) return true;
            if (_orientationMode == ViewportOrientationMode.Portrait) return false;

            // Auto mode: prioritize real phone accelerometer when playing on mobile/sensor devices,
            // otherwise follow native screen dimensions when non-framed mobile window is rotated.
            if (Application.isPlaying)
            {
                DeviceOrientation d = Input.deviceOrientation;
                if (d == DeviceOrientation.LandscapeLeft || d == DeviceOrientation.LandscapeRight)
                {
                    _lastDeviceOrientation = d;
                    return true;
                }
                if (d == DeviceOrientation.Portrait || d == DeviceOrientation.PortraitUpsideDown)
                {
                    _lastDeviceOrientation = d;
                    return false;
                }

                if (_lastDeviceOrientation == DeviceOrientation.LandscapeLeft ||
                    _lastDeviceOrientation == DeviceOrientation.LandscapeRight)
                {
                    return true;
                }
                if (_lastDeviceOrientation == DeviceOrientation.Portrait ||
                    _lastDeviceOrientation == DeviceOrientation.PortraitUpsideDown)
                {
                    return false;
                }
            }

            if (Application.isMobilePlatform && !Application.isEditor)
            {
                return Screen.width > Screen.height;
            }

            // Desktop/Editor defaults Auto to Portrait phone framing unless explicitly switched to Landscape
            return false;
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

            bool prevLandscape = _isLandscapeActive;
            _isLandscapeActive = ResolveShouldBeLandscape();

            float targetRefW = _isLandscapeActive ? referenceHeight : referenceWidth;
            float targetRefH = _isLandscapeActive ? referenceWidth : referenceHeight;
            float targetAspect = targetRefW / Mathf.Max(1f, targetRefH);
            float parentW = parentSize.x;
            float parentH = parentSize.y;

            if ((!Application.isPlaying && Application.isBatchMode) || parentW <= 1f || parentH <= 1f)
            {
                viewportRoot.anchorMin = new Vector2(0.5f, 0.5f);
                viewportRoot.anchorMax = new Vector2(0.5f, 0.5f);
                viewportRoot.pivot = new Vector2(0.5f, 0.5f);
                viewportRoot.anchoredPosition = Vector2.zero;
                viewportRoot.sizeDelta = new Vector2(targetRefW, targetRefH);
                viewportRoot.localScale = Vector3.one;
                SetSurroundingPanels(0f, 0f, targetRefW, targetRefH, 1f, false);
                if (prevLandscape != _isLandscapeActive) OnOrientationChanged?.Invoke(_isLandscapeActive);
                return;
            }

            float parentAspect = parentW / parentH;
            bool forcePhoneAspect = _isLandscapeActive
                ? (Application.isEditor || !Application.isMobilePlatform || parentAspect < 1.75f || parentAspect > 2.6f)
                : (Application.isEditor || !Application.isMobilePlatform || parentAspect > 0.56f);

            float fitW;
            float fitH;
            float frameScale = 1f;
            bool framed;

            if (_isLandscapeActive)
            {
                fitW = targetRefW; // 917
                fitH = targetRefH; // 412
                bool exactAspect = Mathf.Abs(parentAspect - targetAspect) <= 0.015f;
                framed = !exactAspect || Application.isEditor || !Application.isMobilePlatform;
                float bezelFactor = framed ? 0.94f : 1f;
                frameScale = Mathf.Min(parentW / Mathf.Max(1f, fitW), parentH / Mathf.Max(1f, fitH)) * bezelFactor;
            }
            else if (forcePhoneAspect && Mathf.Abs(parentAspect - targetAspect) > 0.008f)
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

            if (prevLandscape != _isLandscapeActive)
            {
                OnOrientationChanged?.Invoke(_isLandscapeActive);
            }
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

            backdropLeft.anchorMin = new Vector2(0f, 0f);
            backdropLeft.anchorMax = new Vector2(0f, 1f);
            backdropLeft.pivot = new Vector2(0f, 0.5f);
            backdropLeft.anchoredPosition = Vector2.zero;
            backdropLeft.sizeDelta = new Vector2(sideW, 0f);

            backdropRight.anchorMin = new Vector2(1f, 0f);
            backdropRight.anchorMax = new Vector2(1f, 1f);
            backdropRight.pivot = new Vector2(1f, 0.5f);
            backdropRight.anchoredPosition = Vector2.zero;
            backdropRight.sizeDelta = new Vector2(sideW, 0f);

            backdropTop.anchorMin = new Vector2(0f, 1f);
            backdropTop.anchorMax = new Vector2(1f, 1f);
            backdropTop.pivot = new Vector2(0.5f, 1f);
            backdropTop.anchoredPosition = Vector2.zero;
            backdropTop.sizeDelta = new Vector2(0f, vertH);

            backdropBottom.anchorMin = new Vector2(0f, 0f);
            backdropBottom.anchorMax = new Vector2(1f, 0f);
            backdropBottom.pivot = new Vector2(0.5f, 0f);
            backdropBottom.anchoredPosition = Vector2.zero;
            backdropBottom.sizeDelta = new Vector2(0f, vertH);
        }
    }
}
