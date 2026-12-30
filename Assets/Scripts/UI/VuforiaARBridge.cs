using System;
using System.Collections.Generic;
using NyawangSunda.Data;
using UnityEngine;
using Vuforia;

namespace NyawangSunda.UI
{
    /// <summary>
    /// Coordinates Vuforia Engine 11 lifecycle cleanly without blocking IMGUI error windows.
    /// Supports delayed initialization so the camera opens only on the CameraAR screen,
    /// and notifies CameraARController when Vuforia is active or needs fallback.
    /// </summary>
    public sealed class VuforiaARBridge : MonoBehaviour
    {
        [SerializeField] private Camera arCamera;
        [SerializeField] private VuforiaBehaviour vuforiaBehaviour;
        [SerializeField] private Transform targetsRoot;

        private readonly List<CulturalItemData> _catalogItems = new List<CulturalItemData>();
        private readonly Dictionary<ObserverBehaviour, CulturalItemData> _observerToItem = new Dictionary<ObserverBehaviour, CulturalItemData>();
        private readonly List<Texture2D> _runtimeTargetTextures = new List<Texture2D>();

        public const string DeviceDatabaseRelativePath = "Vuforia/NyawangSundaCards.xml";

        private bool _eventsHooked;
        private bool _targetsCreated;
        private bool _arActiveRequested;
        private bool _loggedNoKeyNotice;

        public bool IsVuforiaInitialized => VuforiaApplication.Instance != null && VuforiaApplication.Instance.IsInitialized;
        public bool IsVuforiaRunning => VuforiaApplication.Instance != null && VuforiaApplication.Instance.IsRunning;
        public string LastErrorMessage { get; private set; } = string.Empty;
        public string ActiveWebcamDeviceName { get; private set; } = string.Empty;
        public int LoadedDatabaseTargetCount { get; private set; }
        public int LoadedRuntimeTargetCount { get; private set; }
        public bool UsingDeviceDatabase => LoadedDatabaseTargetCount > 0;

        public event Action OnARReady;
        public event Action<string> OnARFailed;
        public event Action<CulturalItemData> OnTargetRecognized;
        public event Action<CulturalItemData> OnTargetLost;

        public void Configure(Camera cam, VuforiaBehaviour behaviour, Transform targetParent)
        {
            arCamera = cam;
            vuforiaBehaviour = behaviour;
            targetsRoot = targetParent;
        }

        public void SetCatalogItems(List<CulturalItemData> items)
        {
            _catalogItems.Clear();
            if (items != null) _catalogItems.AddRange(items);
        }

        private void Awake()
        {
            if (arCamera == null) arCamera = GetComponent<Camera>();
            if (vuforiaBehaviour == null) vuforiaBehaviour = GetComponent<VuforiaBehaviour>();
            HookVuforiaEvents();

            if (vuforiaBehaviour != null && !_arActiveRequested)
            {
                vuforiaBehaviour.enabled = false;
            }
        }

        private void OnDestroy()
        {
            UnhookVuforiaEvents();
            ClearRuntimeTargets();
        }

        private void HookVuforiaEvents()
        {
            if (_eventsHooked || VuforiaApplication.Instance == null) return;
            VuforiaApplication.Instance.OnVuforiaInitialized += HandleVuforiaInitialized;
            VuforiaApplication.Instance.OnVuforiaStarted += HandleVuforiaStarted;
            VuforiaApplication.Instance.OnVuforiaError += HandleVuforiaError;
            _eventsHooked = true;
        }

        private void UnhookVuforiaEvents()
        {
            if (!_eventsHooked || VuforiaApplication.Instance == null) return;
            VuforiaApplication.Instance.OnVuforiaInitialized -= HandleVuforiaInitialized;
            VuforiaApplication.Instance.OnVuforiaStarted -= HandleVuforiaStarted;
            VuforiaApplication.Instance.OnVuforiaError -= HandleVuforiaError;
            _eventsHooked = false;
        }

        public bool HasConfiguredLicenseKey()
        {
            try
            {
                VuforiaConfiguration cfg = VuforiaConfiguration.Instance;
                return cfg != null && !string.IsNullOrWhiteSpace(cfg.Vuforia.LicenseKey);
            }
            catch
            {
                return false;
            }
        }

        public void SetEditorWebcamDevice(string deviceName)
        {
            ActiveWebcamDeviceName = deviceName ?? string.Empty;
#if UNITY_EDITOR
            try
            {
                VuforiaConfiguration cfg = VuforiaConfiguration.Instance;
                if (cfg != null && cfg.WebCam != null)
                {
                    cfg.WebCam.DeviceNameSetInEditor = ActiveWebcamDeviceName;
                }
            }
            catch
            {
                // Ignore if configuration unavailable
            }
#endif
        }

        public void SetEditorPlayMode(PlayModeType mode)
        {
            try
            {
                VuforiaConfiguration cfg = VuforiaConfiguration.Instance;
                if (cfg != null && cfg.PlayMode != null)
                {
                    cfg.PlayMode.PlayModeType = mode;
                }
            }
            catch
            {
                // Ignore if configuration unavailable
            }
        }

        public void ActivateAR()
        {
            _arActiveRequested = true;
            LastErrorMessage = string.Empty;
            HookVuforiaEvents();

            if (arCamera == null) arCamera = GetComponent<Camera>();
            if (vuforiaBehaviour == null) vuforiaBehaviour = GetComponent<VuforiaBehaviour>();

            if (VuforiaApplication.Instance == null || vuforiaBehaviour == null)
            {
                LastErrorMessage = "VuforiaBehaviour tidak ditemukan.";
                _arActiveRequested = false;
                OnARFailed?.Invoke(LastErrorMessage);
                return;
            }

            try
            {
                vuforiaBehaviour.enabled = true;
                if (!VuforiaApplication.Instance.IsInitialized)
                {
                    // Vuforia 11 initializes cleanly via LicenseKey or built-in UfoLicenseKey;
                    // runtime instant ImageTargets still check HasConfiguredLicenseKey() before buffer creation.
                    VuforiaApplication.Instance.Initialize();
                }
                else if (VuforiaApplication.Instance.IsRunning)
                {
                    HandleVuforiaStarted();
                }
            }
            catch (Exception ex)
            {
                LastErrorMessage = ex.Message;
                DeactivateAR();
                OnARFailed?.Invoke(LastErrorMessage);
            }
        }

        public void DeactivateAR()
        {
            _arActiveRequested = false;
            if (vuforiaBehaviour != null)
            {
                vuforiaBehaviour.enabled = false;
            }

            try
            {
                if (VuforiaApplication.Instance != null && VuforiaApplication.Instance.IsInitialized)
                {
                    VuforiaApplication.Instance.Deinit();
                }
            }
            catch
            {
                // Safe cleanup
            }
            ClearRuntimeTargets();
            _targetsCreated = false;
        }

        private void HandleVuforiaInitialized(VuforiaInitError error)
        {
            if (!_arActiveRequested) return;

            if (error != VuforiaInitError.NONE)
            {
                LastErrorMessage = "Vuforia init: " + error;
                Debug.LogWarning("[VuforiaARBridge] " + LastErrorMessage);
                DeactivateAR();
                OnARFailed?.Invoke(LastErrorMessage);
            }
        }

        private void HandleVuforiaError(VuforiaEngineError error)
        {
            if (!_arActiveRequested) return;
            LastErrorMessage = "Vuforia runtime: " + error;
            Debug.LogWarning("[VuforiaARBridge] " + LastErrorMessage);
            DeactivateAR();
            OnARFailed?.Invoke(LastErrorMessage);
        }

        private void HandleVuforiaStarted()
        {
            if (!_arActiveRequested) return;
            try
            {
                VuforiaBehaviour.Instance?.CameraDevice?.SetFocusMode(FocusMode.FOCUS_MODE_CONTINUOUSAUTO);
            }
            catch
            {
                // Desktop webcams may not expose continuous autofocus
            }
            EnsureInstantImageTargets();
            OnARReady?.Invoke();
        }

        public static float GetCardTargetModelExtent(CulturalCategory category)
        {
            switch (category)
            {
                case CulturalCategory.Senjata:
                    return 0.112f;
                case CulturalCategory.RumahAdat:
                    return 0.088f;
                case CulturalCategory.Batik:
                default:
                    return 0.098f;
            }
        }

        private void EnsureInstantImageTargets()
        {
            if (_targetsCreated || VuforiaBehaviour.Instance == null || VuforiaBehaviour.Instance.ObserverFactory == null)
                return;

            if (!HasConfiguredLicenseKey())
            {
                if (!_loggedNoKeyNotice)
                {
                    _loggedNoKeyNotice = true;
                    Debug.Log("[VuforiaARBridge] Vuforia aktif; runtime instant ImageTarget dilewati karena LicenseKey kosong (simulasi kartu tetap tersedia).");
                }
                return;
            }

            _targetsCreated = true;
            LoadedDatabaseTargetCount = 0;
            LoadedRuntimeTargetCount = 0;

            bool tryDeviceDatabase = true;
#if UNITY_EDITOR || UNITY_STANDALONE
            string dbDiskPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Vuforia", "NyawangSundaCards.xml");
            tryDeviceDatabase = System.IO.File.Exists(dbDiskPath);
#endif

            for (int i = 0; i < _catalogItems.Count; i++)
            {
                CulturalItemData item = _catalogItems[i];
                if (item == null) continue;

                try
                {
                    ImageTargetBehaviour target = null;
                    if (tryDeviceDatabase)
                    {
                        try
                        {
                            target = VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(DeviceDatabaseRelativePath, item.id);
                            if (target != null)
                            {
                                target.gameObject.name = "Card_" + item.id;
                                LoadedDatabaseTargetCount++;
                            }
                        }
                        catch (Exception dbEx)
                        {
                            Debug.LogWarning($"[VuforiaARBridge] DeviceDB fallback for {item.id}: {dbEx.Message}");
                            target = null;
                        }
                    }

                    if (target == null)
                    {
                        if (item.markerTexture == null && item.unlockedSprite == null) continue;

                        Texture2D readableTex;
                        bool markerReadyForVuforia = item.markerTexture != null
                            && item.markerTexture.isReadable
                            && (item.markerTexture.format == TextureFormat.RGB24 || item.markerTexture.format == TextureFormat.RGBA32)
                            && item.markerTexture.width <= 1024
                            && item.markerTexture.height <= 1024;
                        if (markerReadyForVuforia)
                        {
                            readableTex = item.markerTexture;
                        }
                        else if (item.markerTexture != null)
                        {
                            readableTex = ExtractReadableTexture(item.markerTexture);
                            if (readableTex != null)
                            {
                                _runtimeTargetTextures.Add(readableTex);
                            }
                        }
                        else
                        {
                            readableTex = ExtractReadableTexture(item.unlockedSprite);
                            if (readableTex != null)
                            {
                                _runtimeTargetTextures.Add(readableTex);
                            }
                        }

                        if (readableTex == null) continue;

                        target = VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(
                            readableTex,
                            0.10f,
                            "Card_" + item.id);
                        if (target != null)
                        {
                            LoadedRuntimeTargetCount++;
                        }
                    }

                    if (target != null)
                    {
                        if (targetsRoot != null)
                        {
                            target.transform.SetParent(targetsRoot, false);
                        }

                        if (item.modelPrefab != null)
                        {
                            float arExtent = GetCardTargetModelExtent(item.category);
                            Vector3 arEuler = ModelStageUtility.GetDefaultShowcaseEuler(item.category) + new Vector3(0f, item.category == CulturalCategory.Senjata ? 20f : 25f, 0f);
                            float arBaseY = 0.002f;
                            GameObject spawned = ModelStageUtility.SpawnNormalizedModel(
                                item.modelPrefab,
                                target.transform,
                                "AR3D_" + item.id,
                                arExtent,
                                arBaseY,
                                arEuler,
                                item.detailTexture,
                                item.animationClip);
                            if (spawned != null)
                            {
                                // Center slightly above midpoint so the 3D model sits neatly inside the 10x14cm card surface.
                                spawned.transform.localPosition = new Vector3(0f, 0f, 0.003f);
                            }
                        }

                        DefaultObserverEventHandler handler = target.gameObject.AddComponent<DefaultObserverEventHandler>();
                        handler.StatusFilter = DefaultObserverEventHandler.TrackingStatusFilter.Tracked_ExtendedTracked;
                        _observerToItem[target] = item;
                        target.OnTargetStatusChanged += HandleTargetStatusChanged;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[VuforiaARBridge] Skip target {item.id}: {ex.Message}");
                }
            }

            Debug.Log($"[VuforiaARBridge] Registered {_observerToItem.Count}/{_catalogItems.Count} Vuforia ImageTargets (database={LoadedDatabaseTargetCount}, runtime={LoadedRuntimeTargetCount}).");
        }

        private void HandleTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
        {
            if (!_arActiveRequested || behaviour == null) return;
            if (status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED)
            {
                if (_observerToItem.TryGetValue(behaviour, out CulturalItemData item) && item != null)
                {
                    OnTargetRecognized?.Invoke(item);
                }
            }
            else if (status.Status == Status.NO_POSE)
            {
                if (_observerToItem.TryGetValue(behaviour, out CulturalItemData item) && item != null)
                {
                    OnTargetLost?.Invoke(item);
                }
            }
        }

        private void ClearRuntimeTargets()
        {
            foreach (KeyValuePair<ObserverBehaviour, CulturalItemData> kvp in _observerToItem)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.OnTargetStatusChanged -= HandleTargetStatusChanged;
                    Destroy(kvp.Key.gameObject);
                }
            }
            _observerToItem.Clear();

            for (int i = 0; i < _runtimeTargetTextures.Count; i++)
            {
                if (_runtimeTargetTextures[i] != null) Destroy(_runtimeTargetTextures[i]);
            }
            _runtimeTargetTextures.Clear();
            LoadedDatabaseTargetCount = 0;
            LoadedRuntimeTargetCount = 0;
            _targetsCreated = false;
        }

        private static Texture2D ExtractReadableTexture(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return null;
            return ExtractReadableSubTexture(sprite.texture, sprite.textureRect);
        }

        private static Texture2D ExtractReadableTexture(Texture2D src)
        {
            if (src == null) return null;
            return ExtractReadableSubTexture(src, new Rect(0f, 0f, src.width, src.height));
        }

        private static Texture2D ExtractReadableSubTexture(Texture2D src, Rect r)
        {
            if (src == null) return null;
            float downScale = Mathf.Min(1f, 1024f / Mathf.Max(1f, Mathf.Max(r.width, r.height)));
            int w = Mathf.Max(16, Mathf.RoundToInt(r.width * downScale));
            int h = Mathf.Max(16, Mathf.RoundToInt(r.height * downScale));
            if (src.width <= 0 || src.height <= 0) return null;

            RenderTexture tmp = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            RenderTexture prev = RenderTexture.active;
            Vector2 scale = new Vector2(r.width / src.width, r.height / src.height);
            Vector2 offset = new Vector2(r.x / src.width, r.y / src.height);
            Graphics.Blit(src, tmp, scale, offset);
            RenderTexture.active = tmp;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();

            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(tmp);
            return tex;
        }
    }
}
