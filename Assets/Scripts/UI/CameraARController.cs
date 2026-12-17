using System;
using System.Collections;
using System.Collections.Generic;
using NyawangSunda.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public class CameraARController : MonoBehaviour
    {
        [Header("Camera Feed")]
        [SerializeField] private RawImage webcamPreview;
        [SerializeField] private GameObject fallbackBackdrop;

        [Header("HUD Controls")]
        [SerializeField] private Button btnBack;
        [SerializeField] private Button btnShutter;
        [SerializeField] private Button btnUtility;
        [SerializeField] private Image reticleImage;
        [SerializeField] private TMP_Text hintStatusText;

        [Header("Demo Card Picker Drawer")]
        [SerializeField] private GameObject simDrawerRoot;
        [SerializeField] private Button btnCloseSimDrawer;
        [SerializeField] private Transform simButtonContainer;
        [SerializeField] private Button simItemButtonTemplate;

        private readonly List<Button> _spawnedSimButtons = new List<Button>();
        private readonly List<CulturalItemData> _items = new List<CulturalItemData>();
        private Func<string, bool> _isUnlockedCheck;
        private CulturalItemData _selectedTargetItem;
        private WebCamTexture _webCam;
        private bool _isScanning;

        private static readonly Color ReticleIdleColor = Color.white;
        private static readonly Color ReticleDetectedColor = new Color32(0xCD, 0xA9, 0x35, 0xFF);

        public event Action OnBackRequested;
        public event Action<CulturalItemData> OnCardScanned;

        public void Configure(
            RawImage camRaw,
            GameObject fallbackBg,
            Button backBtn,
            Button shutterBtn,
            Button utilityBtn,
            Image reticleImg,
            TMP_Text hintTxt,
            GameObject drawerRoot,
            Button closeDrawerBtn,
            Transform container,
            Button templateBtn)
        {
            webcamPreview = camRaw;
            fallbackBackdrop = fallbackBg;
            btnBack = backBtn;
            btnShutter = shutterBtn;
            btnUtility = utilityBtn;
            reticleImage = reticleImg;
            hintStatusText = hintTxt;
            simDrawerRoot = drawerRoot;
            btnCloseSimDrawer = closeDrawerBtn;
            simButtonContainer = container;
            simItemButtonTemplate = templateBtn;
        }

        private void Awake()
        {
            if (btnBack != null) btnBack.onClick.AddListener(() => OnBackRequested?.Invoke());
            if (btnShutter != null) btnShutter.onClick.AddListener(TriggerScanCurrentTarget);
            if (btnUtility != null) btnUtility.onClick.AddListener(ToggleSimDrawer);
            if (btnCloseSimDrawer != null) btnCloseSimDrawer.onClick.AddListener(() => SetSimDrawerVisible(false));
        }

        private void OnEnable()
        {
            _isScanning = false;
            if (reticleImage != null) reticleImage.color = ReticleIdleColor;
            SetSimDrawerVisible(false);
            SelectDefaultTarget();
            UpdateHintText();
            TryStartCamera();
        }

        private void OnDisable()
        {
            StopCamera();
        }

        private void Update()
        {
            if (reticleImage != null && !_isScanning)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 2.5f) * 0.015f;
                reticleImage.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        public void Initialize(IReadOnlyList<CulturalItemData> items, Func<string, bool> isUnlockedCheck)
        {
            _items.Clear();
            if (items != null) _items.AddRange(items);
            _isUnlockedCheck = isUnlockedCheck;
            RebuildSimDrawerList();
            SelectDefaultTarget();
            UpdateHintText();
        }

        public void RefreshDrawerStatus()
        {
            RebuildSimDrawerList();
        }

        private void SelectDefaultTarget()
        {
            if (_items.Count == 0)
            {
                _selectedTargetItem = null;
                return;
            }

            if (_selectedTargetItem == null)
            {
                for (int i = 0; i < _items.Count; i++)
                {
                    if (_isUnlockedCheck == null || !_isUnlockedCheck(_items[i].id))
                    {
                        _selectedTargetItem = _items[i];
                        return;
                    }
                }
                _selectedTargetItem = _items[0];
            }
        }

        private void UpdateHintText()
        {
            if (hintStatusText == null) return;
            string targetName = _selectedTargetItem != null ? _selectedTargetItem.title : "Kartu Budaya";
            hintStatusText.text = $"Arahkan kamera ke kartu\nTarget Demo: {targetName} (Tap ikon kanan bawah untuk pilih)";
        }

        private void TriggerScanCurrentTarget()
        {
            if (_isScanning) return;
            SelectDefaultTarget();
            if (_selectedTargetItem == null) return;
            StartCoroutine(ScanFlashRoutine(_selectedTargetItem));
        }

        private IEnumerator ScanFlashRoutine(CulturalItemData item)
        {
            _isScanning = true;
            if (reticleImage != null)
            {
                reticleImage.color = ReticleDetectedColor;
                reticleImage.rectTransform.localScale = new Vector3(1.04f, 1.04f, 1f);
            }
            if (hintStatusText != null)
            {
                hintStatusText.text = $"Kartu {item.title} terdeteksi!";
            }

            yield return new WaitForSeconds(0.28f);
            _isScanning = false;
            OnCardScanned?.Invoke(item);
        }

        private void ToggleSimDrawer()
        {
            if (simDrawerRoot == null) return;
            bool next = !simDrawerRoot.activeSelf;
            if (next) RebuildSimDrawerList();
            SetSimDrawerVisible(next);
        }

        private void SetSimDrawerVisible(bool visible)
        {
            if (simDrawerRoot != null)
            {
                simDrawerRoot.SetActive(visible);
            }
        }

        private void RebuildSimDrawerList()
        {
            if (simButtonContainer == null || simItemButtonTemplate == null) return;

            for (int i = 0; i < _spawnedSimButtons.Count; i++)
            {
                if (_spawnedSimButtons[i] != null) Destroy(_spawnedSimButtons[i].gameObject);
            }
            _spawnedSimButtons.Clear();
            simItemButtonTemplate.gameObject.SetActive(false);

            for (int i = 0; i < _items.Count; i++)
            {
                CulturalItemData item = _items[i];
                Button btn = Instantiate(simItemButtonTemplate, simButtonContainer);
                btn.gameObject.SetActive(true);
                btn.name = "SimCard_" + item.id;

                TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
                if (label != null)
                {
                    bool unlocked = _isUnlockedCheck != null && _isUnlockedCheck(item.id);
                    string stateBadge = unlocked ? "Terbuka" : "Baru";
                    label.text = $"{item.title}  ({item.categoryLabel} • {stateBadge})";
                }

                CulturalItemData captured = item;
                btn.onClick.AddListener(() =>
                {
                    _selectedTargetItem = captured;
                    SetSimDrawerVisible(false);
                    StartCoroutine(ScanFlashRoutine(captured));
                });

                _spawnedSimButtons.Add(btn);
            }
        }

        private void TryStartCamera()
        {
            bool started = false;
#if !UNITY_EDITOR
            try
            {
                if (WebCamTexture.devices != null && WebCamTexture.devices.Length > 0)
                {
                    _webCam = new WebCamTexture(WebCamTexture.devices[0].name, 1080, 1920, 30);
                    if (webcamPreview != null)
                    {
                        webcamPreview.texture = _webCam;
                        webcamPreview.gameObject.SetActive(true);
                    }
                    _webCam.Play();
                    started = true;
                }
            }
            catch
            {
                started = false;
            }
#endif
            if (webcamPreview != null) webcamPreview.gameObject.SetActive(started);
            if (fallbackBackdrop != null) fallbackBackdrop.SetActive(!started);
        }

        private void StopCamera()
        {
            if (_webCam != null)
            {
                if (_webCam.isPlaying) _webCam.Stop();
                Destroy(_webCam);
                _webCam = null;
            }
            if (webcamPreview != null)
            {
                webcamPreview.texture = null;
                webcamPreview.gameObject.SetActive(false);
            }
        }
    }
}
