using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NyawangSunda.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

namespace NyawangSunda.UI
{
    public sealed class CameraARController : MonoBehaviour
    {
        [SerializeField] private Image screenBackgroundImage;
        [SerializeField] private RawImage cameraRawImage;
        [SerializeField] private GameObject fallbackBackdrop;
        [SerializeField] private Button backButton;
        [SerializeField] private Button shutterButton;
        [SerializeField] private Button utilityButton;
        [SerializeField] private Image reticleImage;
        [SerializeField] private RectTransform scanLineTransform;
        [SerializeField] private Image shutterFlashImage;
        [SerializeField] private TMP_Text hintStatusText;
        [SerializeField] private RectTransform hintPillRect;
        [SerializeField] private RectTransform notifBarCameraHintRect;
        [SerializeField] private VuforiaARBridge vuforiaBridge;
        [SerializeField] private ResponsiveViewportFitter viewportFitter;

        [Header("Camera Switch, Orientation & Demo Selector")]
        [SerializeField] private Button simDrawerToggleButton;
        [SerializeField] private Button orientationModeButton;
        [SerializeField] private TMP_Text orientationModeLabel;
        [SerializeField] private Button rotateCorrectionButton;
        [SerializeField] private Button mirrorToggleButton;
        [SerializeField] private TMP_Text mirrorToggleLabel;
        [SerializeField] private GameObject simDrawerRoot;
        [SerializeField] private Button simDrawerCloseButton;
        [SerializeField] private Transform simListContainer;
        [SerializeField] private Button simItemButtonTemplate;

        [Header("Live 3D AR Card Overlay")]
        [SerializeField] private RawImage liveAROverlayRaw;
        [SerializeField] private ARResultController arResultController;
        [SerializeField] private GameObject liveCardActionBar;
        [SerializeField] private TMP_Text liveCardTitleLabel;
        [SerializeField] private Button liveDetailButton;
        [SerializeField] private Button liveCloseButton;

        [Header("AR Photo Capture Overlay")]
        [SerializeField] private GameObject photoOverlayRoot;
        [SerializeField] private RawImage photoPreviewRaw;
        [SerializeField] private TMP_Text photoCaptionText;
        [SerializeField] private TMP_Text photoSavedPathText;
        [SerializeField] private Button photoRetakeButton;
        [SerializeField] private Button photoCloseButton;
        [SerializeField] private Button photoShareButton;
        [SerializeField] private TMP_Text photoShareLabel;
        [SerializeField] private Button photoInfoButton;
        [SerializeField] private AspectRatioFitter photoPreviewAspectFitter;

        private readonly List<CulturalItemData> _items = new List<CulturalItemData>();
        private readonly List<Button> _spawnedDrawerButtons = new List<Button>();
        private readonly List<int> _orderedNativeIndices = new List<int>();
        private readonly List<string> _orderedWebcamNames = new List<string>();
        private readonly CardMarkerDetector _markerDetector = new CardMarkerDetector();
        private Func<string, bool> _isUnlockedLookup;
        private NativeDirectShowCamera _nativeCamera;
        private WebCamTexture _webCam;
        private byte[] _webcamRgbaScratch;
        private Color32[] _webcamPixelsScratch;
        private bool _usingWebcam;
        private bool _usingNativeDirectShow;
        private bool _usingVuforia;
        private bool _vuforiaFailedFlag;
        private bool _receivedValidFrame;
        private string _verifiedWebcamDevice;
        private int _activeCameraCursor;
        private bool _preferFrontCamera;
        private bool _isMirroredHorizontally;
        private bool _manualMirrorFix;
        private bool _lastStandbyState;
        private int _manualRotateOffsetQuarterTurns;
        private float _nextMarkerScanTime;
        private float _lastFallbackScanTime;
        private string _pendingMatchId;
        private int _pendingMatchHits;
        private float _lastMatchCandidateTime;
        private CulturalItemData _activeLiveItem;
        private CulturalItemData _recentLiveItem;
        private float _recentLiveSeenTime;
        private float _lastLiveTrackSeenTime;
        private Texture2D _capturedPhotoTex;
        private CulturalItemData _capturedPhotoItem;
        private string _lastSavedPhotoPath = string.Empty;
        private string _lastSavedPhotoUri = string.Empty;
        private bool _isCapturingPhoto;
        private readonly Vector3[] _captureCornersScratch = new Vector3[4];
        private Vector2 _trackedCardCenter;
        private float _trackedCardHeight = 260f;
        private float _trackedCardRoll;
        private Vector2 _targetLivePos;
        private Vector2 _targetLiveSize = new Vector2(240f, 437f);
        private float _targetLiveRoll;
        private bool _hasLive6DOFPose;
        private int _consecutivePoseJumpCount;
        private Vector3 _targetLivePosePos;
        private Quaternion _targetLivePoseRot = Quaternion.identity;
        private float _liveViewportAspect = 412f / 917f;
        private float _liveSummonPopElapsed = 1f;
        private const float LiveSummonPopDuration = 0.36f;
        private const float LiveTrackIntervalLocked = 0.033f;
        private const float LiveTrackIntervalAcquire = 0.16f;
        private ViewportOrientationMode _cameraOrientationPref = ViewportOrientationMode.Auto;
        private bool _lastAppliedLandscape;
        private bool _isScanning;
        private int _nextCycleIndex;
        private Coroutine _cameraInitCo;
        private Coroutine _scanCo;
        private Coroutine _drawerCo;
        private Coroutine _flipSpinCo;
        private RectTransform _containerRt;

        public bool IsUsingWebcam => _usingWebcam;
        public bool IsUsingNativeDirectShow => _usingNativeDirectShow;
        public bool IsUsingVuforia => _usingVuforia;
        public bool IsProbingCamera => _cameraInitCo != null;
        public bool IsMirroredHorizontally => _isMirroredHorizontally;
        public bool PreferFrontCamera => _preferFrontCamera;
        public int ActiveCameraCursor => _activeCameraCursor;
        public int ManualRotationOffsetDegrees => _manualRotateOffsetQuarterTurns * 90;
        public bool IsPhotoPreviewOpen => photoOverlayRoot != null && photoOverlayRoot.activeSelf;
        public bool IsCapturingPhoto => _isCapturingPhoto;
        public string LastSavedPhotoPath => _lastSavedPhotoPath;
        public CulturalItemData LastCapturedPhotoItem => _capturedPhotoItem;

        public event Action OnBackRequested;
        public event Action<CulturalItemData> OnCardScanned;
        public event Action<CulturalItemData> OnCardUnlockedSilent;

        public void Configure(
            RawImage camRaw,
            GameObject fallbackBg,
            Button backBtn,
            Button shutterBtn,
            Button utilBtn,
            Image reticle,
            TMP_Text statusTxt,
            GameObject drawerRoot,
            Button drawerCloseBtn,
            Transform listContainer,
            Button itemTemplate)
        {
            cameraRawImage = camRaw;
            fallbackBackdrop = fallbackBg;
            backButton = backBtn;
            shutterButton = shutterBtn;
            utilityButton = utilBtn;
            reticleImage = reticle;
            hintStatusText = statusTxt;
            simDrawerRoot = drawerRoot;
            simDrawerCloseButton = drawerCloseBtn;
            simListContainer = listContainer;
            simItemButtonTemplate = itemTemplate;
        }

        public void ConfigureEffects(RectTransform scanLine, Image flashImage)
        {
            scanLineTransform = scanLine;
            shutterFlashImage = flashImage;
        }

        public void ConfigureCameraSwitch(Button demoDrawerBtn)
        {
            simDrawerToggleButton = demoDrawerBtn;
        }

        public void ConfigureAdaptiveControls(
            ResponsiveViewportFitter fitter,
            RectTransform hintPill,
            Button orientBtn,
            TMP_Text orientLabel,
            Button rotBtn)
        {
            viewportFitter = fitter;
            hintPillRect = hintPill;
            orientationModeButton = orientBtn;
            orientationModeLabel = orientLabel;
            rotateCorrectionButton = rotBtn;
        }

        public void ConfigureMirrorControl(Button mirrorBtn, TMP_Text mirrorLbl)
        {
            mirrorToggleButton = mirrorBtn;
            mirrorToggleLabel = mirrorLbl;
        }

        public void ConfigureCameraHintBanner(RectTransform notifBannerRt)
        {
            notifBarCameraHintRect = notifBannerRt;
        }

        public void ConfigureLiveAROverlay(
            RawImage overlayRaw,
            ARResultController resultCtrl,
            GameObject actionBar,
            TMP_Text titleTxt,
            Button detailBtn,
            Button closeBtn)
        {
            liveAROverlayRaw = overlayRaw;
            arResultController = resultCtrl;
            liveCardActionBar = actionBar;
            liveCardTitleLabel = titleTxt;
            liveDetailButton = detailBtn;
            liveCloseButton = closeBtn;
        }

        public void ConfigurePhotoCaptureOverlay(
            GameObject overlayRoot,
            RawImage previewRaw,
            TMP_Text captionTxt,
            TMP_Text pathTxt,
            Button retakeBtn,
            Button closeBtn,
            Button shareBtn,
            TMP_Text shareLbl,
            Button infoBtn,
            AspectRatioFitter previewAspect)
        {
            photoOverlayRoot = overlayRoot;
            photoPreviewRaw = previewRaw;
            photoCaptionText = captionTxt;
            photoSavedPathText = pathTxt;
            photoRetakeButton = retakeBtn;
            photoCloseButton = closeBtn;
            photoShareButton = shareBtn;
            photoShareLabel = shareLbl;
            photoInfoButton = infoBtn;
            photoPreviewAspectFitter = previewAspect;
        }

        public void ConfigureARIntegration(Image rootBgImage, VuforiaARBridge bridge)
        {
            screenBackgroundImage = rootBgImage;
            vuforiaBridge = bridge;
        }

        private void Awake()
        {
            _containerRt = GetComponent<RectTransform>();
            if (screenBackgroundImage == null) screenBackgroundImage = GetComponent<Image>();

            if (backButton != null) backButton.onClick.AddListener(() => OnBackRequested?.Invoke());
            if (shutterButton != null) shutterButton.onClick.AddListener(HandleShutterClicked);
            if (utilityButton != null) utilityButton.onClick.AddListener(HandleFlipCameraClicked);
            if (simDrawerToggleButton != null) simDrawerToggleButton.onClick.AddListener(ToggleSimDrawer);
            if (orientationModeButton != null) orientationModeButton.onClick.AddListener(CycleOrientationMode);
            if (rotateCorrectionButton != null) rotateCorrectionButton.onClick.AddListener(CycleManualRotationOffset);
            if (mirrorToggleButton != null) mirrorToggleButton.onClick.AddListener(ToggleManualMirror);
            if (simDrawerCloseButton != null) simDrawerCloseButton.onClick.AddListener(() => SetDrawerOpen(false));
            if (liveDetailButton != null) liveDetailButton.onClick.AddListener(HandleLiveDetailClicked);
            if (liveCloseButton != null) liveCloseButton.onClick.AddListener(HandleLiveCloseClicked);
            if (photoRetakeButton != null) photoRetakeButton.onClick.AddListener(ClearPhotoPreview);
            if (photoCloseButton != null) photoCloseButton.onClick.AddListener(ClearPhotoPreview);
            if (photoShareButton != null) photoShareButton.onClick.AddListener(HandleShareOrOpenPhoto);
            if (photoInfoButton != null) photoInfoButton.onClick.AddListener(HandlePhotoInfoClicked);

            if (liveAROverlayRaw != null)
            {
                ARStageDragHandler drag = liveAROverlayRaw.GetComponent<ARStageDragHandler>();
                if (drag == null) drag = liveAROverlayRaw.gameObject.AddComponent<ARStageDragHandler>();
                drag.OnDragged += delta => arResultController?.DragLiveModel(delta);
                drag.OnDoubleTapped += () => arResultController?.ResetRotation();
                drag.OnInteractionStart += () => arResultController?.BeginLiveInteraction();
                drag.OnInteractionEnd += () => arResultController?.EndLiveInteraction();
                drag.OnZoomDelta += z => arResultController?.ZoomStage(z);
            }

            if (viewportFitter == null) viewportFitter = FindFirstObjectByType<ResponsiveViewportFitter>();
            if (viewportFitter != null)
            {
                viewportFitter.OnOrientationChanged += HandleViewportOrientationChanged;
            }

            if (vuforiaBridge != null)
            {
                vuforiaBridge.OnARReady += HandleVuforiaReady;
                vuforiaBridge.OnARFailed += HandleVuforiaFailed;
                vuforiaBridge.OnTargetRecognized += HandleVuforiaTargetRecognized;
                vuforiaBridge.OnTargetLost += HandleVuforiaTargetLost;
            }
        }

        private void OnDestroy()
        {
            if (viewportFitter != null)
            {
                viewportFitter.OnOrientationChanged -= HandleViewportOrientationChanged;
            }

            if (vuforiaBridge != null)
            {
                vuforiaBridge.OnARReady -= HandleVuforiaReady;
                vuforiaBridge.OnARFailed -= HandleVuforiaFailed;
                vuforiaBridge.OnTargetRecognized -= HandleVuforiaTargetRecognized;
                vuforiaBridge.OnTargetLost -= HandleVuforiaTargetLost;
            }

            StopWebcam();
            ReleaseCapturedPhotoTexture();
            if (_nativeCamera != null)
            {
                _nativeCamera.Dispose();
                _nativeCamera = null;
            }
        }

        private void OnApplicationQuit()
        {
            StopWebcam();
            ReleaseCapturedPhotoTexture();
            if (_nativeCamera != null)
            {
                _nativeCamera.Dispose();
                _nativeCamera = null;
            }
        }

        private void OnEnable()
        {
            _isScanning = false;
            _isCapturingPhoto = false;
            _usingWebcam = false;
            _usingNativeDirectShow = false;
            _usingVuforia = false;
            _vuforiaFailedFlag = false;
            _receivedValidFrame = false;
            _verifiedWebcamDevice = null;
            _lastStandbyState = false;
            _preferFrontCamera = false;
            _isMirroredHorizontally = false;
            _manualMirrorFix = false;
            _pendingMatchId = null;
            _pendingMatchHits = 0;
            _recentLiveItem = null;
            _lastFallbackScanTime = 0f;
            _nextMarkerScanTime = Time.unscaledTime + 0.35f;
            ClearPhotoPreview();
            ClearLiveAROverlay();
            if (reticleImage != null) reticleImage.color = Color.white;
            SetDrawerOpen(false, true);
            if (utilityButton != null) utilityButton.transform.localRotation = Quaternion.identity;

            if (Application.isMobilePlatform && !Application.isEditor)
            {
                Screen.autorotateToPortrait = true;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                Screen.orientation = ScreenOrientation.AutoRotation;
            }

            if (viewportFitter == null) viewportFitter = FindFirstObjectByType<ResponsiveViewportFitter>();
            if (viewportFitter != null)
            {
                viewportFitter.SetAllowLandscape(true, _cameraOrientationPref);
            }
            UpdateOrientationButtonLabel();
            ApplyAdaptiveCameraLayout(viewportFitter != null && viewportFitter.IsLandscapeActive);

            if (shutterFlashImage != null)
            {
                Color c = shutterFlashImage.color;
                c.a = 0f;
                shutterFlashImage.color = c;
            }

            ShowFallbackBackdrop("Menyiapkan kamera AR...");

            if (_cameraInitCo != null) StopCoroutine(_cameraInitCo);
            _cameraInitCo = StartCoroutine(InitializeCameraPipelineRoutine());
        }

        private void OnDisable()
        {
            if (_cameraInitCo != null) StopCoroutine(_cameraInitCo);
            if (_scanCo != null) StopCoroutine(_scanCo);
            if (_drawerCo != null) StopCoroutine(_drawerCo);
            if (_flipSpinCo != null) StopCoroutine(_flipSpinCo);
            _cameraInitCo = null;
            _scanCo = null;
            _drawerCo = null;
            _flipSpinCo = null;
            _isScanning = false;
            _isCapturingPhoto = false;
            _recentLiveItem = null;
            ClearPhotoPreview();
            ClearLiveAROverlay();
            StopWebcam();
            if (vuforiaBridge != null) vuforiaBridge.DeactivateAR();
            if (screenBackgroundImage != null) screenBackgroundImage.color = Color.black;

            if (viewportFitter != null)
            {
                viewportFitter.SetAllowLandscape(false, ViewportOrientationMode.Portrait);
                ApplyAdaptiveCameraLayout(false);
            }

            if (Application.isMobilePlatform && !Application.isEditor)
            {
                Screen.orientation = ScreenOrientation.Portrait;
            }
        }

        private void Update()
        {
            if (reticleImage != null && !_isScanning)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 2.8f) * 0.025f;
                reticleImage.rectTransform.localScale = new Vector3(s, s, 1f);
            }

            if (scanLineTransform != null && reticleImage != null)
            {
                float halfH = (reticleImage.rectTransform.rect.height > 10f ? reticleImage.rectTransform.rect.height : 229f) * 0.43f;
                float sweep = Mathf.Sin(Time.unscaledTime * 2.2f);
                scanLineTransform.anchoredPosition = new Vector2(0f, sweep * halfH);
            }

            if (_usingNativeDirectShow && _nativeCamera != null && _nativeCamera.IsOpen)
            {
                if (_nativeCamera.UpdateTexture())
                {
                    if (!_receivedValidFrame)
                    {
                        _receivedValidFrame = true;
                        RevealNativeCameraPreview();
                    }

                    bool standby = _nativeCamera.IsLikelyStandby;
                    if (standby != _lastStandbyState)
                    {
                        _lastStandbyState = standby;
                        RefreshActiveCameraStatusHint();
                    }
                }
                if (_receivedValidFrame)
                {
                    UpdateCameraPreviewTransform();
                    RunLiveMarkerDetectionTick();
                }
            }
            else if (_usingWebcam && _receivedValidFrame && _webCam != null)
            {
                UpdateCameraPreviewTransform();
                if (!_usingVuforia)
                {
                    RunLiveMarkerDetectionTick();
                }
            }

            UpdateLiveAROverlayMotion();
        }

        private void UpdateLiveAROverlayMotion()
        {
            if (_activeLiveItem == null) return;

            if (liveAROverlayRaw != null && liveAROverlayRaw.gameObject.activeSelf)
            {
                if (_hasLive6DOFPose)
                {
                    arResultController?.ApplyLive6DOFPose(
                        _targetLivePosePos,
                        _targetLivePoseRot,
                        CardMarkerDetector.LiveCameraVerticalFov,
                        _liveViewportAspect,
                        false);

                    if (_liveSummonPopElapsed < LiveSummonPopDuration)
                    {
                        _liveSummonPopElapsed += Time.unscaledDeltaTime;
                        float progress = Mathf.Clamp01(_liveSummonPopElapsed / LiveSummonPopDuration);
                        float popScale = progress >= 1f
                            ? 1f
                            : Mathf.Max(0.15f, NyawangUIAnimator.EaseOutBack(progress, 1.35f));
                        if (arResultController != null && liveAROverlayRaw.rectTransform != null)
                        {
                            liveAROverlayRaw.rectTransform.localScale = Vector3.one;
                        }
                        _ = popScale;
                    }
                }
                else
                {
                    arResultController?.StepLiveSpin(Time.unscaledDeltaTime);
                    RectTransform rt = liveAROverlayRaw.rectTransform;
                    float lerpT = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
                    rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, _targetLivePos, lerpT);
                    rt.sizeDelta = Vector2.Lerp(rt.sizeDelta, _targetLiveSize, lerpT);

                    float nextZ = Mathf.LerpAngle(rt.localEulerAngles.z, _targetLiveRoll, lerpT);
                    rt.localEulerAngles = new Vector3(0f, 0f, nextZ);

                    if (_liveSummonPopElapsed < LiveSummonPopDuration)
                    {
                        _liveSummonPopElapsed += Time.unscaledDeltaTime;
                        float progress = Mathf.Clamp01(_liveSummonPopElapsed / LiveSummonPopDuration);
                        float popScale = progress >= 1f
                            ? 1f
                            : Mathf.Max(0.12f, NyawangUIAnimator.EaseOutBack(progress, 1.35f));
                        rt.localScale = new Vector3(popScale, popScale, 1f);
                    }
                    else if (rt.localScale != Vector3.one)
                    {
                        rt.localScale = Vector3.one;
                    }
                }
            }

            if (!_usingVuforia && (Time.unscaledTime - _lastLiveTrackSeenTime) > 1.1f)
            {
                ClearLiveAROverlay();
            }
        }

        private void ActivateLiveAROverlay(
            CulturalItemData item,
            Vector2 cardCenter,
            float cardHeight,
            bool showScreenOverlayModel,
            float cardRollDeg = 0f,
            bool use6DOFPose = false,
            Vector3 posePos = default,
            Quaternion poseRot = default)
        {
            if (item == null) return;
            bool isSame = _activeLiveItem != null && _activeLiveItem.id == item.id;
            _activeLiveItem = item;
            _recentLiveItem = item;
            _recentLiveSeenTime = Time.unscaledTime;
            _lastLiveTrackSeenTime = Time.unscaledTime;
            _trackedCardCenter = cardCenter;
            _trackedCardHeight = Mathf.Clamp(cardHeight, 120f, 840f);
            _trackedCardRoll = cardRollDeg;

            if (!isSame)
            {
                _liveSummonPopElapsed = 0f;
                OnCardUnlockedSilent?.Invoke(item);
                if (showScreenOverlayModel && arResultController != null)
                {
                    arResultController.ShowLiveCardModel(item);
                }
            }

            if (showScreenOverlayModel && use6DOFPose && liveAROverlayRaw != null)
            {
                if (isSame && _hasLive6DOFPose)
                {
                    float posJump = Vector3.Distance(posePos, _targetLivePosePos);
                    float zRatio = posePos.z / Mathf.Max(0.1f, _targetLivePosePos.z);
                    float rotJump = Quaternion.Angle(poseRot, _targetLivePoseRot);
                    bool isWildJump = zRatio < 0.65f || zRatio > 1.55f || posJump > 1.15f || rotJump > 38f;
                    if (isWildJump && _markerDetector.LastInlierCount < 24)
                    {
                        _consecutivePoseJumpCount++;
                        if (_consecutivePoseJumpCount < 3)
                        {
                            return;
                        }
                    }
                    else
                    {
                        _consecutivePoseJumpCount = 0;
                    }
                }
                else
                {
                    _consecutivePoseJumpCount = 0;
                }

                if (_containerRt == null) _containerRt = GetComponent<RectTransform>();
                float vpW = _containerRt != null && _containerRt.rect.width > 1f ? _containerRt.rect.width : 412f;
                float vpH = _containerRt != null && _containerRt.rect.height > 1f ? _containerRt.rect.height : 917f;
                _liveViewportAspect = vpW / vpH;
                _hasLive6DOFPose = true;
                _targetLivePosePos = posePos;
                _targetLivePoseRot = poseRot;

                RectTransform rt = liveAROverlayRaw.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
                rt.localEulerAngles = Vector3.zero;
                rt.localScale = Vector3.one;
                liveAROverlayRaw.raycastTarget = false;
                if (!liveAROverlayRaw.gameObject.activeSelf) liveAROverlayRaw.gameObject.SetActive(true);

                arResultController?.ApplyLive6DOFPose(
                    posePos,
                    poseRot,
                    CardMarkerDetector.LiveCameraVerticalFov,
                    _liveViewportAspect,
                    !isSame);

                if (scanLineTransform != null) scanLineTransform.gameObject.SetActive(false);
                if (reticleImage != null) reticleImage.color = new Color(0.24f, 0.85f, 0.48f, 0f);
                if (liveCardActionBar != null) liveCardActionBar.SetActive(true);
                if (liveCardTitleLabel != null) liveCardTitleLabel.text = $"{item.title} • 3D AR";
                SetHintStatus($"3D {item.title} terkunci di atas kartu • Miringkan kartu untuk lihat sudut 3D", false);
                return;
            }

            _hasLive6DOFPose = false;
            float targetH = Mathf.Clamp(_trackedCardHeight * 1.48f, 220f, 820f);
            float targetW = targetH * (720f / 1312f);
            float rad = cardRollDeg * Mathf.Deg2Rad;
            float cosR = Mathf.Cos(rad);
            float sinR = Mathf.Sin(rad);
            Vector2 cardUpAxis = new Vector2(-sinR, cosR);

            // Radit's arched artwork window sits +0.145*cardH above geometric center;
            // elevated ARPreviewCamera places model base + summon ring at -0.188*targetH.
            Vector2 artworkCenter = cardCenter + cardUpAxis * (_trackedCardHeight * 0.145f);

            _targetLiveSize = new Vector2(targetW, targetH);
            _targetLivePos = artworkCenter + cardUpAxis * (targetH * 0.188f);
            _targetLiveRoll = cardRollDeg;

            if (liveAROverlayRaw != null)
            {
                if (showScreenOverlayModel)
                {
                    RectTransform rt = liveAROverlayRaw.rectTransform;
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    liveAROverlayRaw.raycastTarget = true;
                    if (!liveAROverlayRaw.gameObject.activeSelf)
                    {
                        rt.anchoredPosition = _targetLivePos;
                        rt.sizeDelta = _targetLiveSize;
                        rt.localEulerAngles = new Vector3(0f, 0f, _targetLiveRoll);
                        rt.localScale = new Vector3(0.15f, 0.15f, 1f);
                        liveAROverlayRaw.gameObject.SetActive(true);
                    }
                    else if (!isSame)
                    {
                        rt.localScale = new Vector3(0.15f, 0.15f, 1f);
                    }
                }
                else
                {
                    liveAROverlayRaw.gameObject.SetActive(false);
                }
            }

            if (liveCardActionBar != null) liveCardActionBar.SetActive(true);
            if (liveCardTitleLabel != null) liveCardTitleLabel.text = $"{item.title} • 3D AR";
            if (scanLineTransform != null) scanLineTransform.gameObject.SetActive(false);
            if (reticleImage != null) reticleImage.color = new Color(0.24f, 0.85f, 0.48f, 0f);
            SetHintStatus($"3D {item.title} di atas kartu", false);
        }

        public void ClearLiveAROverlay()
        {
            _activeLiveItem = null;
            _hasLive6DOFPose = false;
            _consecutivePoseJumpCount = 0;
            _trackedCardCenter = Vector2.zero;
            _trackedCardHeight = 260f;
            _trackedCardRoll = 0f;
            _targetLiveRoll = 0f;
            _liveSummonPopElapsed = 1f;
            if (liveAROverlayRaw != null)
            {
                RectTransform rt = liveAROverlayRaw.rectTransform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.localScale = Vector3.one;
                rt.localEulerAngles = Vector3.zero;
                liveAROverlayRaw.raycastTarget = true;
                liveAROverlayRaw.gameObject.SetActive(false);
            }
            if (liveCardActionBar != null) liveCardActionBar.SetActive(false);
            if (scanLineTransform != null) scanLineTransform.gameObject.SetActive(true);
            if (reticleImage != null) reticleImage.color = Color.white;
            arResultController?.ResetLive6DOFStage();
            arResultController?.SetPedestalVisible(true);
            if (gameObject.activeInHierarchy) RefreshActiveCameraStatusHint();
        }

        private void HandleLiveCloseClicked()
        {
            _recentLiveItem = null;
            ClearLiveAROverlay();
        }

        private void HandleLiveDetailClicked()
        {
            if (_activeLiveItem == null || _isScanning) return;
            CulturalItemData target = _activeLiveItem;
            _recentLiveItem = null;
            ClearLiveAROverlay();
            TriggerSimulatedScan(target);
        }

        private void RunLiveMarkerDetectionTick()
        {
            if (_isScanning || _items.Count == 0 || reticleImage == null || cameraRawImage == null)
            {
                return;
            }
            if (simDrawerRoot != null && simDrawerRoot.activeSelf)
            {
                return;
            }
            if (_usingNativeDirectShow && _nativeCamera != null && _nativeCamera.IsLikelyStandby)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now < _nextMarkerScanTime)
            {
                return;
            }
            _nextMarkerScanTime = now + (_activeLiveItem != null ? LiveTrackIntervalLocked : LiveTrackIntervalAcquire);

            if (_markerDetector.TemplateCount == 0)
            {
                _markerDetector.BuildTemplates(_items);
            }
            if (_markerDetector.TemplateCount == 0)
            {
                return;
            }

            byte[] buffer = null;
            int texW = 0;
            int texH = 0;
            if (_usingNativeDirectShow && _nativeCamera != null && _nativeCamera.IsOpen)
            {
                buffer = _nativeCamera.LatestRgbaBuffer;
                texW = _nativeCamera.Width;
                texH = _nativeCamera.Height;
            }
            else if (_usingWebcam && _webCam != null && _webCam.isPlaying && _webCam.width > 16 && _webCam.height > 16)
            {
                texW = _webCam.width;
                texH = _webCam.height;
                int pixelCount = texW * texH;
                if (_webcamPixelsScratch == null || _webcamPixelsScratch.Length != pixelCount)
                {
                    _webcamPixelsScratch = new Color32[pixelCount];
                    _webcamRgbaScratch = new byte[pixelCount * 4];
                }
                _webCam.GetPixels32(_webcamPixelsScratch);
                for (int p = 0; p < pixelCount; p++)
                {
                    Color32 c = _webcamPixelsScratch[p];
                    int dst = p * 4;
                    _webcamRgbaScratch[dst] = c.r;
                    _webcamRgbaScratch[dst + 1] = c.g;
                    _webcamRgbaScratch[dst + 2] = c.b;
                    _webcamRgbaScratch[dst + 3] = 255;
                }
                buffer = _webcamRgbaScratch;
            }

            if (buffer == null || texW <= 16 || texH <= 16)
            {
                return;
            }

            if (_containerRt == null) _containerRt = GetComponent<RectTransform>();

            if (_activeLiveItem != null)
            {
                if (_markerDetector.TryTrackLockedCard(
                        buffer,
                        texW,
                        texH,
                        _containerRt,
                        cameraRawImage.rectTransform,
                        cameraRawImage.uvRect,
                        _activeLiveItem,
                        _trackedCardCenter,
                        _trackedCardHeight,
                        _trackedCardRoll,
                        out Vector2 trackedCenter,
                        out float trackedHeight,
                        out float trackedRollDeg,
                        out _))
                {
                    _pendingMatchId = _activeLiveItem.id;
                    _pendingMatchHits = 2;
                    _lastMatchCandidateTime = now;
                    ActivateLiveAROverlay(
                        _activeLiveItem,
                        trackedCenter,
                        trackedHeight,
                        true,
                        trackedRollDeg,
                        _markerDetector.HasValid6DOFPose,
                        _markerDetector.LastPoseLocalPosition,
                        _markerDetector.LastPoseLocalRotation);
                    return;
                }

                if ((now - _lastFallbackScanTime) < 0.24f)
                {
                    return;
                }
                _lastFallbackScanTime = now;
            }

            bool matched = _markerDetector.TryMatchNormalizedBoxes(
                buffer,
                texW,
                texH,
                _containerRt,
                reticleImage.rectTransform,
                cameraRawImage.rectTransform,
                cameraRawImage.uvRect,
                out CulturalItemData match,
                out _,
                out _);

            if (matched && match != null)
            {
                bool alreadyTrackingSame = _activeLiveItem != null && _activeLiveItem.id == match.id;
                if (alreadyTrackingSame)
                {
                    _pendingMatchId = match.id;
                    _pendingMatchHits = 2;
                    _lastMatchCandidateTime = now;
                    ActivateLiveAROverlay(
                        match,
                        _markerDetector.LastDetectedCenter,
                        _markerDetector.LastDetectedHeight,
                        true,
                        _markerDetector.LastPoseRollDeg,
                        _markerDetector.HasValid6DOFPose,
                        _markerDetector.LastPoseLocalPosition,
                        _markerDetector.LastPoseLocalRotation);
                    return;
                }

                if (_pendingMatchId == match.id && (now - _lastMatchCandidateTime) < 0.85f)
                {
                    _pendingMatchHits++;
                }
                else
                {
                    _pendingMatchId = match.id;
                    _pendingMatchHits = 1;
                }
                _lastMatchCandidateTime = now;

                if (_pendingMatchHits >= 2)
                {
                    _pendingMatchHits = 0;
                    _pendingMatchId = null;
                    ActivateLiveAROverlay(
                        match,
                        _markerDetector.LastDetectedCenter,
                        _markerDetector.LastDetectedHeight,
                        true,
                        _markerDetector.LastPoseRollDeg,
                        _markerDetector.HasValid6DOFPose,
                        _markerDetector.LastPoseLocalPosition,
                        _markerDetector.LastPoseLocalRotation);
                }
                else if (_activeLiveItem == null)
                {
                    reticleImage.color = new Color32(0xFF, 0xE1, 0x69, 0xFF);
                    SetHintStatus($"Mengunci kartu {match.title}...", false);
                }
            }
            else if ((now - _lastMatchCandidateTime) > 0.55f && _pendingMatchHits > 0)
            {
                _pendingMatchHits = 0;
                _pendingMatchId = null;
                if (_activeLiveItem == null)
                {
                    reticleImage.color = Color.white;
                    RefreshActiveCameraStatusHint();
                }
            }
        }

        public void SetCatalogItems(List<CulturalItemData> items, Func<string, bool> isUnlockedLookup)
        {
            _items.Clear();
            if (items != null) _items.AddRange(items);
            _isUnlockedLookup = isUnlockedLookup;
            _markerDetector.ClearTemplates();
            if (vuforiaBridge != null) vuforiaBridge.SetCatalogItems(_items);
            RebuildSimDrawerList();
        }

        private IEnumerator InitializeCameraPipelineRoutine()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                bool completed = false;
                PermissionCallbacks callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ => completed = true;
                callbacks.PermissionDenied += _ => completed = true;
                callbacks.PermissionDeniedAndDontAskAgain += _ => completed = true;
                Permission.RequestUserPermission(Permission.Camera, callbacks);

                float wait = 0f;
                while (!completed && wait < 12f)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
                {
                    ShowFallbackBackdrop("Izin kamera diperlukan. Pakai Pilih Kartu di kanan atas");
                    _cameraInitCo = null;
                    yield break;
                }
            }
#endif
            // Yield 1 frame so screen transition & layout are active before opening hardware camera
            yield return null;

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (vuforiaBridge != null)
            {
                _vuforiaFailedFlag = false;
                vuforiaBridge.ActivateAR();

                float vWait = 0f;
                while (!_usingVuforia && !_vuforiaFailedFlag && vWait < 3.5f)
                {
                    if (!gameObject.activeInHierarchy)
                    {
                        _cameraInitCo = null;
                        yield break;
                    }
                    vWait += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (_usingVuforia)
                {
                    _cameraInitCo = null;
                    yield break;
                }

                vuforiaBridge.DeactivateAR();
            }

            yield return StartCoroutine(ProbeAndStartWebcamRoutine());
            _cameraInitCo = null;
#else
            // Prioritize real Vuforia Engine 11 Webcam Play Mode on compatible cameras
            // (Iriun Webcam, DroidCam, OBS Virtual Camera, physical webcams).
            yield return StartCoroutine(ProbeAndStartWebcamRoutine());

            if (_usingWebcam && !string.IsNullOrEmpty(_verifiedWebcamDevice) && !IsDirectShowOnlyVirtualDevice(_verifiedWebcamDevice) && Application.isEditor && vuforiaBridge != null)
            {
                string dev = _verifiedWebcamDevice;
                StopWebcam();
                yield return null;
                yield return null;

                _vuforiaFailedFlag = false;
                vuforiaBridge.SetEditorWebcamDevice(dev);
                vuforiaBridge.SetEditorPlayMode(Vuforia.PlayModeType.WEBCAM);
                vuforiaBridge.ActivateAR();

                float vWait = 0f;
                while (!_usingVuforia && !_vuforiaFailedFlag && vWait < 3.5f)
                {
                    if (!gameObject.activeInHierarchy)
                    {
                        _cameraInitCo = null;
                        yield break;
                    }
                    vWait += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (_usingVuforia)
                {
                    _cameraInitCo = null;
                    yield break;
                }

                vuforiaBridge.DeactivateAR();
                if (NativeDirectShowCamera.IsSupportedPlatform)
                {
                    yield return StartCoroutine(ProbeAndStartNativeDirectShowRoutine());
                    if (_usingNativeDirectShow)
                    {
                        _cameraInitCo = null;
                        yield break;
                    }
                }
                yield return StartCoroutine(StartSingleWebcamDeviceRoutine(dev, 1.4f));
                _cameraInitCo = null;
                yield break;
            }

            // Fallback to Win64 DirectShow capture for virtual cameras like vivo Virtual Camera
            // whose SampleCB buffers return black in Unity WebCamTexture.
            if (NativeDirectShowCamera.IsSupportedPlatform)
            {
                yield return StartCoroutine(ProbeAndStartNativeDirectShowRoutine());
            }

            _cameraInitCo = null;
#endif
        }

        private void HandleVuforiaReady()
        {
            if (!gameObject.activeInHierarchy) return;
            StopWebcam();
            _usingVuforia = true;
            _vuforiaFailedFlag = false;
            if (screenBackgroundImage != null) screenBackgroundImage.color = Color.clear;
            if (cameraRawImage != null) cameraRawImage.gameObject.SetActive(false);
            if (fallbackBackdrop != null) fallbackBackdrop.gameObject.SetActive(false);
            RefreshActiveCameraStatusHint();
        }

        private void HandleVuforiaFailed(string reason)
        {
            if (!gameObject.activeInHierarchy) return;
            _usingVuforia = false;
            _vuforiaFailedFlag = true;
            if (_cameraInitCo == null)
            {
                _cameraInitCo = StartCoroutine(ProbeAndStartWebcamRoutine());
            }
        }

        private void HandleVuforiaTargetRecognized(CulturalItemData item)
        {
            if (!_isScanning && item != null)
            {
                ActivateLiveAROverlay(item, Vector2.zero, 260f, false);
            }
        }

        private void HandleVuforiaTargetLost(CulturalItemData item)
        {
            if (_activeLiveItem != null && item != null && _activeLiveItem.id == item.id && _usingVuforia)
            {
                ClearLiveAROverlay();
            }
        }

        private IEnumerator ProbeAndStartNativeDirectShowRoutine()
        {
            if (cameraRawImage == null) yield break;

            if (_nativeCamera == null) _nativeCamera = new NativeDirectShowCamera();
            string[] names = _nativeCamera.RefreshDeviceNames();
            _orderedNativeIndices.Clear();
            if (names == null || names.Length == 0) yield break;

            OrderNativeCameraIndices(names, _orderedNativeIndices);
            if (_orderedNativeIndices.Count == 0) yield break;

            for (int cursor = 0; cursor < _orderedNativeIndices.Count; cursor++)
            {
                int devIdx = _orderedNativeIndices[cursor];
                string devName = names[devIdx];
                StopWebcam();

                if (!_nativeCamera.OpenDevice(devIdx, 1280, 720))
                {
                    continue;
                }

                float elapsed = 0f;
                const float maxWait = 1.6f;
                while (elapsed < maxWait)
                {
                    if (!gameObject.activeInHierarchy || _nativeCamera == null || !_nativeCamera.IsOpen)
                    {
                        StopWebcam();
                        yield break;
                    }

                    if (_nativeCamera.FrameCount >= 1 && _nativeCamera.UpdateTexture())
                    {
                        _activeCameraCursor = cursor;
                        _usingNativeDirectShow = true;
                        _usingWebcam = true;
                        _receivedValidFrame = true;
                        _verifiedWebcamDevice = devName;
                        _lastStandbyState = _nativeCamera.IsLikelyStandby;
                        _preferFrontCamera = IsFrontDeviceName(devName);
                        _isMirroredHorizontally = _preferFrontCamera;
                        LoadSavedRotationOffsetForDevice(devName);
                        RevealNativeCameraPreview();
                        UpdateCameraPreviewTransform();
                        yield break;
                    }

                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                _nativeCamera.Close();
            }
        }

        private IEnumerator ProbeAndStartWebcamRoutine()
        {
            _usingWebcam = false;
            _usingNativeDirectShow = false;
            _receivedValidFrame = false;

            if (cameraRawImage == null)
            {
                ShowFallbackBackdrop("Arahkan kamera ke kartu fisik budaya");
                yield break;
            }

            WebCamDevice[] devices;
            try
            {
                devices = WebCamTexture.devices;
            }
            catch
            {
                ShowFallbackBackdrop("Kamera tidak terdeteksi. Ketuk Pilih Kartu di kanan atas");
                yield break;
            }

            if (devices == null || devices.Length == 0)
            {
                ShowFallbackBackdrop("Kamera tidak tersedia. Ketuk Pilih Kartu di kanan atas");
                yield break;
            }

            _orderedWebcamNames.Clear();
            _orderedWebcamNames.AddRange(OrderCameraDevices(devices));
            Vector2Int[] physicalCandidates =
            {
                Vector2Int.zero,           // Native / default camera negotiation
                new Vector2Int(640, 480),  // Standard VGA fallback
                new Vector2Int(1280, 720)  // HD fallback
            };
            Vector2Int[] vuforiaFriendlyVirtualCandidates =
            {
                Vector2Int.zero,
                new Vector2Int(1280, 720)
            };
            Vector2Int[] dsOnlyVirtualCandidates =
            {
                Vector2Int.zero
            };

            for (int d = 0; d < _orderedWebcamNames.Count; d++)
            {
                string devName = _orderedWebcamNames[d];
                bool isDsOnly = IsDirectShowOnlyVirtualDevice(devName);
                bool isVirtual = IsVirtualDeviceName(devName);
                Vector2Int[] candidates = isDsOnly ? dsOnlyVirtualCandidates : (isVirtual ? vuforiaFriendlyVirtualCandidates : physicalCandidates);
                float timeout = isDsOnly ? 0.45f : (isVirtual ? 1.2f : 1.4f);

                for (int r = 0; r < candidates.Length; r++)
                {
                    StopWebcam();
                    Vector2Int res = candidates[r];

                    try
                    {
                        _webCam = res == Vector2Int.zero
                            ? new WebCamTexture(devName)
                            : new WebCamTexture(devName, res.x, res.y, 30);
                        _webCam.Play();
                    }
                    catch
                    {
                        StopWebcam();
                        continue;
                    }

                    // Require >= 2 live updated frames AND non-dead pixels (or >= 6 advancing updates in dark room)
                    // so DirectShow SampleCB buffer-mismatch black textures (1 clear frame + pure 0,0,0) are rejected.
                    int updateFrames = 0;
                    float elapsed = 0f;
                    while (elapsed < timeout)
                    {
                        if (!gameObject.activeInHierarchy || _webCam == null)
                        {
                            StopWebcam();
                            yield break;
                        }

                        if (_webCam.isPlaying && _webCam.width > 16 && _webCam.height > 16 && _webCam.didUpdateThisFrame)
                        {
                            updateFrames++;
                            if (updateFrames >= 2 && (HasNonBlackPixels(_webCam) || updateFrames >= 6))
                            {
                                _activeCameraCursor = d;
                                _verifiedWebcamDevice = devName;
                                _usingWebcam = true;
                                _receivedValidFrame = true;
                                _preferFrontCamera = IsFrontFacingDevice(devName);
                                _isMirroredHorizontally = _preferFrontCamera;
                                LoadSavedRotationOffsetForDevice(devName);
                                RevealWebcamPreview();
                                UpdateCameraPreviewTransform();
                                yield break;
                            }
                        }

                        elapsed += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }
            }

            // No device delivered valid frames (e.g., virtual camera disconnected / no physical webcam)
            StopWebcam();
            ShowFallbackBackdrop("Kamera belum aktif. Ketuk shutter atau Pilih Kartu di kanan atas");
        }

        private IEnumerator StartSingleWebcamDeviceRoutine(string devName, float timeout)
        {
            StopWebcam();
            if (string.IsNullOrEmpty(devName))
            {
                ShowFallbackBackdrop("Kamera belum aktif. Ketuk shutter atau Pilih Kartu di kanan atas");
                yield break;
            }

            try
            {
                _webCam = new WebCamTexture(devName);
                _webCam.Play();
            }
            catch
            {
                StopWebcam();
                ShowFallbackBackdrop("Kamera belum aktif. Ketuk shutter atau Pilih Kartu di kanan atas");
                yield break;
            }

            int updateFrames = 0;
            float elapsed = 0f;
            while (elapsed < timeout)
            {
                if (!gameObject.activeInHierarchy || _webCam == null)
                {
                    StopWebcam();
                    yield break;
                }

                if (_webCam.isPlaying && _webCam.width > 16 && _webCam.height > 16 && _webCam.didUpdateThisFrame)
                {
                    updateFrames++;
                    if (updateFrames >= 2 && (HasNonBlackPixels(_webCam) || updateFrames >= 6))
                    {
                        _verifiedWebcamDevice = devName;
                        _usingWebcam = true;
                        _receivedValidFrame = true;
                        _preferFrontCamera = IsFrontFacingDevice(devName);
                        _isMirroredHorizontally = _preferFrontCamera;
                        LoadSavedRotationOffsetForDevice(devName);
                        RevealWebcamPreview();
                        UpdateCameraPreviewTransform();
                        yield break;
                    }
                }

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            StopWebcam();
            ShowFallbackBackdrop("Kamera belum aktif. Ketuk shutter atau Pilih Kartu di kanan atas");
        }

        private static bool IsDirectShowOnlyVirtualDevice(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("vivo Virtual", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Office Kit", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsVuforiaFriendlyPhoneCam(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("Iriun", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("DroidCam", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("EpocCam", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsVirtualDeviceName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("OBS", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("ManyCam", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Snap", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool HasNonBlackPixels(WebCamTexture tex)
        {
            if (tex == null || tex.width <= 16 || tex.height <= 16) return false;
            try
            {
                int w = tex.width;
                int h = tex.height;
                Color[] samples =
                {
                    tex.GetPixel(w / 2, h / 2),
                    tex.GetPixel(w / 4, h / 4),
                    tex.GetPixel(3 * w / 4, h / 4),
                    tex.GetPixel(w / 4, 3 * h / 4),
                    tex.GetPixel(3 * w / 4, 3 * h / 4)
                };
                for (int i = 0; i < samples.Length; i++)
                {
                    if (samples[i].r + samples[i].g + samples[i].b > 0.02f)
                    {
                        return true;
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        private static List<string> OrderCameraDevices(WebCamDevice[] devices)
        {
            List<string> priorityRearAndPhone = new List<string>();
            List<string> physicalOtherAndObs = new List<string>();
            List<string> dsOnlyVirtual = new List<string>();

            for (int i = 0; i < devices.Length; i++)
            {
                string name = devices[i].name ?? string.Empty;
                if (IsDirectShowOnlyVirtualDevice(name))
                {
                    dsOnlyVirtual.Add(name);
                }
                else if (IsVuforiaFriendlyPhoneCam(name) || (!IsVirtualDeviceName(name) && !devices[i].isFrontFacing))
                {
                    priorityRearAndPhone.Add(name);
                }
                else
                {
                    physicalOtherAndObs.Add(name);
                }
            }

            List<string> result = new List<string>(devices.Length);
            result.AddRange(priorityRearAndPhone);
            result.AddRange(physicalOtherAndObs);
            result.AddRange(dsOnlyVirtual);
            return result;
        }

        private static bool IsFrontDeviceName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.IndexOf("Front", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Depan", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("FaceTime", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Selfie", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void OrderNativeCameraIndices(string[] names, List<int> ordered)
        {
            ordered.Clear();
            List<int> physicalRear = new List<int>();
            List<int> virtualCams = new List<int>();
            List<int> physicalFront = new List<int>();

            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i] ?? string.Empty;
                if (IsVirtualDeviceName(n))
                {
                    virtualCams.Add(i);
                }
                else if (IsFrontDeviceName(n))
                {
                    physicalFront.Add(i);
                }
                else
                {
                    physicalRear.Add(i);
                }
            }

            ordered.AddRange(physicalRear);
            ordered.AddRange(virtualCams);
            ordered.AddRange(physicalFront);
        }

        private void RevealNativeCameraPreview()
        {
            if (cameraRawImage == null || _nativeCamera == null || _nativeCamera.OutputTexture == null) return;
            if (screenBackgroundImage != null) screenBackgroundImage.color = Color.black;
            cameraRawImage.texture = _nativeCamera.OutputTexture;
            cameraRawImage.color = Color.white;
            cameraRawImage.gameObject.SetActive(true);
            if (fallbackBackdrop != null) fallbackBackdrop.SetActive(false);
            RefreshActiveCameraStatusHint();
        }

        private static bool IsFrontFacingDevice(string name)
        {
            if (IsFrontDeviceName(name)) return true;
            try
            {
                WebCamDevice[] devs = WebCamTexture.devices;
                if (devs != null)
                {
                    for (int i = 0; i < devs.Length; i++)
                    {
                        if (string.Equals(devs[i].name, name, StringComparison.OrdinalIgnoreCase))
                        {
                            return devs[i].isFrontFacing;
                        }
                    }
                }
            }
            catch
            {
                // Ignore enumeration error
            }
            return false;
        }

        private string GetRotationPrefKey(string devName)
        {
            return "NyawangCamRotOffset_" + (string.IsNullOrEmpty(devName) ? "default" : devName);
        }

        private string GetMirrorPrefKey(string devName)
        {
            return "NyawangCamMirrorH_v2_" + (string.IsNullOrEmpty(devName) ? "default" : devName);
        }

        private void LoadSavedRotationOffsetForDevice(string devName)
        {
            _manualRotateOffsetQuarterTurns = PlayerPrefs.GetInt(GetRotationPrefKey(devName), 0) & 3;
            int defaultMirror = (_usingNativeDirectShow && IsVirtualDeviceName(devName)) ? 1 : 0;
            _manualMirrorFix = PlayerPrefs.GetInt(GetMirrorPrefKey(devName), defaultMirror) != 0;
            UpdateMirrorButtonLabel();
        }

        private void HandleViewportOrientationChanged(bool isLandscape)
        {
            ApplyAdaptiveCameraLayout(isLandscape);
            UpdateCameraPreviewTransform();
            RefreshActiveCameraStatusHint();
        }

        private void CycleOrientationMode()
        {
            if (_cameraOrientationPref == ViewportOrientationMode.Auto)
                _cameraOrientationPref = ViewportOrientationMode.Landscape;
            else if (_cameraOrientationPref == ViewportOrientationMode.Landscape)
                _cameraOrientationPref = ViewportOrientationMode.Portrait;
            else
                _cameraOrientationPref = ViewportOrientationMode.Auto;

            if (viewportFitter == null) viewportFitter = FindFirstObjectByType<ResponsiveViewportFitter>();
            if (viewportFitter != null)
            {
                viewportFitter.SetOrientationMode(_cameraOrientationPref);
                ApplyAdaptiveCameraLayout(viewportFitter.IsLandscapeActive);
            }

            UpdateOrientationButtonLabel();
            UpdateCameraPreviewTransform();
        }

        private void CycleManualRotationOffset()
        {
            _manualRotateOffsetQuarterTurns = (_manualRotateOffsetQuarterTurns + 1) & 3;
            PlayerPrefs.SetInt(GetRotationPrefKey(_verifiedWebcamDevice), _manualRotateOffsetQuarterTurns);
            PlayerPrefs.Save();
            UpdateCameraPreviewTransform();
            RefreshActiveCameraStatusHint();
        }

        private void ToggleManualMirror()
        {
            _manualMirrorFix = !_manualMirrorFix;
            PlayerPrefs.SetInt(GetMirrorPrefKey(_verifiedWebcamDevice), _manualMirrorFix ? 1 : 0);
            PlayerPrefs.Save();
            UpdateMirrorButtonLabel();
            UpdateCameraPreviewTransform();
        }

        private void UpdateMirrorButtonLabel()
        {
            if (mirrorToggleLabel == null) return;
            bool effectiveMirror = _isMirroredHorizontally ^ _manualMirrorFix;
            mirrorToggleLabel.text = effectiveMirror ? "Flip*" : "Flip";
        }

        private void UpdateOrientationButtonLabel()
        {
            if (orientationModeLabel == null) return;
            orientationModeLabel.text = _cameraOrientationPref switch
            {
                ViewportOrientationMode.Portrait => "Potret",
                ViewportOrientationMode.Landscape => "Lanskap",
                _ => (viewportFitter != null && viewportFitter.IsLandscapeActive) ? "Auto:L" : "Auto"
            };
        }

        public void ApplyAdaptiveCameraLayout(bool isLandscape)
        {
            _lastAppliedLandscape = isLandscape;
            UpdateOrientationButtonLabel();

            if (backButton != null)
            {
                RectTransform rt = backButton.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = isLandscape ? new Vector2(20f, -18f) : new Vector2(16f, -46f);
                rt.sizeDelta = new Vector2(31f, 31f);
            }

            if (simDrawerToggleButton != null)
            {
                RectTransform rt = simDrawerToggleButton.GetComponent<RectTransform>();
                if (isLandscape)
                {
                    rt.anchorMin = new Vector2(0f, 0f);
                    rt.anchorMax = new Vector2(0f, 0f);
                    rt.pivot = new Vector2(0f, 0f);
                    rt.anchoredPosition = new Vector2(20f, 18f);
                }
                else
                {
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(-16f, -46f);
                }
                rt.sizeDelta = new Vector2(88f, 31f);
            }

            if (orientationModeButton != null)
            {
                RectTransform rt = orientationModeButton.GetComponent<RectTransform>();
                if (isLandscape)
                {
                    rt.anchorMin = new Vector2(0f, 0f);
                    rt.anchorMax = new Vector2(0f, 0f);
                    rt.pivot = new Vector2(0f, 0f);
                    rt.anchoredPosition = new Vector2(114f, 18f);
                }
                else
                {
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(-110f, -46f);
                }
                rt.sizeDelta = new Vector2(72f, 31f);
            }

            if (rotateCorrectionButton != null)
            {
                RectTransform rt = rotateCorrectionButton.GetComponent<RectTransform>();
                if (isLandscape)
                {
                    rt.anchorMin = new Vector2(0f, 0f);
                    rt.anchorMax = new Vector2(0f, 0f);
                    rt.pivot = new Vector2(0f, 0f);
                    rt.anchoredPosition = new Vector2(192f, 18f);
                }
                else
                {
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(-188f, -46f);
                }
                rt.sizeDelta = new Vector2(44f, 31f);
            }

            if (mirrorToggleButton != null)
            {
                RectTransform rt = mirrorToggleButton.GetComponent<RectTransform>();
                if (isLandscape)
                {
                    rt.anchorMin = new Vector2(0f, 0f);
                    rt.anchorMax = new Vector2(0f, 0f);
                    rt.pivot = new Vector2(0f, 0f);
                    rt.anchoredPosition = new Vector2(242f, 18f);
                }
                else
                {
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(-238f, -46f);
                }
                rt.sizeDelta = new Vector2(46f, 31f);
            }

            if (shutterButton != null)
            {
                RectTransform rt = shutterButton.GetComponent<RectTransform>();
                if (isLandscape)
                {
                    rt.anchorMin = new Vector2(1f, 0.5f);
                    rt.anchorMax = new Vector2(1f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(-56f, 0f);
                }
                else
                {
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0f);
                    rt.anchoredPosition = new Vector2(0f, 39f);
                }
                rt.sizeDelta = new Vector2(65f, 65f);
            }

            if (utilityButton != null)
            {
                RectTransform rt = utilityButton.GetComponent<RectTransform>();
                if (isLandscape)
                {
                    rt.anchorMin = new Vector2(1f, 0.5f);
                    rt.anchorMax = new Vector2(1f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(-56f, -76f);
                }
                else
                {
                    rt.anchorMin = new Vector2(1f, 0f);
                    rt.anchorMax = new Vector2(1f, 0f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(-(26f + 18f), 53f + 18f);
                }
                rt.sizeDelta = new Vector2(36f, 36f);
            }

            if (hintPillRect != null)
            {
                hintPillRect.anchorMin = new Vector2(0.5f, 0f);
                hintPillRect.anchorMax = new Vector2(0.5f, 0f);
                hintPillRect.pivot = new Vector2(0.5f, 0f);
                hintPillRect.anchoredPosition = isLandscape ? new Vector2(0f, 18f) : new Vector2(0f, 118f);
                hintPillRect.sizeDelta = isLandscape ? new Vector2(280f, 28f) : new Vector2(284f, 30f);
            }

            if (notifBarCameraHintRect != null)
            {
                notifBarCameraHintRect.anchorMin = new Vector2(0.5f, 0f);
                notifBarCameraHintRect.anchorMax = new Vector2(0.5f, 0f);
                notifBarCameraHintRect.pivot = new Vector2(0.5f, 0f);
                notifBarCameraHintRect.anchoredPosition = isLandscape ? new Vector2(0f, 14f) : new Vector2(0f, 114f);
                notifBarCameraHintRect.sizeDelta = isLandscape ? new Vector2(132f, 37f) : new Vector2(144f, 40.4f);
            }

            if (liveCardActionBar != null)
            {
                RectTransform barRt = liveCardActionBar.GetComponent<RectTransform>();
                barRt.anchorMin = new Vector2(0.5f, 0f);
                barRt.anchorMax = new Vector2(0.5f, 0f);
                barRt.pivot = new Vector2(0.5f, 0f);
                barRt.anchoredPosition = isLandscape ? new Vector2(0f, 52f) : new Vector2(0f, 154f);
                barRt.sizeDelta = isLandscape ? new Vector2(320f, 40f) : new Vector2(344f, 44f);
            }

            if (reticleImage != null)
            {
                RectTransform rt = reticleImage.rectTransform;
                if (isLandscape)
                {
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = new Vector2(0f, 12f);
                    rt.sizeDelta = new Vector2(228f, 200f);
                }
                else
                {
                    rt.anchorMin = new Vector2(0.5f, 1f);
                    rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(0f, -313f);
                    rt.sizeDelta = new Vector2(262f, 229f);
                }
            }
        }

        private void SetHintStatus(string message, bool allowGraphicalBanner)
        {
            if (hintStatusText != null && !string.IsNullOrEmpty(message))
            {
                hintStatusText.text = message;
            }

            bool showGraphic = allowGraphicalBanner && notifBarCameraHintRect != null && !_isScanning && _activeLiveItem == null;
            if (notifBarCameraHintRect != null)
            {
                notifBarCameraHintRect.gameObject.SetActive(showGraphic);
            }
            if (hintPillRect != null)
            {
                hintPillRect.gameObject.SetActive(!showGraphic);
            }
        }

        private void RefreshActiveCameraStatusHint()
        {
            if (hintStatusText == null) return;
            if (_usingVuforia)
            {
                if (Application.isEditor)
                {
                    string dev = vuforiaBridge != null ? vuforiaBridge.ActiveWebcamDeviceName : string.Empty;
                    string src = string.IsNullOrEmpty(dev) ? "Vuforia AR aktif" : $"Vuforia AR ({dev})";
                    SetHintStatus($"{src} • Arahkan ke kartu budaya", false);
                }
                else
                {
                    SetHintStatus("Arahkan kotak bidik ke kartu fisik budaya", true);
                }
                return;
            }
            if (_usingNativeDirectShow && _nativeCamera != null)
            {
                if (_nativeCamera.IsLikelyStandby)
                {
                    SetHintStatus("Kamera virtual siap. Aktifkan di HP atau Pilih Kartu", false);
                }
                else if (_preferFrontCamera)
                {
                    SetHintStatus("Kamera depan aktif. Arahkan kartu ke bingkai", false);
                }
                else
                {
                    SetHintStatus("Arahkan kotak bidik ke kartu fisik budaya", _receivedValidFrame);
                }
                return;
            }

            if (_preferFrontCamera)
            {
                SetHintStatus("Kamera depan aktif. Arahkan kartu ke bingkai", false);
            }
            else
            {
                SetHintStatus("Arahkan kotak bidik ke kartu fisik budaya", _receivedValidFrame);
            }
        }

        private void RevealWebcamPreview()
        {
            if (cameraRawImage == null || _webCam == null) return;
            if (screenBackgroundImage != null) screenBackgroundImage.color = Color.black;
            cameraRawImage.texture = _webCam;
            cameraRawImage.color = Color.white;
            cameraRawImage.gameObject.SetActive(true);
            if (fallbackBackdrop != null) fallbackBackdrop.SetActive(false);
            RefreshActiveCameraStatusHint();
        }

        private void UpdateCameraPreviewTransform()
        {
            if (cameraRawImage == null) return;
            if (_containerRt == null) _containerRt = GetComponent<RectTransform>();
            float parentW = _containerRt != null && _containerRt.rect.width > 10f ? _containerRt.rect.width : 412f;
            float parentH = _containerRt != null && _containerRt.rect.height > 10f ? _containerRt.rect.height : 917f;
            bool viewportLandscape = parentW > parentH;

            if (_usingNativeDirectShow && _nativeCamera != null && _nativeCamera.OutputTexture != null)
            {
                // vivo Virtual Camera delivers raw 1280x720 sideways (90 deg CW when holding phone Portrait):
                // rotate 270 (= +90 deg CCW in Unity UI) so upright scene displays vertically in Portrait mode,
                // and apply horizontal mirror calibration so text renders non-mirrored.
                int baseRot = (!viewportLandscape && IsVirtualDeviceName(_verifiedWebcamDevice)) ? 270 : 0;
                int totalRot = (baseRot + _manualRotateOffsetQuarterTurns * 90) % 360;
                bool effectiveMirror = _isMirroredHorizontally ^ _manualMirrorFix;
                ApplyPreviewGeometry(_nativeCamera.Width, _nativeCamera.Height, totalRot, false, effectiveMirror);
                return;
            }
            if (_webCam == null || _webCam.width <= 16 || _webCam.height <= 16) return;
            int wcBaseRot = _webCam.videoRotationAngle;
            if (wcBaseRot == 0 && !viewportLandscape && IsVirtualDeviceName(_verifiedWebcamDevice))
            {
                wcBaseRot = 270;
            }
            int wcTotalRot = (wcBaseRot + _manualRotateOffsetQuarterTurns * 90) % 360;
            bool wcMirror = _isMirroredHorizontally ^ _manualMirrorFix;
            ApplyPreviewGeometry(_webCam.width, _webCam.height, wcTotalRot, _webCam.videoVerticallyMirrored, wcMirror);
        }

        private void ApplyPreviewGeometry(int texW, int texH, int rot, bool flipY, bool mirrorX)
        {
            if (texW <= 16 || texH <= 16) return;
            if (_containerRt == null) _containerRt = GetComponent<RectTransform>();
            float parentW = _containerRt != null && _containerRt.rect.width > 10f ? _containerRt.rect.width : 412f;
            float parentH = _containerRt != null && _containerRt.rect.height > 10f ? _containerRt.rect.height : 917f;

            bool rotated = rot == 90 || rot == 270;
            float needW = rotated ? parentH : parentW;
            float needH = rotated ? parentW : parentH;

            float texAspect = (float)texW / Mathf.Max(1, texH);
            float finalW;
            float finalH;
            if (needW / needH > texAspect)
            {
                finalW = needW;
                finalH = needW / texAspect;
            }
            else
            {
                finalH = needH;
                finalW = needH * texAspect;
            }

            RectTransform rt = cameraRawImage.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(finalW, finalH);
            rt.localEulerAngles = new Vector3(0f, 0f, -rot);

            cameraRawImage.uvRect = ComputePreviewUvRect(rot, flipY, mirrorX);
        }

        public static Rect ComputePreviewUvRect(int rot, bool flipY, bool mirrorX)
        {
            bool rotated = rot == 90 || rot == 270;
            // When RawImage is rotated 90 or 270 deg for Portrait display, texture V runs along screen X
            // and texture U runs along screen Y. Apply screen-space horizontal mirror on V when rotated,
            // and on U when unrotated (Landscape), so Left<->Right mirror never flips upside down!
            bool effectiveFlipU = !rotated && mirrorX;
            bool effectiveFlipV = flipY ^ (rotated && mirrorX);

            float u = effectiveFlipU ? 1f : 0f;
            float uw = effectiveFlipU ? -1f : 1f;
            float v = effectiveFlipV ? 1f : 0f;
            float vh = effectiveFlipV ? -1f : 1f;
            return new Rect(u, v, uw, vh);
        }

        private void ShowFallbackBackdrop(string statusMessage)
        {
            if (screenBackgroundImage != null) screenBackgroundImage.color = Color.black;
            if (cameraRawImage != null)
            {
                cameraRawImage.texture = null;
                cameraRawImage.gameObject.SetActive(false);
            }
            if (fallbackBackdrop != null) fallbackBackdrop.SetActive(true);
            SetHintStatus(statusMessage, false);
        }

        private void StopWebcam()
        {
            if (_nativeCamera != null)
            {
                _nativeCamera.Close();
            }
            if (_webCam != null)
            {
                if (_webCam.isPlaying) _webCam.Stop();
                Destroy(_webCam);
                _webCam = null;
            }
            if (cameraRawImage != null)
            {
                cameraRawImage.texture = null;
                cameraRawImage.gameObject.SetActive(false);
            }
            _usingNativeDirectShow = false;
            _usingWebcam = false;
            _receivedValidFrame = false;
        }

        public void HandleFlipCameraClicked()
        {
            if (_isScanning) return;
            if (utilityButton != null && gameObject.activeInHierarchy)
            {
                if (_flipSpinCo != null) StopCoroutine(_flipSpinCo);
                _flipSpinCo = StartCoroutine(SpinFlipIconRoutine());
            }
            SwitchCamera();
        }

        public void SwitchCamera()
        {
            bool targetFront = !_preferFrontCamera;

            if (_usingVuforia)
            {
                if (Application.isEditor)
                {
                    if (vuforiaBridge != null) vuforiaBridge.DeactivateAR();
                    _usingVuforia = false;
                    if (_cameraInitCo != null) StopCoroutine(_cameraInitCo);
                    if (NativeDirectShowCamera.IsSupportedPlatform)
                    {
                        _cameraInitCo = StartCoroutine(ProbeAndStartNativeDirectShowRoutine());
                    }
                    else
                    {
                        _cameraInitCo = StartCoroutine(ProbeAndStartWebcamRoutine());
                    }
                    return;
                }

                // Vuforia operates rear AR tracking; switching to front switches to WebCamTexture front camera.
                WebCamDevice[] mobileDevs = WebCamTexture.devices;
                if (mobileDevs != null && mobileDevs.Length >= 2)
                {
                    if (vuforiaBridge != null) vuforiaBridge.DeactivateAR();
                    _usingVuforia = false;
                    _orderedWebcamNames.Clear();
                    _orderedWebcamNames.AddRange(OrderCameraDevices(mobileDevs));
                }
            }

            if (_usingNativeDirectShow && _nativeCamera != null && _orderedNativeIndices.Count >= 2)
            {
                int targetCursor = FindCameraCursorForFacing(_orderedNativeIndices.Count, i =>
                {
                    string n = GetNativeName(_orderedNativeIndices[i]);
                    return IsFrontDeviceName(n) == targetFront;
                }, _activeCameraCursor);

                _activeCameraCursor = targetCursor;
                int nextIdx = _orderedNativeIndices[_activeCameraCursor];
                if (_nativeCamera.OpenDevice(nextIdx, 1280, 720))
                {
                    _receivedValidFrame = false;
                    _verifiedWebcamDevice = _nativeCamera.CurrentDeviceName;
                    _preferFrontCamera = IsFrontDeviceName(_verifiedWebcamDevice);
                    _isMirroredHorizontally = _preferFrontCamera;
                    LoadSavedRotationOffsetForDevice(_verifiedWebcamDevice);
                    UpdateCameraPreviewTransform();
                    RefreshActiveCameraStatusHint();
                }
                return;
            }

            if (_orderedWebcamNames.Count >= 2)
            {
                int targetCursor = FindCameraCursorForFacing(_orderedWebcamNames.Count, i =>
                    IsFrontFacingDevice(_orderedWebcamNames[i]) == targetFront, _activeCameraCursor);

                _activeCameraCursor = targetCursor;
                string nextDev = _orderedWebcamNames[_activeCameraCursor];
                if (_cameraInitCo != null) StopCoroutine(_cameraInitCo);
                _preferFrontCamera = IsFrontFacingDevice(nextDev);
                _isMirroredHorizontally = _preferFrontCamera;
                LoadSavedRotationOffsetForDevice(nextDev);
                _cameraInitCo = StartCoroutine(StartSingleWebcamDeviceRoutine(nextDev, 1.4f));
                return;
            }

            // Single camera exposed to OS (e.g. vivo Virtual Camera on PC does not expose front/rear lens switching via DirectShow).
            // Never fake a camera switch by mirroring the rear camera preview!
            SetHintStatus(!string.IsNullOrEmpty(_verifiedWebcamDevice) && IsVirtualDeviceName(_verifiedWebcamDevice)
                ? "Hanya 1 kamera virtual di PC. Ganti depan/belakang lewat HP"
                : "Perangkat ini hanya memiliki 1 kamera", false);
        }

        private string GetNativeName(int devIdx)
        {
            return _nativeCamera != null ? _nativeCamera.GetDeviceName(devIdx) : string.Empty;
        }

        private static int FindCameraCursorForFacing(int count, Func<int, bool> matchesDesired, int currentCursor)
        {
            for (int i = 0; i < count; i++)
            {
                int idx = (currentCursor + 1 + i) % count;
                if (idx != currentCursor && matchesDesired(idx))
                {
                    return idx;
                }
            }
            return (currentCursor + 1) % count;
        }

        private IEnumerator SpinFlipIconRoutine()
        {
            if (utilityButton == null) yield break;
            RectTransform rt = utilityButton.GetComponent<RectTransform>();
            float startZ = rt.localEulerAngles.z;
            float endZ = startZ + 180f;
            float elapsed = 0f;
            const float dur = 0.34f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                rt.localEulerAngles = new Vector3(0f, 0f, Mathf.LerpUnclamped(startZ, endZ, eased));
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.14f;
                rt.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
            rt.localEulerAngles = new Vector3(0f, 0f, endZ % 360f);
            rt.localScale = Vector3.one;
            _flipSpinCo = null;
        }

        private void HandleShutterClicked()
        {
            if (_isScanning || _isCapturingPhoto || _items.Count == 0) return;

            CulturalItemData liveTarget = _activeLiveItem;
            if (liveTarget == null && _recentLiveItem != null && (Time.unscaledTime - _recentLiveSeenTime) <= 1.2f)
            {
                liveTarget = _recentLiveItem;
            }

            bool hasLiveCameraFeed = _usingVuforia || _usingWebcam || _usingNativeDirectShow;
            if (hasLiveCameraFeed && photoOverlayRoot != null && gameObject.activeInHierarchy)
            {
                StartCoroutine(CaptureAndShowARPhotoRoutine(liveTarget));
                return;
            }

            if (liveTarget != null)
            {
                _recentLiveItem = null;
                ClearLiveAROverlay();
                TriggerSimulatedScan(liveTarget);
                return;
            }

            CulturalItemData picked = null;
            for (int i = 0; i < _items.Count; i++)
            {
                int idx = (_nextCycleIndex + i) % _items.Count;
                CulturalItemData cand = _items[idx];
                if (_isUnlockedLookup == null || !_isUnlockedLookup(cand.id))
                {
                    picked = cand;
                    _nextCycleIndex = (idx + 1) % _items.Count;
                    break;
                }
            }

            if (picked == null)
            {
                picked = _items[_nextCycleIndex % _items.Count];
                _nextCycleIndex = (_nextCycleIndex + 1) % _items.Count;
            }

            TriggerSimulatedScan(picked);
        }

        private void ToggleSimDrawer()
        {
            if (simDrawerRoot == null) return;
            bool next = !simDrawerRoot.activeSelf;
            if (next) RebuildSimDrawerList();
            SetDrawerOpen(next);
        }

        private void SetDrawerOpen(bool open, bool instant = false)
        {
            if (simDrawerRoot == null) return;
            if (instant || !gameObject.activeInHierarchy)
            {
                simDrawerRoot.SetActive(open);
                return;
            }

            if (_drawerCo != null) StopCoroutine(_drawerCo);
            if (open)
            {
                simDrawerRoot.SetActive(true);
                RectTransform rt = simDrawerRoot.GetComponent<RectTransform>();
                CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(simDrawerRoot);
                _drawerCo = StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(
                    rt, cg, 0f, 1f, new Vector2(0f, 70f), new Vector2(0f, 114f), 0.22f, 0f, true));
            }
            else
            {
                _drawerCo = StartCoroutine(HideDrawerRoutine());
            }
        }

        private IEnumerator HideDrawerRoutine()
        {
            RectTransform rt = simDrawerRoot.GetComponent<RectTransform>();
            CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(simDrawerRoot);
            yield return NyawangUIAnimator.AnimateFadeSlide(
                rt, cg, 1f, 0f, new Vector2(0f, 114f), new Vector2(0f, 74f), 0.16f);
            simDrawerRoot.SetActive(false);
            _drawerCo = null;
        }

        private void RebuildSimDrawerList()
        {
            if (simListContainer == null || simItemButtonTemplate == null) return;

            for (int i = 0; i < _spawnedDrawerButtons.Count; i++)
            {
                if (_spawnedDrawerButtons[i] != null) Destroy(_spawnedDrawerButtons[i].gameObject);
            }
            _spawnedDrawerButtons.Clear();

            simItemButtonTemplate.gameObject.SetActive(false);

            for (int i = 0; i < _items.Count; i++)
            {
                CulturalItemData item = _items[i];
                Button btn = Instantiate(simItemButtonTemplate, simListContainer);
                btn.gameObject.SetActive(true);
                btn.name = "SimCard_" + item.id;

                bool unlocked = _isUnlockedLookup != null && _isUnlockedLookup(item.id);
                TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    label.text = unlocked ? $"{item.title} (Terbuka)" : $"{item.title} • {item.categoryLabel}";
                }

                CulturalItemData captured = item;
                btn.onClick.AddListener(() =>
                {
                    SetDrawerOpen(false);
                    TriggerSimulatedScan(captured);
                });
                _spawnedDrawerButtons.Add(btn);
            }
        }

        private void TriggerSimulatedScan(CulturalItemData item)
        {
            if (_isScanning || item == null) return;
            SetDrawerOpen(false, true);

            if (gameObject.activeInHierarchy)
            {
                if (_scanCo != null) StopCoroutine(_scanCo);
                _scanCo = StartCoroutine(PerformScanSequence(item));
            }
            else
            {
                OnCardScanned?.Invoke(item);
            }
        }

        private IEnumerator PerformScanSequence(CulturalItemData item)
        {
            _isScanning = true;

            if (reticleImage != null)
            {
                float t = 0f;
                while (t < 0.14f)
                {
                    t += Time.unscaledDeltaTime;
                    float s = Mathf.Lerp(1.03f, 0.90f, NyawangUIAnimator.EaseOutCubic(t / 0.14f));
                    reticleImage.rectTransform.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
            }

            if (shutterFlashImage != null)
            {
                float tIn = 0f;
                while (tIn < 0.08f)
                {
                    tIn += Time.unscaledDeltaTime;
                    Color c = shutterFlashImage.color;
                    c.a = Mathf.Lerp(0f, 0.65f, tIn / 0.08f);
                    shutterFlashImage.color = c;
                    yield return null;
                }
                float tOut = 0f;
                while (tOut < 0.16f)
                {
                    tOut += Time.unscaledDeltaTime;
                    Color c = shutterFlashImage.color;
                    c.a = Mathf.Lerp(0.65f, 0f, tOut / 0.16f);
                    shutterFlashImage.color = c;
                    yield return null;
                }
                Color done = shutterFlashImage.color;
                done.a = 0f;
                shutterFlashImage.color = done;
            }
            else
            {
                yield return new WaitForSecondsRealtime(0.20f);
            }

            if (reticleImage != null)
            {
                reticleImage.rectTransform.localScale = Vector3.one;
                reticleImage.color = Color.white;
            }
            _isScanning = false;
            OnCardScanned?.Invoke(item);
        }

        private IEnumerator CaptureAndShowARPhotoRoutine(CulturalItemData capturedCard)
        {
            _isCapturingPhoto = true;
            SetDrawerOpen(false, true);

            if (capturedCard != null)
            {
                OnCardUnlockedSilent?.Invoke(capturedCard);
            }

            bool prevHintPillActive = hintPillRect != null && hintPillRect.gameObject.activeSelf;
            bool prevNotifBannerActive = notifBarCameraHintRect != null && notifBarCameraHintRect.gameObject.activeSelf;
            bool prevActionBarActive = liveCardActionBar != null && liveCardActionBar.activeSelf;

            SetCameraHudActiveForCapture(false);
            if (hintPillRect != null) hintPillRect.gameObject.SetActive(false);
            if (notifBarCameraHintRect != null) notifBarCameraHintRect.gameObject.SetActive(false);
            if (liveCardActionBar != null) liveCardActionBar.SetActive(false);

            if (Application.isBatchMode)
            {
                yield return null;
            }
            else
            {
                yield return new WaitForEndOfFrame();
            }

            Texture2D capturedTex = CapturePhoneViewportTexture();

            SetCameraHudActiveForCapture(true);
            if (hintPillRect != null) hintPillRect.gameObject.SetActive(prevHintPillActive);
            if (notifBarCameraHintRect != null) notifBarCameraHintRect.gameObject.SetActive(prevNotifBannerActive);
            if (liveCardActionBar != null) liveCardActionBar.SetActive(prevActionBarActive);

            string cardSlug = capturedCard != null ? capturedCard.id : "nyawang";
            string fileName = $"NyawangSunda_{cardSlug}_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            SaveCapturedPhoto(capturedTex, fileName, out string savedPath, out string savedUri, out string displayLocation);

            ReleaseCapturedPhotoTexture();
            _capturedPhotoTex = capturedTex;
            _capturedPhotoItem = capturedCard;
            _lastSavedPhotoPath = savedPath;
            _lastSavedPhotoUri = savedUri;

            ShowCapturedPhotoOverlay(capturedTex, capturedCard, displayLocation);

            if (shutterFlashImage != null)
            {
                Color c = shutterFlashImage.color;
                c.a = 0.72f;
                shutterFlashImage.color = c;
                float t = 0f;
                while (t < 0.22f)
                {
                    t += Time.unscaledDeltaTime;
                    c.a = Mathf.Lerp(0.72f, 0f, t / 0.22f);
                    shutterFlashImage.color = c;
                    yield return null;
                }
                c.a = 0f;
                shutterFlashImage.color = c;
            }

            _isCapturingPhoto = false;
        }

        private void SetCameraHudActiveForCapture(bool visible)
        {
            if (backButton != null) backButton.gameObject.SetActive(visible);
            if (shutterButton != null) shutterButton.gameObject.SetActive(visible);
            if (utilityButton != null) utilityButton.gameObject.SetActive(visible);
            if (reticleImage != null) reticleImage.gameObject.SetActive(visible);
            if (simDrawerToggleButton != null) simDrawerToggleButton.gameObject.SetActive(visible);
            if (orientationModeButton != null) orientationModeButton.gameObject.SetActive(visible);
            if (rotateCorrectionButton != null) rotateCorrectionButton.gameObject.SetActive(visible);
            if (mirrorToggleButton != null) mirrorToggleButton.gameObject.SetActive(visible);
        }

        private Texture2D CapturePhoneViewportTexture()
        {
            if (_containerRt == null) _containerRt = GetComponent<RectTransform>();
            _containerRt.GetWorldCorners(_captureCornersScratch);

            int screenW = Mathf.Max(1, Screen.width);
            int screenH = Mathf.Max(1, Screen.height);
            int xMin = Mathf.Clamp(Mathf.CeilToInt(_captureCornersScratch[0].x), 0, screenW - 1);
            int yMin = Mathf.Clamp(Mathf.CeilToInt(_captureCornersScratch[0].y), 0, screenH - 1);
            int xMax = Mathf.Clamp(Mathf.FloorToInt(_captureCornersScratch[2].x), xMin + 1, screenW);
            int yMax = Mathf.Clamp(Mathf.FloorToInt(_captureCornersScratch[2].y), yMin + 1, screenH);
            int cropW = Mathf.Max(1, xMax - xMin);
            int cropH = Mathf.Max(1, yMax - yMin);

            Texture2D tex = new Texture2D(cropW, cropH, TextureFormat.RGB24, false);
            if (Application.isBatchMode)
            {
                return tex;
            }
            try
            {
                tex.ReadPixels(new Rect(xMin, yMin, cropW, cropH), 0, 0);
                tex.Apply(false, false);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[CameraARController] ReadPixels fallback: " + ex.Message);
            }
            return tex;
        }

        private static void SaveCapturedPhoto(
            Texture2D tex,
            string fileName,
            out string savedPath,
            out string savedUri,
            out string displayLocation)
        {
            savedPath = string.Empty;
            savedUri = string.Empty;
            displayLocation = string.Empty;
            if (tex == null) return;

            byte[] pngBytes = tex.EncodeToPNG();
            if (pngBytes == null || pngBytes.Length == 0) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            if (TrySavePhotoToAndroidGallery(pngBytes, fileName, out savedPath, out savedUri))
            {
                displayLocation = "Tersimpan di Galeri (Pictures/NyawangSunda)";
                return;
            }
#endif
            string picturesRoot = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            string baseDir = !string.IsNullOrEmpty(picturesRoot)
                ? Path.Combine(picturesRoot, "NyawangSunda_AR")
                : Path.Combine(Application.persistentDataPath, "NyawangSunda_AR");
            Directory.CreateDirectory(baseDir);
            savedPath = Path.Combine(baseDir, fileName);
            File.WriteAllBytes(savedPath, pngBytes);
            displayLocation = $"Tersimpan: Pictures/NyawangSunda_AR/{fileName}";
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static bool TrySavePhotoToAndroidGallery(byte[] pngBytes, string fileName, out string savedPath, out string savedUri)
        {
            savedPath = string.Empty;
            savedUri = string.Empty;
            try
            {
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
                using (AndroidJavaClass mediaImages = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
                using (AndroidJavaObject externalUri = mediaImages.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
                using (AndroidJavaObject values = new AndroidJavaObject("android.content.ContentValues"))
                {
                    values.Call("put", "_display_name", fileName);
                    values.Call("put", "mime_type", "image/png");
                    values.Call("put", "relative_path", "Pictures/NyawangSunda");

                    using (AndroidJavaObject uri = resolver.Call<AndroidJavaObject>("insert", externalUri, values))
                    {
                        if (uri != null)
                        {
                            using (AndroidJavaObject stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                            {
                                stream.Call("write", pngBytes);
                                stream.Call("flush");
                            }
                            savedUri = uri.Call<string>("toString") ?? string.Empty;
                            savedPath = Path.Combine("Pictures/NyawangSunda", fileName);
                            return true;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[CameraARController] MediaStore save fallback: " + ex.Message);
            }

            try
            {
                string fallbackDir = Path.Combine(Application.persistentDataPath, "NyawangSunda_AR");
                Directory.CreateDirectory(fallbackDir);
                savedPath = Path.Combine(fallbackDir, fileName);
                File.WriteAllBytes(savedPath, pngBytes);
                using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaClass scanner = new AndroidJavaClass("android.media.MediaScannerConnection"))
                {
                    scanner.CallStatic("scanFile", activity, new[] { savedPath }, new[] { "image/png" }, null);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }
#endif

        private void ShowCapturedPhotoOverlay(Texture2D tex, CulturalItemData item, string displayLocation)
        {
            if (photoOverlayRoot == null) return;
            if (photoPreviewRaw != null)
            {
                photoPreviewRaw.texture = tex;
            }
            if (photoPreviewAspectFitter != null && tex != null && tex.height > 0)
            {
                photoPreviewAspectFitter.aspectRatio = tex.width / (float)tex.height;
            }
            if (photoCaptionText != null)
            {
                photoCaptionText.text = item != null ? $"Foto AR • {item.title}" : "Foto AR • Nyawang Sunda";
            }
            if (photoSavedPathText != null)
            {
                photoSavedPathText.text = string.IsNullOrEmpty(displayLocation)
                    ? "Foto berhasil disimpan"
                    : displayLocation;
            }
            if (photoShareLabel != null)
            {
                photoShareLabel.text = Application.isMobilePlatform && !Application.isEditor ? "Bagikan" : "Buka Folder";
            }
            if (photoShareButton != null)
            {
                bool canShareOrOpen = !string.IsNullOrEmpty(_lastSavedPhotoUri) || !string.IsNullOrEmpty(_lastSavedPhotoPath);
                photoShareButton.gameObject.SetActive(canShareOrOpen);
            }
            if (photoInfoButton != null)
            {
                photoInfoButton.gameObject.SetActive(item != null);
            }
            photoOverlayRoot.SetActive(true);
        }

        public void ClearPhotoPreview()
        {
            if (photoPreviewRaw != null)
            {
                photoPreviewRaw.texture = null;
            }
            if (photoOverlayRoot != null)
            {
                photoOverlayRoot.SetActive(false);
            }
            _capturedPhotoItem = null;
            ReleaseCapturedPhotoTexture();
        }

        private void ReleaseCapturedPhotoTexture()
        {
            if (_capturedPhotoTex != null)
            {
                Destroy(_capturedPhotoTex);
                _capturedPhotoTex = null;
            }
        }

        private void HandlePhotoInfoClicked()
        {
            if (_capturedPhotoItem == null) return;
            CulturalItemData target = _capturedPhotoItem;
            ClearPhotoPreview();
            ClearLiveAROverlay();
            OnCardScanned?.Invoke(target);
        }

        private void HandleShareOrOpenPhoto()
        {
            if (Application.isBatchMode) return;

#if UNITY_ANDROID && !UNITY_EDITOR
            if (!string.IsNullOrEmpty(_lastSavedPhotoUri))
            {
                try
                {
                    using (AndroidJavaClass uriClass = new AndroidJavaClass("android.net.Uri"))
                    using (AndroidJavaObject uri = uriClass.CallStatic<AndroidJavaObject>("parse", _lastSavedPhotoUri))
                    using (AndroidJavaObject intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                    {
                        intent.Call<AndroidJavaObject>("setType", "image/png");
                        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri);
                        intent.Call<AndroidJavaObject>("addFlags", 1); // FLAG_GRANT_READ_URI_PERMISSION
                        using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                        using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                        using (AndroidJavaClass intentClass = new AndroidJavaClass("android.content.Intent"))
                        using (AndroidJavaObject chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Bagikan Foto AR Nyawang Sunda"))
                        {
                            activity.Call("startActivity", chooser);
                        }
                    }
                    return;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[CameraARController] Android share failed: " + ex.Message);
                }
            }
#endif
            if (!string.IsNullOrEmpty(_lastSavedPhotoPath))
            {
                string folder = Path.GetDirectoryName(_lastSavedPhotoPath);
                if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
                {
                    Application.OpenURL("file:///" + folder.Replace('\\', '/'));
                }
            }
        }
    }
}
