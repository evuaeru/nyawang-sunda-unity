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

        [Header("Spotlight Cutout Quads (Left/Right/Top/Bottom + Highlight Ring)")]
        [SerializeField] private RectTransform dimTop;
        [SerializeField] private RectTransform dimBottom;
        [SerializeField] private RectTransform dimLeft;
        [SerializeField] private RectTransform dimRight;
        [SerializeField] private RectTransform spotlightHighlightFrame;
        [SerializeField] private Button spotlightTapButton;

        [Header("Live Target Rects in PhoneViewport")]
        [SerializeField] private RectTransform targetScanCenter;
        [SerializeField] private RectTransform targetCameraShutter;
        [SerializeField] private RectTransform targetARResultBack;
        [SerializeField] private RectTransform targetHomeKoleksi;
        [SerializeField] private RectTransform targetHomeCaraPakai;

        private StepSpec[] _steps;
        private int _currentStep;
        private Coroutine _stepAnimCo;
        private RectTransform _overlayRt;
        private Image _tooltipGlowOuter;
        private Image _tooltipGlowInner;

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
            RectTransform top,
            RectTransform bottom,
            RectTransform left,
            RectTransform right,
            RectTransform highlightFrame,
            Button spotlightBtn,
            RectTransform nextArrow,
            RectTransform scanCenterTarget,
            RectTransform cameraShutterTarget,
            RectTransform arBackTarget,
            RectTransform koleksiCardTarget,
            RectTransform caraPakaiCardTarget)
        {
            dimTop = top;
            dimBottom = bottom;
            dimLeft = left;
            dimRight = right;
            spotlightHighlightFrame = highlightFrame;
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
            if (nextButton != null) nextButton.onClick.AddListener(AdvanceStep);
            if (skipButton != null) skipButton.onClick.AddListener(CompleteTutorial);
            if (spotlightTapButton != null) spotlightTapButton.onClick.AddListener(AdvanceStep);
        }

        private void EnsureStepData()
        {
            if (_steps != null && _steps.Length == 7) return;
            _steps = new[]
            {
                // 1: homescreen welcome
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
                    showNextArrow = true,
                    allowTapSpotlightToAdvance = false
                },
                // 2: homescreen 2 - Center Scan Button
                new StepSpec
                {
                    screen = TutorialTargetScreen.Home,
                    body = "Tekan tombol kamera untuk scan kartu agar dapat membuka 3D AR koleksi budaya",
                    tooltipCenterX = 0f,
                    tooltipTopY = 720f,
                    tooltipWidth = 332f,
                    tooltipHeight = 76f,
                    useSlideUpMotion = false,
                    spotlightPadding = 6f,
                    showNextArrow = true,
                    allowTapSpotlightToAdvance = true
                },
                // 3: CAMERA tutor - Camera Shutter
                new StepSpec
                {
                    screen = TutorialTargetScreen.Camera,
                    body = "Arahkan kamera pada kartu yang ingin scan, lalu potret dengan menekan tombol kamera...",
                    tooltipCenterX = 0f,
                    tooltipTopY = 693f,
                    tooltipWidth = 332f,
                    tooltipHeight = 76f,
                    useSlideUpMotion = false,
                    spotlightPadding = 6f,
                    showNextArrow = true,
                    allowTapSpotlightToAdvance = true
                },
                // 4: sudah scan 2 - AR Result Back Button
                new StepSpec
                {
                    screen = TutorialTargetScreen.ARResult,
                    body = "3D AR mu telah muncul, silahkan scroll bar dibawah untuk melihat deskripsi, lalu tekan tombol dikiri atas jika ingin kembali",
                    tooltipCenterX = 0f,
                    tooltipTopY = 251f,
                    tooltipWidth = 332f,
                    tooltipHeight = 92f,
                    useSlideUpMotion = false,
                    spotlightPadding = 6f,
                    showNextArrow = true,
                    allowTapSpotlightToAdvance = true
                },
                // 5: homescreen 3 - Koleksi Menu Card (Figma motion: slide up -41px!)
                new StepSpec
                {
                    screen = TutorialTargetScreen.Home,
                    body = "Kemudian kamu bisa mengecek semua kartu yang telah di scan pada koleksi budaya",
                    tooltipCenterX = 0f,
                    tooltipTopY = 353f,
                    tooltipWidth = 332f,
                    tooltipHeight = 76f,
                    useSlideUpMotion = true,
                    spotlightPadding = 5f,
                    showNextArrow = true,
                    allowTapSpotlightToAdvance = true
                },
                // 6: homescreen 4 - Cara Pakai Menu Card
                new StepSpec
                {
                    screen = TutorialTargetScreen.Home,
                    body = "Tekan cara pakai untuk melihat panduan scan AR",
                    tooltipCenterX = 0f,
                    tooltipTopY = 352f,
                    tooltipWidth = 332f,
                    tooltipHeight = 76f,
                    useSlideUpMotion = false,
                    spotlightPadding = 5f,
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
                    showNextArrow = false,
                    allowTapSpotlightToAdvance = false
                }
            };
        }

        public void BeginTutorial()
        {
            EnsureStepData();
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

        private void OnRectTransformDimensionsChange()
        {
            if (gameObject.activeInHierarchy && _steps != null && _currentStep >= 0 && _currentStep < _steps.Length)
            {
                UpdateSpotlightCutout(_currentStep, _steps[_currentStep]);
            }
        }

        private void Update()
        {
            if (nextArrowRect != null && nextArrowRect.gameObject.activeInHierarchy)
            {
                float nudge = Mathf.Sin(Time.unscaledTime * 5.2f) * 2.8f;
                nextArrowRect.anchoredPosition = new Vector2(-16f + nudge, 12f);
            }

            if (tooltipBoxRect != null)
            {
                if (_tooltipGlowOuter == null)
                {
                    Transform gOut = tooltipBoxRect.Find("TooltipGlow");
                    if (gOut != null) _tooltipGlowOuter = gOut.GetComponent<Image>();
                    Transform gIn = tooltipBoxRect.Find("TooltipGlowCore");
                    if (gIn != null) _tooltipGlowInner = gIn.GetComponent<Image>();
                }

                float pulse = 0.90f + 0.10f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f));
                if (_tooltipGlowOuter != null)
                {
                    Color c = _tooltipGlowOuter.color;
                    c.a = 0.93f * pulse;
                    _tooltipGlowOuter.color = c;
                }
                if (_tooltipGlowInner != null)
                {
                    Color c = _tooltipGlowInner.color;
                    c.a = pulse;
                    _tooltipGlowInner.color = c;
                }
            }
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

            UpdateSpotlightCutout(index, step);

            if (tooltipBoxRect != null)
            {
                tooltipBoxRect.sizeDelta = new Vector2(step.tooltipWidth, step.tooltipHeight);
                Vector2 targetPos = new Vector2(step.tooltipCenterX, -step.tooltipTopY);
                CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(tooltipBoxRect.gameObject);

                if (Application.isPlaying && gameObject.activeInHierarchy)
                {
                    if (_stepAnimCo != null) StopCoroutine(_stepAnimCo);
                    Vector2 startPos = step.useSlideUpMotion
                        ? new Vector2(step.tooltipCenterX, -(step.tooltipTopY + 41f))
                        : new Vector2(step.tooltipCenterX, -(step.tooltipTopY + 14f));
                    _stepAnimCo = StartCoroutine(NyawangUIAnimator.AnimateCardSpringIn(
                        tooltipBoxRect, cg, startPos, targetPos, 0.36f, 0f, 0.95f));
                }
                else
                {
                    if (cg != null) cg.alpha = 1f;
                    tooltipBoxRect.anchoredPosition = targetPos;
                }
            }
        }

        private void UpdateSpotlightCutout(int stepIndex, StepSpec step)
        {
            if (_overlayRt == null) _overlayRt = GetComponent<RectTransform>();
            if (_overlayRt == null || dimTop == null || dimBottom == null || dimLeft == null || dimRight == null)
            {
                return;
            }

            RectTransform target = stepIndex switch
            {
                1 => targetScanCenter,
                2 => targetCameraShutter,
                3 => targetARResultBack,
                4 => targetHomeKoleksi,
                5 => targetHomeCaraPakai,
                _ => null
            };

            float fullW = _overlayRt.rect.width > 10f ? _overlayRt.rect.width : 412f;
            float fullH = _overlayRt.rect.height > 10f ? _overlayRt.rect.height : 917f;

            if (target == null)
            {
                // Full screen dim using dimTop; hide side/bottom/highlight
                SetRectOffsets(dimTop, 0f, 0f, 0f, 0f);
                dimTop.gameObject.SetActive(true);
                dimBottom.gameObject.SetActive(false);
                dimLeft.gameObject.SetActive(false);
                dimRight.gameObject.SetActive(false);
                if (spotlightHighlightFrame != null) spotlightHighlightFrame.gameObject.SetActive(false);
                if (spotlightTapButton != null) spotlightTapButton.gameObject.SetActive(false);
                return;
            }

            Canvas.ForceUpdateCanvases();
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 bl = _overlayRt.InverseTransformPoint(corners[0]);
            Vector2 tr = _overlayRt.InverseTransformPoint(corners[2]);

            float halfW = fullW * 0.5f;
            float halfH = fullH * 0.5f;
            float pad = step.spotlightPadding;

            // Convert from overlay-center coords to top-left [0..fullW, 0..fullH]
            float holeLeft = Mathf.Clamp(bl.x + halfW - pad, 0f, fullW);
            float holeRight = Mathf.Clamp(tr.x + halfW + pad, 0f, fullW);
            float holeBottom = Mathf.Clamp(bl.y + halfH - pad, 0f, fullH);
            float holeTop = Mathf.Clamp(tr.y + halfH + pad, 0f, fullH);

            dimTop.gameObject.SetActive(true);
            dimBottom.gameObject.SetActive(true);
            dimLeft.gameObject.SetActive(true);
            dimRight.gameObject.SetActive(true);

            // Top band spans full width from holeTop up to top edge (offsetBottom = holeTop, offsetTop = 0)
            SetRectOffsets(dimTop, 0f, 0f, holeTop, 0f);
            // Bottom band spans full width from 0 up to holeBottom (offsetBottom = 0, offsetTop = fullH - holeBottom)
            SetRectOffsets(dimBottom, 0f, 0f, 0f, fullH - holeBottom);
            // Left band between holeBottom and holeTop
            SetRectOffsets(dimLeft, 0f, fullW - holeLeft, holeBottom, fullH - holeTop);
            // Right band between holeBottom and holeTop
            SetRectOffsets(dimRight, holeRight, 0f, holeBottom, fullH - holeTop);

            if (spotlightHighlightFrame != null)
            {
                spotlightHighlightFrame.gameObject.SetActive(true);
                SetRectOffsets(spotlightHighlightFrame, holeLeft - 2f, fullW - holeRight - 2f, holeBottom - 2f, fullH - holeTop - 2f);
            }
            if (spotlightTapButton != null)
            {
                spotlightTapButton.gameObject.SetActive(step.allowTapSpotlightToAdvance);
                RectTransform tapRt = spotlightTapButton.GetComponent<RectTransform>();
                SetRectOffsets(tapRt, holeLeft, fullW - holeRight, holeBottom, fullH - holeTop);
            }
        }

        private static void SetRectOffsets(RectTransform rt, float left, float right, float bottom, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}
