using System;
using NyawangSunda.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public class ARResultController : MonoBehaviour, IDragHandler, IPointerDownHandler
    {
        [Header("Backdrop & Header")]
        [SerializeField] private GameObject arDarkBackdrop;
        [SerializeField] private GameObject studioCreamBackdrop;
        [SerializeField] private Button btnBack;
        [SerializeField] private TMP_Text categoryText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text stageModeBadgeText;

        [Header("3D Preview Stage")]
        [SerializeField] private RawImage stageRenderTarget;
        [SerializeField] private Transform modelSpinRoot;
        [SerializeField] private GameObject senjataPlaceholder;
        [SerializeField] private GameObject batikPlaceholder;
        [SerializeField] private GameObject rumahPlaceholder;
        [SerializeField] private Button btnResetRotation;
        [SerializeField] private Button btnToggleAutoRotate;
        [SerializeField] private TMP_Text autoRotateLabel;
        [SerializeField] private GameObject rotateHintBar;

        [Header("Collapsible Bottom Sheet")]
        [SerializeField] private RectTransform bottomSheetRect;
        [SerializeField] private Button btnToggleSheet;
        [SerializeField] private RectTransform arrowTransform;
        [SerializeField] private TMP_Text sheetItemTitle;
        [SerializeField] private TMP_Text sheetToggleHint;
        [SerializeField] private TMP_Text definisiText;
        [SerializeField] private TMP_Text ciriKhasText;
        [SerializeField] private TMP_Text sejarahText;
        [SerializeField] private ScrollRect sheetScrollRect;

        private const float CollapsedHeight = 74f;
        private const float ExpandedHeight = 704f;

        private bool _isExpanded;
        private bool _autoRotate = true;
        private float _currentSheetHeight = CollapsedHeight;
        private float _targetYaw = 20f;
        private float _targetPitch = -8f;

        private static readonly Color DarkTitleColor = Color.white;
        private static readonly Color StudioTitleColor = new Color32(0x5B, 0x24, 0x17, 0xFF);
        private static readonly Color CategoryGoldColor = new Color32(0xCD, 0xA9, 0x35, 0xFF);
        private static readonly Color CategoryStudioColor = new Color32(0xA4, 0x42, 0x2A, 0xFF);

        public event Action OnBackRequested;

        public void Configure(
            GameObject darkBg,
            GameObject creamBg,
            Button backBtn,
            TMP_Text catTxt,
            TMP_Text ttlTxt,
            TMP_Text modeBadgeTxt,
            RawImage stageRaw,
            Transform spinRoot,
            GameObject senjataModel,
            GameObject batikModel,
            GameObject rumahModel,
            Button resetBtn,
            Button autoBtn,
            TMP_Text autoLbl,
            GameObject hintBar,
            RectTransform sheetRt,
            Button toggleSheetBtn,
            RectTransform arrowRt,
            TMP_Text sheetTitleTxt,
            TMP_Text toggleHintTxt,
            TMP_Text defTxt,
            TMP_Text ciriTxt,
            TMP_Text sejTxt,
            ScrollRect scroll)
        {
            arDarkBackdrop = darkBg;
            studioCreamBackdrop = creamBg;
            btnBack = backBtn;
            categoryText = catTxt;
            titleText = ttlTxt;
            stageModeBadgeText = modeBadgeTxt;

            stageRenderTarget = stageRaw;
            modelSpinRoot = spinRoot;
            senjataPlaceholder = senjataModel;
            batikPlaceholder = batikModel;
            rumahPlaceholder = rumahModel;
            btnResetRotation = resetBtn;
            btnToggleAutoRotate = autoBtn;
            autoRotateLabel = autoLbl;
            rotateHintBar = hintBar;

            bottomSheetRect = sheetRt;
            btnToggleSheet = toggleSheetBtn;
            arrowTransform = arrowRt;
            sheetItemTitle = sheetTitleTxt;
            sheetToggleHint = toggleHintTxt;
            definisiText = defTxt;
            ciriKhasText = ciriTxt;
            sejarahText = sejTxt;
            sheetScrollRect = scroll;
        }

        private void Awake()
        {
            if (btnBack != null) btnBack.onClick.AddListener(() => OnBackRequested?.Invoke());
            if (btnToggleSheet != null) btnToggleSheet.onClick.AddListener(ToggleBottomSheet);
            if (btnResetRotation != null) btnResetRotation.onClick.AddListener(Reset3DRotation);
            if (btnToggleAutoRotate != null) btnToggleAutoRotate.onClick.AddListener(ToggleAutoRotate);
        }

        private void Update()
        {
            if (bottomSheetRect != null)
            {
                float targetHeight = _isExpanded ? ExpandedHeight : CollapsedHeight;
                if (!Mathf.Approximately(_currentSheetHeight, targetHeight))
                {
                    _currentSheetHeight = Mathf.Lerp(_currentSheetHeight, targetHeight, Time.unscaledDeltaTime * 10f);
                    if (Mathf.Abs(_currentSheetHeight - targetHeight) < 0.5f)
                    {
                        _currentSheetHeight = targetHeight;
                    }
                    bottomSheetRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _currentSheetHeight);
                }
            }

            if (modelSpinRoot != null)
            {
                if (_autoRotate)
                {
                    _targetYaw += Time.unscaledDeltaTime * 24f;
                }
                modelSpinRoot.localRotation = Quaternion.Euler(_targetPitch, _targetYaw, 0f);
            }
        }

        public void ShowItem(CulturalItemData item, bool fromCatalogStudio, bool startExpanded)
        {
            if (item == null) return;

            if (arDarkBackdrop != null) arDarkBackdrop.SetActive(!fromCatalogStudio);
            if (studioCreamBackdrop != null) studioCreamBackdrop.SetActive(fromCatalogStudio);

            if (categoryText != null)
            {
                categoryText.text = item.categoryLabel;
                categoryText.color = fromCatalogStudio ? CategoryStudioColor : CategoryGoldColor;
            }
            if (titleText != null)
            {
                titleText.text = item.title;
                titleText.color = fromCatalogStudio ? StudioTitleColor : DarkTitleColor;
            }
            if (stageModeBadgeText != null)
            {
                stageModeBadgeText.text = fromCatalogStudio ? "PRATINJAU 3D KOLEKSI" : "OBJEK AR TERDETEKSI";
            }

            if (sheetItemTitle != null) sheetItemTitle.text = item.title;
            if (definisiText != null) definisiText.text = item.definisi;
            if (ciriKhasText != null) ciriKhasText.text = item.ciriKhas;
            if (sejarahText != null) sejarahText.text = item.sejarah;

            if (senjataPlaceholder != null) senjataPlaceholder.SetActive(item.category == CulturalCategory.Senjata);
            if (batikPlaceholder != null) batikPlaceholder.SetActive(item.category == CulturalCategory.Batik);
            if (rumahPlaceholder != null) rumahPlaceholder.SetActive(item.category == CulturalCategory.RumahAdat);

            Reset3DRotation();
            SetExpanded(startExpanded, true);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _autoRotate = false;
            UpdateAutoRotateLabel();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (stageRenderTarget == null) return;
            _targetYaw -= eventData.delta.x * 0.45f;
            _targetPitch = Mathf.Clamp(_targetPitch + eventData.delta.y * 0.25f, -25f, 25f);
        }

        private void ToggleBottomSheet()
        {
            SetExpanded(!_isExpanded, false);
        }

        private void SetExpanded(bool expanded, bool immediate)
        {
            _isExpanded = expanded;
            if (immediate)
            {
                _currentSheetHeight = expanded ? ExpandedHeight : CollapsedHeight;
                if (bottomSheetRect != null)
                {
                    bottomSheetRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _currentSheetHeight);
                }
            }
            if (arrowTransform != null)
            {
                arrowTransform.localRotation = Quaternion.Euler(0f, 0f, expanded ? 180f : 0f);
            }
            if (sheetToggleHint != null)
            {
                sheetToggleHint.text = expanded ? "Tutup\nInfo" : "Lihat\nInfo";
            }
            if (rotateHintBar != null)
            {
                rotateHintBar.SetActive(!expanded);
            }
            if (sheetScrollRect != null)
            {
                sheetScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void Reset3DRotation()
        {
            _targetYaw = 25f;
            _targetPitch = -8f;
            if (modelSpinRoot != null)
            {
                modelSpinRoot.localRotation = Quaternion.Euler(_targetPitch, _targetYaw, 0f);
            }
        }

        private void ToggleAutoRotate()
        {
            _autoRotate = !_autoRotate;
            UpdateAutoRotateLabel();
        }

        private void UpdateAutoRotateLabel()
        {
            if (autoRotateLabel != null)
            {
                autoRotateLabel.text = _autoRotate ? "Jeda Putar" : "Putar 3D";
            }
        }
    }
}
