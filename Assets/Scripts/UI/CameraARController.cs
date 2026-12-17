using System;
using System.Collections;
using System.Collections.Generic;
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
        [SerializeField] private VuforiaARBridge vuforiaBridge;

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
        private bool _usingVuforia;
        private bool _vuforiaFailedFlag;
        private bool _receivedValidFrame;
        private string _verifiedWebcamDevice;
        private bool _isScanning;
        private int _nextCycleIndex;
        private Coroutine _cameraInitCo;
        private Coroutine _scanCo;
        private Coroutine _drawerCo;
        private RectTransform _containerRt;

        public bool IsUsingWebcam => _usingWebcam;
        public bool IsUsingVuforia => _usingVuforia;
        public bool IsProbingCamera => _cameraInitCo != null;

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
            if (utilityButton != null) utilityButton.onClick.AddListener(ToggleSimDrawer);
            if (simDrawerCloseButton != null) simDrawerCloseButton.onClick.AddListener(() => SetDrawerOpen(false));

            if (vuforiaBridge != null)
            {
                vuforiaBridge.OnARReady += HandleVuforiaReady;
                vuforiaBridge.OnARFailed += HandleVuforiaFailed;
                vuforiaBridge.OnTargetRecognized += HandleVuforiaTargetRecognized;
            }
        }

        private void OnDestroy()
        {
            if (vuforiaBridge != null)
            {
                vuforiaBridge.OnARReady -= HandleVuforiaReady;
                vuforiaBridge.OnARFailed -= HandleVuforiaFailed;
                vuforiaBridge.OnTargetRecognized -= HandleVuforiaTargetRecognized;
            }
        }

        private void OnEnable()
        {
            _isScanning = false;
            _usingWebcam = false;
            _usingVuforia = false;
            _vuforiaFailedFlag = false;
            _receivedValidFrame = false;
            _verifiedWebcamDevice = null;
            SetDrawerOpen(false, true);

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
            _cameraInitCo = null;
            _scanCo = null;
            _drawerCo = null;
            _isScanning = false;
            StopWebcam();
            if (vuforiaBridge != null) vuforiaBridge.DeactivateAR();
            if (screenBackgroundImage != null) screenBackgroundImage.color = Color.black;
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

            if (_usingWebcam && _receivedValidFrame && _webCam != null)
            {
                UpdateCameraPreviewTransform();
            }
        }

        public void SetCatalogItems(List<CulturalItemData> items, Func<string, bool> isUnlockedLookup)
        {
            _items.Clear();
            if (items != null) _items.AddRange(items);
            _isUnlockedLookup = isUnlockedLookup;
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
                    ShowFallbackBackdrop("Izin kamera diperlukan — pakai simulasi kartu di kanan bawah");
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
            yield return StartCoroutine(ProbeAndStartWebcamRoutine());

            if (_usingWebcam && !string.IsNullOrEmpty(_verifiedWebcamDevice) && Application.isEditor && vuforiaBridge != null)
            {
                // Live webcam verified! Hand the verified device to Vuforia WEBCAM mode so Vuforia renders AR + camera feed;
                // if Vuforia fails or stalls, restore direct WebCamTexture immediately.
                string dev = _verifiedWebcamDevice;
                StopWebcam();
                _vuforiaFailedFlag = false;
                vuforiaBridge.SetEditorWebcamDevice(dev);
                vuforiaBridge.SetEditorPlayMode(Vuforia.PlayModeType.WEBCAM);
                vuforiaBridge.ActivateAR();

                float vWait = 0f;
                while (!_usingVuforia && !_vuforiaFailedFlag && vWait < 2.5f)
                {
                    if (!gameObject.activeInHierarchy)
                    {
                        _cameraInitCo = null;
                        yield break;
                    }
                    vWait += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (!_usingVuforia)
                {
                    vuforiaBridge.DeactivateAR();
                    yield return StartCoroutine(StartSingleWebcamDeviceRoutine(dev, 1.4f));
                }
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
            if (fallbackBackdrop != null) fallbackBackdrop.SetActive(false);
            if (hintStatusText != null) hintStatusText.text = "Arahkan kotak bidik ke kartu fisik budaya";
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
                TriggerSimulatedScan(item);
            }
        }

        private IEnumerator ProbeAndStartWebcamRoutine()
        {
            _usingWebcam = false;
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
                ShowFallbackBackdrop("Kamera tidak terdeteksi — ketuk ikon kartu untuk simulasi");
                yield break;
            }

            if (devices == null || devices.Length == 0)
            {
                ShowFallbackBackdrop("Kamera tidak tersedia — ketuk ikon kartu untuk simulasi");
                yield break;
            }

            List<string> orderedDevices = OrderCameraDevices(devices);
            Vector2Int[] physicalCandidates =
            {
                Vector2Int.zero,           // Native / default camera negotiation
                new Vector2Int(640, 480),  // Standard VGA fallback
                new Vector2Int(1280, 720)  // HD fallback
            };
            Vector2Int[] virtualCandidates =
            {
                Vector2Int.zero
            };

            for (int d = 0; d < orderedDevices.Count; d++)
            {
                string devName = orderedDevices[d];
                bool isVirtual = IsVirtualDeviceName(devName);
                Vector2Int[] candidates = isVirtual ? virtualCandidates : physicalCandidates;
                float timeout = isVirtual ? 0.45f : 1.4f;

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
                                _verifiedWebcamDevice = devName;
                                _usingWebcam = true;
                                _receivedValidFrame = true;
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
            ShowFallbackBackdrop("Kamera belum aktif — ketuk shutter atau ikon kartu di kanan bawah");
        }

        private IEnumerator StartSingleWebcamDeviceRoutine(string devName, float timeout)
        {
            StopWebcam();
            if (string.IsNullOrEmpty(devName))
            {
                ShowFallbackBackdrop("Kamera belum aktif — ketuk shutter atau ikon kartu di kanan bawah");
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
                ShowFallbackBackdrop("Kamera belum aktif — ketuk shutter atau ikon kartu di kanan bawah");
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
                        _usingWebcam = true;
                        _receivedValidFrame = true;
                        RevealWebcamPreview();
                        UpdateCameraPreviewTransform();
                        yield break;
                    }
                }

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            StopWebcam();
            ShowFallbackBackdrop("Kamera belum aktif — ketuk shutter atau ikon kartu di kanan bawah");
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
            List<string> physicalRear = new List<string>();
            List<string> physicalOther = new List<string>();
            List<string> virtualCams = new List<string>();

            for (int i = 0; i < devices.Length; i++)
            {
                string name = devices[i].name ?? string.Empty;
                bool isVirtual = name.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 name.IndexOf("OBS", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isVirtual)
                {
                    virtualCams.Add(name);
                }
                else if (!devices[i].isFrontFacing)
                {
                    physicalRear.Add(name);
                }
                else
                {
                    physicalOther.Add(name);
                }
            }

            List<string> result = new List<string>(devices.Length);
            result.AddRange(physicalRear);
            result.AddRange(physicalOther);
            result.AddRange(virtualCams);
            return result;
        }

        private void RevealWebcamPreview()
        {
            if (cameraRawImage == null || _webCam == null) return;
            if (screenBackgroundImage != null) screenBackgroundImage.color = Color.black;
            cameraRawImage.texture = _webCam;
            cameraRawImage.color = Color.white;
            cameraRawImage.gameObject.SetActive(true);
            if (fallbackBackdrop != null) fallbackBackdrop.SetActive(false);
            if (hintStatusText != null) hintStatusText.text = "Arahkan kotak bidik ke kartu fisik budaya";
        }

        private void UpdateCameraPreviewTransform()
        {
            if (cameraRawImage == null || _webCam == null || _webCam.width <= 16 || _webCam.height <= 16) return;

            if (_containerRt == null) _containerRt = GetComponent<RectTransform>();
            float parentW = _containerRt != null && _containerRt.rect.width > 10f ? _containerRt.rect.width : 412f;
            float parentH = _containerRt != null && _containerRt.rect.height > 10f ? _containerRt.rect.height : 917f;

            int rot = _webCam.videoRotationAngle;
            bool rotated = rot == 90 || rot == 270;
            float needW = rotated ? parentH : parentW;
            float needH = rotated ? parentW : parentH;

            float texAspect = (float)_webCam.width / Mathf.Max(1, _webCam.height);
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

            cameraRawImage.uvRect = _webCam.videoVerticallyMirrored
                ? new Rect(0f, 1f, 1f, -1f)
                : new Rect(0f, 0f, 1f, 1f);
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
            if (hintStatusText != null) hintStatusText.text = statusMessage;
        }

        private void StopWebcam()
        {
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
            _usingWebcam = false;
            _receivedValidFrame = false;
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
