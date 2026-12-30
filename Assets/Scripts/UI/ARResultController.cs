using System;
using System.Collections;
using System.Collections.Generic;
using NyawangSunda.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public sealed class ARResultController : MonoBehaviour
    {
        public const float CollapsedSheetHeight = 72f;
        public const float ExpandedSheetHeight = 704f;
        private const float BaseStageFov = 34f;
        private const float MinZoom = 0.65f;
        private const float MaxZoom = 2.25f;
        private const float AutoRotateResumeDelay = 0.35f;
        private const float AutoRotateRampDuration = 0.45f;

        [Header("Backdrops & Header")]
        [SerializeField] private GameObject darkARBackdrop;
        [SerializeField] private GameObject creamStudioBackdrop;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text categoryText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text modeBadgeText;

        [Header("3D Preview Stage")]
        [SerializeField] private RawImage stageRawImage;
        [SerializeField] private Transform modelSpinRoot;
        [SerializeField] private Camera stageCamera;
        [SerializeField] private GameObject pedestalBase;
        [SerializeField] private GameObject pedestalTrim;
        [SerializeField] private GameObject liveSummonRing;
        [SerializeField] private GameObject senjataPlaceholder;
        [SerializeField] private GameObject batikPlaceholder;
        [SerializeField] private GameObject rumahPlaceholder;
        [SerializeField] private Button resetRotationButton;
        [SerializeField] private Button autoRotateToggleButton;
        [SerializeField] private TMP_Text autoRotateButtonText;
        [SerializeField] private GameObject rotateHintOverlay;

        [Header("Bottom Sheet")]
        [SerializeField] private RectTransform bottomSheetRect;
        [SerializeField] private Button sheetHeaderToggleButton;
        [SerializeField] private RectTransform arrowIconRect;
        [SerializeField] private TMP_Text sheetTitleText;
        [SerializeField] private TMP_Text sheetToggleHintText;
        [SerializeField] private TMP_Text definisiBodyText;
        [SerializeField] private TMP_Text ciriKhasBodyText;
        [SerializeField] private TMP_Text sejarahBodyText;
        [SerializeField] private ScrollRect infoScrollRect;

        private bool _isExpanded;
        private bool _isAutoRotating = true;
        private bool _isUsingLive6DOF;
        private CulturalCategory _activeLiveCategory = CulturalCategory.Senjata;
        private bool _isInteracting;
        private float _resumeAutoRotateAtTime = -10f;
        private float _targetZoom = 1f;
        private float _currentZoom = 1f;
        private bool _userHasRotated;
        private bool _isDraggingSheet;
        private float _dragStartY;
        private float _dragStartHeight;
        private float _targetSheetHeight = CollapsedSheetHeight;
        private float _currentSheetHeight = CollapsedSheetHeight;
        private float _sheetHeightVelocity;
        private float _yawAngle;
        private readonly Dictionary<string, GameObject> _dynamicModels = new Dictionary<string, GameObject>();
        private float _pitchAngle = 8f;
        private float _targetArrowZ;
        private float _arrowVelocity;
        private float _suppressClickUntilTime;
        private bool _pendingPopIn;
        private Coroutine _popInCo;
        private Coroutine _hintFadeCo;

        public bool IsSheetExpanded => _isExpanded;
        public float CurrentZoom => _currentZoom;
        public float TargetZoom => _targetZoom;
        public float CurrentYaw => _yawAngle;
        public bool IsAutoRotating => _isAutoRotating;

        public event Action OnBackRequested;

        public void Configure(
            GameObject darkBg,
            GameObject creamBg,
            Button backBtn,
            TMP_Text catTxt,
            TMP_Text titleTxt,
            TMP_Text badgeTxt,
            RawImage stageImg,
            Transform spinRoot,
            GameObject senjataGo,
            GameObject batikGo,
            GameObject rumahGo,
            Button resetBtn,
            Button autoRotBtn,
            TMP_Text autoRotTxt,
            GameObject hintBar,
            RectTransform sheetRt,
            Button sheetToggleBtn,
            RectTransform arrowRt,
            TMP_Text sheetTtlTxt,
            TMP_Text toggleHintTxt,
            TMP_Text defTxt,
            TMP_Text ciriTxt,
            TMP_Text sejTxt,
            ScrollRect infoScroll)
        {
            darkARBackdrop = darkBg;
            creamStudioBackdrop = creamBg;
            backButton = backBtn;
            categoryText = catTxt;
            titleText = titleTxt;
            modeBadgeText = badgeTxt;
            stageRawImage = stageImg;
            modelSpinRoot = spinRoot;
            senjataPlaceholder = senjataGo;
            batikPlaceholder = batikGo;
            rumahPlaceholder = rumahGo;
            resetRotationButton = resetBtn;
            autoRotateToggleButton = autoRotBtn;
            autoRotateButtonText = autoRotTxt;
            rotateHintOverlay = hintBar;
            bottomSheetRect = sheetRt;
            sheetHeaderToggleButton = sheetToggleBtn;
            arrowIconRect = arrowRt;
            sheetTitleText = sheetTtlTxt;
            sheetToggleHintText = toggleHintTxt;
            definisiBodyText = defTxt;
            ciriKhasBodyText = ciriTxt;
            sejarahBodyText = sejTxt;
            infoScrollRect = infoScroll;
        }

        public void ConfigurePedestal(GameObject baseGo, GameObject trimGo, Camera stageCam = null, GameObject summonRing = null)
        {
            pedestalBase = baseGo;
            pedestalTrim = trimGo;
            if (stageCam != null) stageCamera = stageCam;
            if (summonRing != null) liveSummonRing = summonRing;
        }

        private void Awake()
        {
            if (backButton != null) backButton.onClick.AddListener(() => OnBackRequested?.Invoke());
            if (sheetHeaderToggleButton != null)
            {
                sheetHeaderToggleButton.onClick.AddListener(HandleHeaderTap);
                ARSheetDragHandler sheetDrag = sheetHeaderToggleButton.gameObject.GetComponent<ARSheetDragHandler>();
                if (sheetDrag == null) sheetDrag = sheetHeaderToggleButton.gameObject.AddComponent<ARSheetDragHandler>();
                sheetDrag.OnDragBegin += HandleSheetDragBegin;
                sheetDrag.OnDragging += HandleSheetDragging;
                sheetDrag.OnDragEnd += HandleSheetDragEnd;
            }
            if (resetRotationButton != null) resetRotationButton.onClick.AddListener(ResetRotation);
            if (autoRotateToggleButton != null) autoRotateToggleButton.onClick.AddListener(ToggleAutoRotate);

            if (stageRawImage != null)
            {
                ARStageDragHandler drag = stageRawImage.GetComponent<ARStageDragHandler>();
                if (drag == null) drag = stageRawImage.gameObject.AddComponent<ARStageDragHandler>();
                drag.OnDragged += HandleStageDragged;
                drag.OnDoubleTapped += ResetRotation;
                drag.OnInteractionStart += HandleStageInteractionStart;
                drag.OnInteractionEnd += HandleStageInteractionEnd;
                drag.OnZoomDelta += ZoomStage;
            }
        }

        private void OnEnable()
        {
            if (_pendingPopIn)
            {
                _pendingPopIn = false;
                if (infoScrollRect != null)
                {
                    if (infoScrollRect.content != null)
                    {
                        LayoutRebuilder.ForceRebuildLayoutImmediate(infoScrollRect.content);
                    }
                    infoScrollRect.verticalNormalizedPosition = 1f;
                }
                if (modelSpinRoot != null)
                {
                    if (_popInCo != null) StopCoroutine(_popInCo);
                    _popInCo = StartCoroutine(PopIn3DModel());
                }
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _popInCo = null;
            _hintFadeCo = null;
            _pendingPopIn = false;
            _isInteracting = false;
            if (modelSpinRoot != null) modelSpinRoot.localScale = Vector3.one;
        }

        public void ShowItem(CulturalItemData item, bool studioPreviewMode)
        {
            if (item == null) return;
            ResetLive6DOFStage();
            _isInteracting = false;
            _resumeAutoRotateAtTime = -10f;
            _targetZoom = 1f;
            _currentZoom = 1f;
            SetPedestalVisible(true);
            ApplyStageCameraPreset(false);

            if (darkARBackdrop != null) darkARBackdrop.SetActive(!studioPreviewMode);
            if (creamStudioBackdrop != null) creamStudioBackdrop.SetActive(studioPreviewMode);

            if (categoryText != null)
            {
                categoryText.text = CulturalDatabase.GetCategoryLabel(item.category);
                categoryText.color = studioPreviewMode ? new Color32(0xA4, 0x42, 0x2A, 0xFF) : new Color32(0xCD, 0xA9, 0x35, 0xFF);
            }
            if (titleText != null)
            {
                titleText.text = item.title;
                titleText.color = studioPreviewMode ? new Color32(0x60, 0x32, 0x32, 0xFF) : Color.white;
            }
            if (sheetTitleText != null) sheetTitleText.text = item.title;
            if (modeBadgeText != null)
            {
                modeBadgeText.text = studioPreviewMode ? "PRATINJAU KOLEKSI 3D" : "OBJEK AR TERDETEKSI";
            }

            if (definisiBodyText != null) definisiBodyText.text = item.definisi;
            if (ciriKhasBodyText != null) ciriKhasBodyText.text = item.ciriKhas;
            if (sejarahBodyText != null) sejarahBodyText.text = item.sejarah;

            ShowCulturalModel(item);

            if (infoScrollRect != null)
            {
                if (infoScrollRect.content != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(infoScrollRect.content);
                }
                infoScrollRect.verticalNormalizedPosition = 1f;
            }

            ResetRotation();
            _userHasRotated = false;
            if (_hintFadeCo != null)
            {
                StopCoroutine(_hintFadeCo);
                _hintFadeCo = null;
            }
            if (rotateHintOverlay != null)
            {
                rotateHintOverlay.SetActive(true);
                NyawangUIAnimator.EnsureCanvasGroup(rotateHintOverlay).alpha = 1f;
            }

            SetSheetExpanded(false, true);

            if (modelSpinRoot != null && gameObject.activeInHierarchy)
            {
                _pendingPopIn = false;
                if (_popInCo != null) StopCoroutine(_popInCo);
                _popInCo = StartCoroutine(PopIn3DModel());
            }
            else
            {
                _pendingPopIn = true;
            }
        }

        public void SetPedestalVisible(bool visible)
        {
            if (pedestalBase == null && modelSpinRoot != null)
            {
                Transform b = modelSpinRoot.Find("PedestalBase");
                if (b != null) pedestalBase = b.gameObject;
            }
            if (pedestalTrim == null && modelSpinRoot != null)
            {
                Transform t = modelSpinRoot.Find("PedestalTrim");
                if (t != null) pedestalTrim = t.gameObject;
            }
            if (liveSummonRing == null && modelSpinRoot != null)
            {
                Transform ring = modelSpinRoot.Find("ARSummonRing");
                if (ring != null) liveSummonRing = ring.gameObject;
            }
            if (pedestalBase != null) pedestalBase.SetActive(false);
            if (pedestalTrim != null) pedestalTrim.SetActive(false);
            if (liveSummonRing != null) liveSummonRing.SetActive(!visible);
        }

        private void ApplyStageCameraPreset(bool elevatedLiveAR)
        {
            if (stageCamera == null && modelSpinRoot != null && modelSpinRoot.parent != null)
            {
                stageCamera = modelSpinRoot.parent.GetComponentInChildren<Camera>(true);
            }
            if (stageCamera == null) return;

            if (elevatedLiveAR)
            {
                // Elevated 21-degree downward look makes objects feel planted directly atop the physical card surface.
                stageCamera.transform.localPosition = new Vector3(0f, 1.48f, -3.45f);
                stageCamera.transform.localRotation = Quaternion.Euler(21f, 0f, 0f);
                stageCamera.fieldOfView = BaseStageFov;
            }
            else
            {
                stageCamera.transform.localPosition = new Vector3(0f, 0.56f, -3.50f);
                stageCamera.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
                stageCamera.fieldOfView = BaseStageFov;
            }
        }

        public void ShowLiveCardModel(CulturalItemData item)
        {
            if (item == null) return;
            _isInteracting = false;
            _resumeAutoRotateAtTime = -10f;
            _targetZoom = 1f;
            _currentZoom = 1f;
            _isUsingLive6DOF = false;
            _activeLiveCategory = item.category;
            SetPedestalVisible(false);
            ApplyStageCameraPreset(true);
            ShowCulturalModel(item);
            if (modelSpinRoot != null)
            {
                modelSpinRoot.localPosition = Vector3.zero;
                modelSpinRoot.localScale = Vector3.one;
            }
            _yawAngle = 0f;
            _pitchAngle = 0f;
            _isAutoRotating = false;
            ApplyStageRotation();
        }

        public void ApplyLive6DOFPose(Vector3 localPos, Quaternion localRot, float verticalFov, float viewportAspect, bool instant)
        {
            if (stageCamera == null && modelSpinRoot != null && modelSpinRoot.parent != null)
            {
                stageCamera = modelSpinRoot.parent.GetComponentInChildren<Camera>(true);
            }

            _isUsingLive6DOF = true;
            _isAutoRotating = false;

            if (stageCamera != null)
            {
                stageCamera.transform.localPosition = Vector3.zero;
                stageCamera.transform.localRotation = Quaternion.identity;
                stageCamera.fieldOfView = verticalFov;
                stageCamera.aspect = Mathf.Clamp(viewportAspect, 0.3f, 3.0f);
            }

            if (modelSpinRoot != null)
            {
                // Compensate studio showcase yaw so 3D models sit square and parallel with the physical card frame.
                float alignYaw = _activeLiveCategory == CulturalCategory.Senjata ? 20f : 25f;
                Quaternion alignedRot = localRot * Quaternion.Euler(0f, alignYaw, 0f);
                if (instant)
                {
                    modelSpinRoot.localPosition = localPos;
                    modelSpinRoot.localRotation = alignedRot;
                }
                else
                {
                    float posT = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
                    float rotT = 1f - Mathf.Exp(-9f * Time.unscaledDeltaTime);
                    modelSpinRoot.localPosition = Vector3.Lerp(modelSpinRoot.localPosition, localPos, posT);
                    modelSpinRoot.localRotation = Quaternion.Slerp(modelSpinRoot.localRotation, alignedRot, rotT);
                }
            }
        }

        public void ResetLive6DOFStage()
        {
            _isUsingLive6DOF = false;
            if (modelSpinRoot != null)
            {
                modelSpinRoot.localPosition = Vector3.zero;
                modelSpinRoot.localScale = Vector3.one;
            }
            if (stageCamera == null && modelSpinRoot != null && modelSpinRoot.parent != null)
            {
                stageCamera = modelSpinRoot.parent.GetComponentInChildren<Camera>(true);
            }
            if (stageCamera != null)
            {
                stageCamera.ResetAspect();
            }
        }

        public void StepLiveSpin(float deltaTime)
        {
            // Live AR stays planted on the card without auto-spinning.
            if (!_isUsingLive6DOF)
            {
                ApplyStageZoom(false);
            }
        }

        public void BeginLiveInteraction()
        {
            HandleStageInteractionStart();
        }

        public void EndLiveInteraction()
        {
            HandleStageInteractionEnd();
        }

        public void DragLiveModel(Vector2 delta)
        {
            _yawAngle -= delta.x * 0.50f;
            _pitchAngle = Mathf.Clamp(_pitchAngle + delta.y * 0.25f, -25f, 38f);
            _resumeAutoRotateAtTime = Time.unscaledTime + AutoRotateResumeDelay;
            ApplyStageRotation();
        }

        private void ShowCulturalModel(CulturalItemData item)
        {
            foreach (KeyValuePair<string, GameObject> kvp in _dynamicModels)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.SetActive(false);
                }
            }

            bool hasRealPrefab = item != null && item.modelPrefab != null && modelSpinRoot != null;
            if (senjataPlaceholder != null) senjataPlaceholder.SetActive(!hasRealPrefab && item.category == CulturalCategory.Senjata);
            if (batikPlaceholder != null) batikPlaceholder.SetActive(!hasRealPrefab && item.category == CulturalCategory.Batik);
            if (rumahPlaceholder != null) rumahPlaceholder.SetActive(!hasRealPrefab && item.category == CulturalCategory.RumahAdat);

            if (!hasRealPrefab)
            {
                return;
            }

            if (!_dynamicModels.TryGetValue(item.id, out GameObject modelInstance) || modelInstance == null)
            {
                modelInstance = ModelStageUtility.SpawnNormalizedModel(
                    item.modelPrefab,
                    modelSpinRoot,
                    "Model_" + item.id,
                    ModelStageUtility.GetDefaultStageExtent(item.category),
                    -0.32f,
                    ModelStageUtility.GetDefaultShowcaseEuler(item.category),
                    item.detailTexture,
                    item.animationClip);
                if (modelInstance != null)
                {
                    _dynamicModels[item.id] = modelInstance;
                }
            }

            if (modelInstance != null)
            {
                modelInstance.SetActive(true);
            }
        }

        private IEnumerator PopIn3DModel()
        {
            if (modelSpinRoot == null) yield break;
            float elapsed = 0f;
            float dur = 0.36f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float n = NyawangUIAnimator.EaseOutBack(Mathf.Clamp01(elapsed / dur), 1.3f);
                modelSpinRoot.localScale = Vector3.one * Mathf.LerpUnclamped(0.68f, 1f, n);
                yield return null;
            }
            modelSpinRoot.localScale = Vector3.one;
        }

        private void HandleHeaderTap()
        {
            if (_isDraggingSheet || Time.unscaledTime < _suppressClickUntilTime) return;
            SetSheetExpanded(!_isExpanded, false);
        }

        private void HandleSheetDragBegin(float screenY)
        {
            _isDraggingSheet = true;
            _dragStartY = screenY;
            _dragStartHeight = _currentSheetHeight;
        }

        private void HandleSheetDragging(float screenY)
        {
            float deltaY = screenY - _dragStartY;
            _currentSheetHeight = Mathf.Clamp(_dragStartHeight + deltaY, CollapsedSheetHeight, ExpandedSheetHeight);
            _targetSheetHeight = _currentSheetHeight;
            ApplySheetHeight(_currentSheetHeight);

            if (arrowIconRect != null)
            {
                float ratio = Mathf.InverseLerp(CollapsedSheetHeight, ExpandedSheetHeight, _currentSheetHeight);
                arrowIconRect.localEulerAngles = new Vector3(0f, 0f, ratio * 180f);
            }
        }

        private void HandleSheetDragEnd(float totalDeltaY)
        {
            _isDraggingSheet = false;
            _suppressClickUntilTime = Time.unscaledTime + 0.12f;
            bool expand = Mathf.Abs(totalDeltaY) > 28f
                ? totalDeltaY > 0f
                : _currentSheetHeight > (CollapsedSheetHeight + ExpandedSheetHeight) * 0.5f;
            SetSheetExpanded(expand, false);
        }

        public void SetSheetExpanded(bool expand, bool instant)
        {
            _isExpanded = expand;
            _targetSheetHeight = expand ? ExpandedSheetHeight : CollapsedSheetHeight;
            _targetArrowZ = expand ? 180f : 0f;

            if (instant && bottomSheetRect != null)
            {
                _currentSheetHeight = _targetSheetHeight;
                _sheetHeightVelocity = 0f;
                ApplySheetHeight(_currentSheetHeight);
                if (arrowIconRect != null)
                {
                    _arrowVelocity = 0f;
                    arrowIconRect.localEulerAngles = new Vector3(0f, 0f, _targetArrowZ);
                }
            }

            if (sheetToggleHintText != null)
            {
                sheetToggleHintText.text = expand ? "Tutup\nInfo" : "Lihat\nInfo";
            }
        }

        public void ToggleAutoRotate()
        {
            _isAutoRotating = !_isAutoRotating;
            if (autoRotateButtonText != null)
            {
                autoRotateButtonText.text = _isAutoRotating ? "Jeda Putar" : "Putar 3D";
            }
        }

        public void ResetRotation()
        {
            _yawAngle = -20f;
            _pitchAngle = 8f;
            _isAutoRotating = true;
            _isInteracting = false;
            _resumeAutoRotateAtTime = -10f;
            _targetZoom = 1f;
            _currentZoom = 1f;
            if (autoRotateButtonText != null) autoRotateButtonText.text = "Jeda Putar";
            ApplyStageRotation();
            ApplyStageZoom(true);
        }

        public void ZoomStage(float zoomDelta)
        {
            _targetZoom = Mathf.Clamp(_targetZoom + zoomDelta, MinZoom, MaxZoom);
            DismissRotateHintIfNeeded();
        }

        private void HandleStageInteractionStart()
        {
            _isInteracting = true;
        }

        private void HandleStageInteractionEnd()
        {
            _isInteracting = false;
            _resumeAutoRotateAtTime = Time.unscaledTime + AutoRotateResumeDelay;
        }

        private void HandleStageDragged(Vector2 delta)
        {
            _yawAngle -= delta.x * 0.50f;
            _pitchAngle = Mathf.Clamp(_pitchAngle + delta.y * 0.25f, -20f, 35f);
            _resumeAutoRotateAtTime = Time.unscaledTime + AutoRotateResumeDelay;
            DismissRotateHintIfNeeded();
            ApplyStageRotation();
        }

        private void DismissRotateHintIfNeeded()
        {
            if (!_userHasRotated)
            {
                _userHasRotated = true;
                if (rotateHintOverlay != null && gameObject.activeInHierarchy)
                {
                    if (_hintFadeCo != null) StopCoroutine(_hintFadeCo);
                    _hintFadeCo = StartCoroutine(FadeOutHintBar());
                }
            }
        }

        private IEnumerator FadeOutHintBar()
        {
            if (rotateHintOverlay == null) yield break;
            CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(rotateHintOverlay);
            float t = 0f;
            while (t < 0.24f)
            {
                t += Time.unscaledDeltaTime;
                cg.alpha = Mathf.Lerp(1f, 0f, t / 0.24f);
                yield return null;
            }
            rotateHintOverlay.SetActive(false);
        }

        private void Update()
        {
            if (_isAutoRotating && !_isInteracting && !_isUsingLive6DOF && modelSpinRoot != null)
            {
                float sinceRelease = Time.unscaledTime - _resumeAutoRotateAtTime;
                if (sinceRelease >= 0f)
                {
                    float ramp = Mathf.Clamp01(sinceRelease / AutoRotateRampDuration);
                    _yawAngle += 24f * ramp * Time.unscaledDeltaTime;
                    ApplyStageRotation();
                }
            }

            if (!_isUsingLive6DOF)
            {
                ApplyStageZoom(false);
            }

            if (!_isDraggingSheet && bottomSheetRect != null &&
                (Mathf.Abs(_currentSheetHeight - _targetSheetHeight) > 0.25f || Mathf.Abs(_sheetHeightVelocity) > 0.5f))
            {
                _currentSheetHeight = Mathf.SmoothDamp(
                    _currentSheetHeight,
                    _targetSheetHeight,
                    ref _sheetHeightVelocity,
                    0.095f,
                    Mathf.Infinity,
                    Time.unscaledDeltaTime);
                if (Mathf.Abs(_currentSheetHeight - _targetSheetHeight) <= 0.35f && Mathf.Abs(_sheetHeightVelocity) <= 2f)
                {
                    _currentSheetHeight = _targetSheetHeight;
                    _sheetHeightVelocity = 0f;
                }
                ApplySheetHeight(_currentSheetHeight);
            }

            if (arrowIconRect != null)
            {
                float curZ = arrowIconRect.localEulerAngles.z;
                if (Mathf.Abs(Mathf.DeltaAngle(curZ, _targetArrowZ)) > 0.2f || Mathf.Abs(_arrowVelocity) > 0.5f)
                {
                    float nextZ = Mathf.SmoothDampAngle(
                        curZ,
                        _targetArrowZ,
                        ref _arrowVelocity,
                        0.09f,
                        Mathf.Infinity,
                        Time.unscaledDeltaTime);
                    arrowIconRect.localEulerAngles = new Vector3(0f, 0f, nextZ);
                }
            }
        }

        private void ApplySheetHeight(float h)
        {
            if (bottomSheetRect == null) return;
            Vector2 size = bottomSheetRect.sizeDelta;
            size.y = h;
            bottomSheetRect.sizeDelta = size;
        }

        private void ApplyStageRotation()
        {
            if (modelSpinRoot == null) return;
            modelSpinRoot.localRotation = Quaternion.Euler(_pitchAngle, _yawAngle, 0f);
        }

        private void ApplyStageZoom(bool instant)
        {
            if (stageCamera == null) return;
            if (instant)
            {
                _currentZoom = _targetZoom;
            }
            else if (Mathf.Abs(_currentZoom - _targetZoom) > 0.0005f)
            {
                float t = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
                _currentZoom = Mathf.Lerp(_currentZoom, _targetZoom, t);
            }
            else
            {
                _currentZoom = _targetZoom;
            }

            stageCamera.fieldOfView = BaseStageFov / Mathf.Clamp(_currentZoom, MinZoom, MaxZoom);
        }
    }
}
