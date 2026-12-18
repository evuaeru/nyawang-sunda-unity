using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public enum TutorialTargetScreen
    {
        Home,
        Camera,
        ARResult
    }

    public sealed class TutorialOverlayController : MonoBehaviour
    {
        [Serializable]
        private struct StepSpec
        {
            public TutorialTargetScreen screen;
            public string body;
            public float tooltipCenterX;
            public float tooltipTopY;
            public float tooltipWidth;
            public float tooltipHeight;
            public bool useSlideUpMotion;
            public float spotlightPadding;
            public bool circularCutout;
            public float cornerRadiusPx;
            public bool showNextArrow;
            public bool allowTapSpotlightToAdvance;
        }

        [Header("Core Tooltip Controls")]
        [SerializeField] private TMP_Text stepCounterText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private RectTransform tooltipBoxRect;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text nextButtonText;
        [SerializeField] private Button skipButton;
        [SerializeField] private RectTransform nextArrowRect;

        [Header("GPU SDF Spotlight Cutout")]
        [SerializeField] private Image spotlightOverlayImage;
        [SerializeField] private Button spotlightTapButton;

        [Header("Live Target Rects in PhoneViewport")]
        [SerializeField] private RectTransform targetScanCenter;
        [SerializeField] private RectTransform targetCameraShutter;
        [SerializeField] private RectTransform targetARResultBack;
        [SerializeField] private RectTransform targetHomeKoleksi;
        [SerializeField] private RectTransform targetHomeCaraPakai;

        private static readonly int PropViewportSizePx = Shader.PropertyToID("_ViewportSizePx");
        private static readonly int PropHoleCenterPx = Shader.PropertyToID("_HoleCenterPx");
        private static readonly int PropHoleHalfSizePx = Shader.PropertyToID("_HoleHalfSizePx");
        private static readonly int PropHoleCornerRadiusPx = Shader.PropertyToID("_HoleCornerRadiusPx");
        private static readonly int PropRimColor = Shader.PropertyToID("_RimColor");
        private static readonly int PropRimWidthPx = Shader.PropertyToID("_RimWidthPx");
        private static readonly int PropEdgeFeatherPx = Shader.PropertyToID("_EdgeFeatherPx");
        private static readonly int PropHasHole = Shader.PropertyToID("_HasHole");

        private StepSpec[] _steps;
        private int _currentStep;
        private Coroutine _stepAnimCo;
        private RectTransform _overlayRt;
        private Material _runtimeSpotlightMat;
        private Image _tooltipGlowImage;

        private bool _hasAnimatedHoleInitialized;
        private Vector2 _curHoleCenter;
        private Vector2 _velHoleCenter;
        private Vector2 _curHoleHalfSize;
        private Vector2 _velHoleHalfSize;
        private float _curCornerRadius;
        private float _velCornerRadius;
        private float _curHasHole;
        private float _velHasHole;

        public int CurrentStep => _currentStep;
        public int TotalSteps => _steps != null ? _steps.Length : 0;

        public event Action OnTutorialCompleted;
        public event Action<TutorialTargetScreen> OnScreenContextRequired;

        public void Configure(
            TMP_Text stepTxt,
            TMP_Text titleTxt,
            TMP_Text bodyTxt,
            RectTransform boxRt,
            Button nextBtn,
            TMP_Text nextTxt,
            Button skipBtn)
        {
            stepCounterText = stepTxt;
            titleText = titleTxt;
            bodyText = bodyTxt;
            tooltipBoxRect = boxRt;
            nextButton = nextBtn;
            nextButtonText = nextTxt;
            skipButton = skipBtn;
        }

        public void ConfigureSpotlight(
            Image dimOverlayImg,
            Button spotlightBtn,
            RectTransform nextArrow,
            RectTransform scanCenterTarget,
            RectTransform cameraShutterTarget,
            RectTransform arBackTarget,
            RectTransform koleksiCardTarget,
            RectTransform caraPakaiCardTarget)
        {
            spotlightOverlayImage = dimOverlayImg;
            spotlightTapButton = spotlightBtn;
            nextArrowRect = nextArrow;
            targetScanCenter = scanCenterTarget;
            targetCameraShutter = cameraShutterTarget;
            targetARResultBack = arBackTarget;
            targetHomeKoleksi = koleksiCardTarget;
            targetHomeCaraPakai = caraPakaiCardTarget;
        }

        private void Awake()
        {
            _overlayRt = GetComponent<RectTransform>();
            EnsureStepData();
            EnsureRuntimeMaterial();
            if (nextButton != null) nextButton.onClick.AddListener(AdvanceStep);
            if (skipButton != null) skipButton.onClick.AddListener(CompleteTutorial);
            if (spotlightTapButton != null) spotlightTapButton.onClick.AddListener(AdvanceStep);
        }

        private void OnDestroy()
        {
            if (_runtimeSpotlightMat != null)
            {
                if (Application.isPlaying) Destroy(_runtimeSpotlightMat);
                else DestroyImmediate(_runtimeSpotlightMat);
                _runtimeSpotlightMat = null;
            }
        }

        private void EnsureRuntimeMaterial()
        {
            if (spotlightOverlayImage == null) return;
            if (_runtimeSpotlightMat == null)
            {
                if (spotlightOverlayImage.material != null && spotlightOverlayImage.material.HasProperty(PropHoleCenterPx))
                {
                    _runtimeSpotlightMat = new Material(spotlightOverlayImage.material);
                }
                else
                {
                    Shader s = Shader.Find("Nyawang/TutorialSpotlightOverlay");
                    if (s != null) _runtimeSpotlightMat = new Material(s);
                }
                if (_runtimeSpotlightMat != null)
                {
                    spotlightOverlayImage.material = _runtimeSpotlightMat;
                }
            }
        }

        private void EnsureStepData()
        {
            if (_steps != null && _steps.Length == 7) return;
            _steps = new[]
            {
                // 1: homescreen tutor 1 - Intro
                new StepSpec
                {
                    screen = TutorialTargetScreen.Home,
                    body = "Selamat datang di Nyawang Sunda...\nIkuti tutorial untuk mengetahui fitur yang ada...",
                    tooltipCenterX = 0f,
                    tooltipTopY = 667f,
                    tooltipWidth = 332f,
                    tooltipHeight = 76f,
                    useSlideUpMotion = false,
                    spotlightPadding = 0f,
                    circularCutout = false,
                    cornerRadiusPx = 0f,
                    showNextArrow = true,
                    allowTapSpotlightToAdvance = false
                },
                // 2: homescreen tutor 2 - Circular cutout around center Taskbar Scan
                new StepSpec
                {
                    screen = TutorialTargetScreen.Home,
                    body = "Tekan untuk melakukan scan kartu budaya dengan AR secara langsung",
                    tooltipCenterX = 0f,
                    tooltipTopY = 667f,
                    tooltipWidth = 332f,
                    tooltipHeight = 76f,
                    useSlideUpMotion = false,
                    spotlightPadding = 7f,
                    circularCutout = true,
                    cornerRadiusPx = 40f,
                    showNextArrow = true,
                    allowTapSpotlightToAdvance = true
                },
                // 3: CAMERA tutor - Circular cutout around Camera Shutter
                new StepSpec
                {
                    screen = TutorialTargetScreen.Camera,
                    body = "Arahkan kamera pada kartu yang ingin scan, lalu potret dengan menekan tombol kamera...",
                    tooltipCenterX = 0f,
                    tooltipTopY = 682f,
                    tooltipWidth = 332f,
                    tooltipHeight = 76f,
                    useSlideUpMotion = false,
                    spotlightPadding = 7f,
                    circularCutout = true,
                    cornerRadiusPx = 40f,
                    showNextArrow = true,
                    allowTapSpotlightToAdvance = true
                },
                // 4: AR Result - Circular cutout locked precisely on Back button
                new StepSpec
                {
                    screen = TutorialTargetScreen.ARResult,
                    body = "3D AR mu telah muncul, silahkan scroll bar dibawah untuk melihat deskripsi, lalu tekan tombol dikiri atas jika ingin kembali",
                    tooltipCenterX = 0f,
                    tooltipTopY = 246f,
                    tooltipWidth = 332f,
                    tooltipHeight = 92f,
                    useSlideUpMotion = false,
                    spotlightPadding = 6f,
                    circularCutout = true,
                    cornerRadiusPx = 22f,
                    showNextArrow = true,
                    allowTapSpotlightToAdvance = true
                },
                // 5: homescreen 3 - Koleksi Budaya card rounded cutout
                new StepSpec
                {
                    screen = TutorialTargetScreen.Home,
                    body = "Kemudian kamu bisa mengecek semua kartu yang telah di scan pada koleksi budaya",
                    tooltipCenterX = 0f,
                    tooltipTopY = 334f,
                    tooltipWidth = 332f,
                    tooltipHeight = 76f,
                    useSlideUpMotion = true,
                    spotlightPadding = 4f,
                    circularCutout = false,
                    cornerRadiusPx = 17f,
                    showNextArrow = true,
                    allowTapSpotlightToAdvance = true
                },
                // 6: homescreen 4 - Cara Pakai card rounded cutout
                new StepSpec
                {
                    screen = TutorialTargetScreen.Home,
                    body = "Tekan cara pakai untuk melihat panduan scan AR",
                    tooltipCenterX = 0f,
                    tooltipTopY = 334f,
                    tooltipWidth = 332f,
                    tooltipHeight = 76f,
                    useSlideUpMotion = false,
                    spotlightPadding = 4f,
                    circularCutout = false,
                    cornerRadiusPx = 17f,
                    showNextArrow = true,
                    allowTapSpotlightToAdvance = true
                },
                // 7: homescreen 5 - Finish
                new StepSpec
                {
                    screen = TutorialTargetScreen.Home,
                    body = "Tutorial selesai, silahkan melanjutkan eksplorasi. Terimakasih....",
                    tooltipCenterX = 0f,
                    tooltipTopY = 667f,
                    tooltipWidth = 332f,
                    tooltipHeight = 76f,
                    useSlideUpMotion = false,
                    spotlightPadding = 0f,
                    circularCutout = false,
                    cornerRadiusPx = 0f,
                    showNextArrow = false,
                    allowTapSpotlightToAdvance = false
                }
            };
        }

        public void BeginTutorial()
        {
            EnsureStepData();
            EnsureRuntimeMaterial();
            _hasAnimatedHoleInitialized = false;
            _currentStep = 0;
            gameObject.SetActive(true);
            ApplyStep(_currentStep);
        }

        public void AdvanceStep()
        {
            EnsureStepData();
            _currentStep++;
            if (_currentStep >= _steps.Length)
            {
                CompleteTutorial();
                return;
            }
            ApplyStep(_currentStep);
        }

        private void CompleteTutorial()
        {
            if (_stepAnimCo != null) StopCoroutine(_stepAnimCo);
            gameObject.SetActive(false);
            OnTutorialCompleted?.Invoke();
        }

        private void LateUpdate()
        {
            if (!gameObject.activeInHierarchy || _steps == null || _currentStep < 0 || _currentStep >= _steps.Length)
                return;

            if (nextArrowRect != null && nextArrowRect.gameObject.activeInHierarchy)
            {
                float nudge = Mathf.Sin(Time.unscaledTime * 5.2f) * 2.6f;
                nextArrowRect.anchoredPosition = new Vector2(-16f + nudge, 12f);
            }

            if (tooltipBoxRect != null)
            {
                if (_tooltipGlowImage == null)
                {
                    Transform g = tooltipBoxRect.Find("TooltipGlow");
                    if (g != null) _tooltipGlowImage = g.GetComponent<Image>();
                }
                if (_tooltipGlowImage != null)
                {
                    RectTransform gRt = _tooltipGlowImage.rectTransform;
                    if (_tooltipGlowImage.material != null && _tooltipGlowImage.material.HasProperty("_GlowSpreadPx"))
                    {
                        _tooltipGlowImage.material.SetVector("_QuadSizePx", new Vector4(gRt.rect.width > 1f ? gRt.rect.width : 400f, gRt.rect.height > 1f ? gRt.rect.height : 144f, 0f, 0f));
                        _tooltipGlowImage.material.SetVector("_InnerSizePx", new Vector4(tooltipBoxRect.rect.width > 1f ? tooltipBoxRect.rect.width : 332f, tooltipBoxRect.rect.height > 1f ? tooltipBoxRect.rect.height : 76f, 0f, 0f));
                    }
                    Color c = _tooltipGlowImage.color;
                    c.a = 0.80f + 0.14f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.3f));
                    _tooltipGlowImage.color = c;
                }
            }

            UpdateSpotlightLive(_currentStep, _steps[_currentStep], false);
        }

        private void ApplyStep(int index)
        {
            StepSpec step = _steps[index];
            OnScreenContextRequired?.Invoke(step.screen);

            bool isLastStep = index >= _steps.Length - 1;
            if (stepCounterText != null) stepCounterText.text = $"{index + 1}/{_steps.Length}";
            if (titleText != null) titleText.gameObject.SetActive(false);
            if (bodyText != null) bodyText.text = step.body;
            if (nextButtonText != null) nextButtonText.text = isLastStep ? "Selesai" : "";
            if (nextButton != null)
            {
                RectTransform nextRt = nextButton.GetComponent<RectTransform>();
                if (nextRt != null)
                {
                    nextRt.sizeDelta = new Vector2(isLastStep ? 68f : 36f, 32f);
                }
            }
            if (nextArrowRect != null) nextArrowRect.gameObject.SetActive(!isLastStep && step.showNextArrow);

            UpdateSpotlightLive(index, step, !_hasAnimatedHoleInitialized);

            if (tooltipBoxRect != null)
            {
                tooltipBoxRect.sizeDelta = new Vector2(step.tooltipWidth, step.tooltipHeight);
                Vector2 targetPos = new Vector2(step.tooltipCenterX, -step.tooltipTopY);
                CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(tooltipBoxRect.gameObject);

                if (Application.isPlaying && gameObject.activeInHierarchy)
                {
                    if (_stepAnimCo != null) StopCoroutine(_stepAnimCo);
                    Vector2 startPos = step.useSlideUpMotion
                        ? new Vector2(step.tooltipCenterX, -(step.tooltipTopY + 34f))
                        : new Vector2(step.tooltipCenterX, -(step.tooltipTopY + 12f));
                    _stepAnimCo = StartCoroutine(NyawangUIAnimator.AnimateCardSpringIn(
                        tooltipBoxRect, cg, startPos, targetPos, 0.34f, 0f, 0.96f));
                }
                else
                {
                    if (cg != null) cg.alpha = 1f;
                    tooltipBoxRect.anchoredPosition = targetPos;
                }
            }
        }

        private void UpdateSpotlightLive(int stepIndex, StepSpec step, bool instant)
        {
            if (_overlayRt == null) _overlayRt = GetComponent<RectTransform>();
            if (_overlayRt == null) return;
            EnsureRuntimeMaterial();

            float fullW = _overlayRt.rect.width > 10f ? _overlayRt.rect.width : 412f;
            float fullH = _overlayRt.rect.height > 10f ? _overlayRt.rect.height : 917f;
            float halfW = fullW * 0.5f;
            float halfH = fullH * 0.5f;

            RectTransform target = stepIndex switch
            {
                1 => targetScanCenter,
                2 => targetCameraShutter,
                3 => targetARResultBack,
                4 => targetHomeKoleksi,
                5 => targetHomeCaraPakai,
                _ => null
            };

            bool targetActive = target != null && target.gameObject.activeInHierarchy;
            Vector2 desiredCenter = new Vector2(halfW, halfH);
            Vector2 desiredHalfSize = new Vector2(20f, 20f);
            float desiredRadius = 20f;
            float desiredHasHole = 0f;

            if (targetActive)
            {
                Canvas.ForceUpdateCanvases();
                Vector3[] corners = new Vector3[4];
                target.GetWorldCorners(corners);
                Vector2 bl = _overlayRt.InverseTransformPoint(corners[0]);
                Vector2 tr = _overlayRt.InverseTransformPoint(corners[2]);

                // Convert local center-pivot coords to [0..fullW, 0..fullH] bottom-left origin matching UVs
                float xMin = bl.x + halfW - step.spotlightPadding;
                float xMax = tr.x + halfW + step.spotlightPadding;
                float yMin = bl.y + halfH - step.spotlightPadding;
                float yMax = tr.y + halfH + step.spotlightPadding;

                desiredCenter = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
                desiredHalfSize = new Vector2(Mathf.Max(4f, (xMax - xMin) * 0.5f), Mathf.Max(4f, (yMax - yMin) * 0.5f));
                desiredRadius = step.circularCutout
                    ? Mathf.Max(desiredHalfSize.x, desiredHalfSize.y)
                    : step.cornerRadiusPx;
                if (step.circularCutout)
                {
                    float r = Mathf.Max(desiredHalfSize.x, desiredHalfSize.y);
                    desiredHalfSize = new Vector2(r, r);
                    desiredRadius = r;
                }
                desiredHasHole = 1f;
            }

            if (instant || !Application.isPlaying)
            {
                _hasAnimatedHoleInitialized = true;
                _curHoleCenter = desiredCenter;
                _curHoleHalfSize = desiredHalfSize;
                _curCornerRadius = desiredRadius;
                _curHasHole = desiredHasHole;
                _velHoleCenter = Vector2.zero;
                _velHoleHalfSize = Vector2.zero;
                _velCornerRadius = 0f;
                _velHasHole = 0f;
            }
            else
            {
                // Snap rapidly onto moving screen transitions while smoothly morphing between steps
                float smooth = 0.055f;
                _curHoleCenter = Vector2.SmoothDamp(_curHoleCenter, desiredCenter, ref _velHoleCenter, smooth, Mathf.Infinity, Time.unscaledDeltaTime);
                _curHoleHalfSize = Vector2.SmoothDamp(_curHoleHalfSize, desiredHalfSize, ref _velHoleHalfSize, smooth, Mathf.Infinity, Time.unscaledDeltaTime);
                _curCornerRadius = Mathf.SmoothDamp(_curCornerRadius, desiredRadius, ref _velCornerRadius, smooth, Mathf.Infinity, Time.unscaledDeltaTime);
                _curHasHole = Mathf.SmoothDamp(_curHasHole, desiredHasHole, ref _velHasHole, 0.08f, Mathf.Infinity, Time.unscaledDeltaTime);
            }

            if (_runtimeSpotlightMat != null)
            {
                _runtimeSpotlightMat.SetVector(PropViewportSizePx, new Vector4(fullW, fullH, 0f, 0f));
                _runtimeSpotlightMat.SetVector(PropHoleCenterPx, new Vector4(_curHoleCenter.x, _curHoleCenter.y, 0f, 0f));
                _runtimeSpotlightMat.SetVector(PropHoleHalfSizePx, new Vector4(_curHoleHalfSize.x, _curHoleHalfSize.y, 0f, 0f));
                _runtimeSpotlightMat.SetFloat(PropHoleCornerRadiusPx, _curCornerRadius);
                _runtimeSpotlightMat.SetFloat(PropEdgeFeatherPx, 5.5f);
                _runtimeSpotlightMat.SetFloat(PropRimWidthPx, 16f);
                _runtimeSpotlightMat.SetFloat(PropHasHole, _curHasHole);

                float rimPulse = 0.36f + 0.14f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.5f));
                _runtimeSpotlightMat.SetColor(PropRimColor, new Color(1f, 0.96f, 0.78f, rimPulse));
            }

            if (spotlightTapButton != null)
            {
                spotlightTapButton.gameObject.SetActive(targetActive && step.allowTapSpotlightToAdvance);
                if (targetActive && step.allowTapSpotlightToAdvance)
                {
                    RectTransform tapRt = spotlightTapButton.GetComponent<RectTransform>();
                    tapRt.anchorMin = Vector2.zero;
                    tapRt.anchorMax = Vector2.zero;
                    tapRt.pivot = new Vector2(0.5f, 0.5f);
                    tapRt.anchoredPosition = desiredCenter;
                    tapRt.sizeDelta = desiredHalfSize * 2f;
                }
            }
        }
    }
}
