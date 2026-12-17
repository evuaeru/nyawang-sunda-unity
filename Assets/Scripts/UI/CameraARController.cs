using System;
using System.Collections;
using System.Collections.Generic;
using NyawangSunda.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public sealed class CameraARController : MonoBehaviour
    {
        [SerializeField] private RawImage cameraRawImage;
        [SerializeField] private GameObject fallbackBackdrop;
        [SerializeField] private Button backButton;
        [SerializeField] private Button shutterButton;
        [SerializeField] private Button utilityButton;
        [SerializeField] private Image reticleImage;
        [SerializeField] private RectTransform scanLineTransform;
        [SerializeField] private Image shutterFlashImage;
        [SerializeField] private TMP_Text hintStatusText;

        [Header("Editor/No-Webcam Simulator Drawer")]
        [SerializeField] private GameObject simDrawerRoot;
        [SerializeField] private Button simDrawerCloseButton;
        [SerializeField] private Transform simListContainer;
        [SerializeField] private Button simItemButtonTemplate;

        private readonly List<CulturalItemData> _items = new List<CulturalItemData>();
        private readonly List<Button> _spawnedDrawerButtons = new List<Button>();
        private Func<string, bool> _isUnlockedLookup;
        private WebCamTexture _webCam;
        private bool _usingWebcam;
        private bool _isScanning;
        private int _nextCycleIndex;
        private Coroutine _scanCo;
        private Coroutine _drawerCo;

        public bool IsUsingWebcam => _usingWebcam;

        public event Action OnBackRequested;
        public event Action<CulturalItemData> OnCardScanned;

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

        private void Awake()
        {
            if (backButton != null) backButton.onClick.AddListener(() => OnBackRequested?.Invoke());
            if (shutterButton != null) shutterButton.onClick.AddListener(HandleShutterClicked);
            if (utilityButton != null) utilityButton.onClick.AddListener(ToggleSimDrawer);
            if (simDrawerCloseButton != null) simDrawerCloseButton.onClick.AddListener(() => SetDrawerOpen(false));
        }

        private void OnEnable()
        {
            _isScanning = false;
            SetDrawerOpen(false, true);
            if (shutterFlashImage != null)
            {
                Color c = shutterFlashImage.color;
                c.a = 0f;
                shutterFlashImage.color = c;
            }
            TryStartWebcam();
        }

        private void OnDisable()
        {
            if (_scanCo != null) StopCoroutine(_scanCo);
            if (_drawerCo != null) StopCoroutine(_drawerCo);
            _isScanning = false;
            StopWebcam();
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
        }

        public void SetCatalogItems(List<CulturalItemData> items, Func<string, bool> isUnlockedLookup)
        {
            _items.Clear();
            if (items != null) _items.AddRange(items);
            _isUnlockedLookup = isUnlockedLookup;
            RebuildSimDrawerList();
        }

        private void TryStartWebcam()
        {
            _usingWebcam = false;
            if (cameraRawImage == null)
            {
                ShowFallbackBackdrop();
                return;
            }

            try
            {
                WebCamDevice[] devices = WebCamTexture.devices;
                if (devices != null && devices.Length > 0)
                {
                    string selectedName = devices[0].name;
                    for (int i = 0; i < devices.Length; i++)
                    {
                        if (!devices[i].isFrontFacing)
                        {
                            selectedName = devices[i].name;
                            break;
                        }
                    }

                    _webCam = new WebCamTexture(selectedName, 1280, 720, 30);
                    cameraRawImage.texture = _webCam;
                    cameraRawImage.gameObject.SetActive(true);
                    _webCam.Play();
                    _usingWebcam = true;

                    if (fallbackBackdrop != null) fallbackBackdrop.SetActive(false);
                    if (hintStatusText != null) hintStatusText.text = "Arahkan kotak bidik ke kartu fisik budaya";
                    return;
                }
            }
            catch
            {
                _usingWebcam = false;
            }

            ShowFallbackBackdrop();
        }

        private void ShowFallbackBackdrop()
        {
            if (cameraRawImage != null) cameraRawImage.gameObject.SetActive(false);
            if (fallbackBackdrop != null) fallbackBackdrop.SetActive(true);
            if (hintStatusText != null) hintStatusText.text = "Arahkan kamera ke kartu fisik budaya";
        }

        private void StopWebcam()
        {
            if (_webCam != null)
            {
                if (_webCam.isPlaying) _webCam.Stop();
                Destroy(_webCam);
                _webCam = null;
            }
            _usingWebcam = false;
        }

        private void HandleShutterClicked()
        {
            if (_isScanning || _items.Count == 0) return;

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

            if (reticleImage != null) reticleImage.rectTransform.localScale = Vector3.one;
            _isScanning = false;
            OnCardScanned?.Invoke(item);
        }
    }
}
