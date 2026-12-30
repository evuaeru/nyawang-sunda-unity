using System;
using System.Collections;
using System.Collections.Generic;
using NyawangSunda.Data;
using UnityEngine;

namespace NyawangSunda.UI
{
    public enum AppScreen
    {
        Splash,
        Home,
        Catalog,
        CameraAR,
        ARResult,
        Credit
    }

    public sealed class NyawangUIManager : MonoBehaviour
    {
        [Header("Database & Services")]
        [SerializeField] private List<CulturalItemData> items = new List<CulturalItemData>();
        [SerializeField] private CollectionProgressService progressService;

        [Header("Screen Controllers")]
        [SerializeField] private SplashScreenController splashScreen;
        [SerializeField] private HomeScreenController homeScreen;
        [SerializeField] private CatalogScreenController catalogScreen;
        [SerializeField] private CameraARController cameraScreen;
        [SerializeField] private ARResultController arResultScreen;
        [SerializeField] private CreditScreenController creditScreen;
        [SerializeField] private CaraPakaiModalController caraPakaiModal;
        [SerializeField] private TutorialOverlayController tutorialOverlay;
        [SerializeField] private TaskbarController taskbar;

        private AppScreen _currentScreen = AppScreen.Splash;
        private AppScreen _arReturnScreen = AppScreen.Home;
        private CulturalItemData _selectedItem;
        private int _pendingNotificationCount;
        private Coroutine _transitionCo;

        public AppScreen CurrentScreen => _currentScreen;

        public void Configure(
            List<CulturalItemData> database,
            CollectionProgressService progress,
            SplashScreenController splash,
            HomeScreenController home,
            CatalogScreenController catalog,
            CameraARController cameraAr,
            ARResultController arResult,
            CreditScreenController credit,
            CaraPakaiModalController caraPakai,
            TutorialOverlayController tutorial,
            TaskbarController bar)
        {
            items = database ?? new List<CulturalItemData>();
            progressService = progress;
            splashScreen = splash;
            homeScreen = home;
            catalogScreen = catalog;
            cameraScreen = cameraAr;
            arResultScreen = arResult;
            creditScreen = credit;
            caraPakaiModal = caraPakai;
            tutorialOverlay = tutorial;
            taskbar = bar;
        }

        private void Awake()
        {
            if (items == null || items.Count == 0)
            {
                items = CulturalDatabase.CreateAll();
            }

            if (progressService == null)
            {
                progressService = GetComponent<CollectionProgressService>();
                if (progressService == null) progressService = gameObject.AddComponent<CollectionProgressService>();
            }

            progressService.Load();
            WireEvents();
        }

        private void Start()
        {
            RefreshAllViews();
            NavigateTo(AppScreen.Splash, false);
        }

        private void WireEvents()
        {
            if (splashScreen != null)
            {
                splashScreen.OnEnterHomeRequested += () => NavigateTo(AppScreen.Home);
            }

            if (homeScreen != null)
            {
                homeScreen.OnMulaiScanRequested += () => NavigateTo(AppScreen.CameraAR);
                homeScreen.OnKoleksiRequested += () => OpenCatalogScreen(true);
                homeScreen.OnCaraPakaiRequested += ShowCaraPakaiModal;
                homeScreen.OnTutorialRequested += StartTutorialFlow;
                homeScreen.OnSorotanClicked += HandleSorotanClicked;
            }

            if (catalogScreen != null)
            {
                catalogScreen.SetData(items, IsUnlocked);
                catalogScreen.OnBackRequested += () => NavigateTo(AppScreen.Home);
                catalogScreen.OnUnlockedItemSelected += item => OpenARResult(item, true, AppScreen.Catalog);
                catalogScreen.OnScanFromLockedToastRequested += () => NavigateTo(AppScreen.CameraAR);
                catalogScreen.OnDemoToggleRequested += ToggleDemoUnlockAll;
            }

            if (cameraScreen != null)
            {
                cameraScreen.SetCatalogItems(items, IsUnlocked);
                cameraScreen.OnBackRequested += () => NavigateTo(AppScreen.Home);
                cameraScreen.OnCardScanned += HandleCardScanned;
                cameraScreen.OnCardUnlockedSilent += HandleCardUnlockedSilent;
            }

            if (arResultScreen != null)
            {
                arResultScreen.OnBackRequested += () => NavigateTo(_arReturnScreen);
            }

            if (creditScreen != null)
            {
                creditScreen.OnBackRequested += () => NavigateTo(AppScreen.Home);
            }

            if (caraPakaiModal != null)
            {
                caraPakaiModal.OnCloseRequested += HideCaraPakaiModal;
            }

            if (tutorialOverlay != null)
            {
                tutorialOverlay.OnScreenContextRequired += HandleTutorialContext;
                tutorialOverlay.OnTutorialCompleted += HandleTutorialCompleted;
            }

            if (taskbar != null)
            {
                taskbar.OnTabSelected += HandleTaskbarTabSelected;
                taskbar.OnScanCenterClicked += () =>
                {
                    if (caraPakaiModal != null && caraPakaiModal.IsOpen)
                    {
                        caraPakaiModal.HideImmediate();
                    }
                    NavigateTo(AppScreen.CameraAR);
                };
            }

            if (progressService != null)
            {
                progressService.OnProgressChanged += RefreshAllViews;
            }
        }

        private void HandleTutorialContext(TutorialTargetScreen screenCtx)
        {
            if (caraPakaiModal != null && caraPakaiModal.IsOpen)
            {
                caraPakaiModal.HideImmediate();
                SyncTaskbarForScreen(_currentScreen);
            }

            switch (screenCtx)
            {
                case TutorialTargetScreen.Home:
                    NavigateTo(AppScreen.Home, true);
                    break;
                case TutorialTargetScreen.Camera:
                    NavigateTo(AppScreen.CameraAR, true);
                    break;
                case TutorialTargetScreen.ARResult:
                    CulturalItemData demoItem = items != null && items.Count > 0 ? items[0] : null;
                    if (demoItem != null)
                    {
                        _selectedItem = demoItem;
                        _arReturnScreen = AppScreen.Home;
                        arResultScreen?.ShowItem(demoItem, false);
                    }
                    NavigateTo(AppScreen.ARResult, true);
                    break;
            }
        }

        private void HandleTutorialCompleted()
        {
            if (caraPakaiModal != null && caraPakaiModal.gameObject.activeSelf)
            {
                caraPakaiModal.HideAnimated();
            }
            NavigateTo(AppScreen.Home, true);
        }

        private void HandleTaskbarTabSelected(TaskbarTab tab)
        {
            if (tab != TaskbarTab.Panduan && caraPakaiModal != null && caraPakaiModal.gameObject.activeSelf)
            {
                caraPakaiModal.HideAnimated();
            }

            switch (tab)
            {
                case TaskbarTab.Beranda:
                    NavigateTo(AppScreen.Home);
                    break;
                case TaskbarTab.Koleksi:
                    OpenCatalogScreen(true);
                    break;
                case TaskbarTab.Panduan:
                    if (caraPakaiModal != null && caraPakaiModal.IsOpen)
                    {
                        HideCaraPakaiModal();
                        break;
                    }
                    if (_currentScreen != AppScreen.Home && _currentScreen != AppScreen.Catalog && _currentScreen != AppScreen.Credit)
                    {
                        NavigateTo(AppScreen.Home);
                    }
                    ShowCaraPakaiModal();
                    break;
                case TaskbarTab.Credit:
                    NavigateTo(AppScreen.Credit);
                    break;
            }
        }

        private void OpenCatalogScreen(bool clearNotifications)
        {
            if (clearNotifications)
            {
                _pendingNotificationCount = 0;
                taskbar?.SetNotificationCount(0);
            }
            RefreshAllViews();
            NavigateTo(AppScreen.Catalog);
        }

        private void ShowCaraPakaiModal()
        {
            if (caraPakaiModal == null) return;
            caraPakaiModal.ShowAnimated();
            taskbar?.SetActiveTab(TaskbarTab.Panduan);
        }

        private void HideCaraPakaiModal()
        {
            if (caraPakaiModal == null) return;
            caraPakaiModal.HideAnimated(() => SyncTaskbarForScreen(_currentScreen));
        }

        private void StartTutorialFlow()
        {
            if (caraPakaiModal != null && caraPakaiModal.IsOpen)
            {
                caraPakaiModal.HideImmediate();
            }
            tutorialOverlay?.BeginTutorial();
        }

        private void HandleCardUnlockedSilent(CulturalItemData detectedItem)
        {
            if (detectedItem == null) return;
            bool newlyUnlocked = progressService != null && progressService.UnlockItem(detectedItem.id);
            if (newlyUnlocked)
            {
                _pendingNotificationCount++;
            }
            RefreshAllViews();
        }

        private void HandleCardScanned(CulturalItemData scannedItem)
        {
            if (scannedItem == null) return;

            bool newlyUnlocked = progressService != null && progressService.UnlockItem(scannedItem.id);
            if (newlyUnlocked)
            {
                _pendingNotificationCount++;
            }

            RefreshAllViews();
            OpenARResult(scannedItem, false, AppScreen.CameraAR);
        }

        private void HandleSorotanClicked()
        {
            CulturalItemData highlighted = GetHighlightedItem();
            if (highlighted != null && IsUnlocked(highlighted.id))
            {
                OpenARResult(highlighted, true, AppScreen.Home);
            }
            else
            {
                NavigateTo(AppScreen.CameraAR);
            }
        }

        private void OpenARResult(CulturalItemData item, bool studioPreviewMode, AppScreen returnScreen)
        {
            if (item == null) return;
            _selectedItem = item;
            _arReturnScreen = returnScreen;
            arResultScreen?.ShowItem(item, studioPreviewMode);
            NavigateTo(AppScreen.ARResult);
        }

        private void ToggleDemoUnlockAll()
        {
            if (progressService == null) return;
            if (progressService.UnlockedCount >= items.Count)
            {
                progressService.ResetAll();
                _pendingNotificationCount = 0;
            }
            else
            {
                int before = progressService.UnlockedCount;
                progressService.UnlockAll(items);
                _pendingNotificationCount += Mathf.Max(0, items.Count - before);
            }
            RefreshAllViews();
        }

        public void NavigateTo(AppScreen screen, bool animated = true)
        {
            if (_transitionCo != null)
            {
                StopCoroutine(_transitionCo);
                _transitionCo = null;
                SetAllScreensImmediate(_currentScreen);
            }

            AppScreen prevScreen = _currentScreen;
            _currentScreen = screen;

            GameObject incoming = GetScreenRoot(screen);
            GameObject outgoing = prevScreen != screen ? GetScreenRoot(prevScreen) : null;

            bool useAnim = animated && gameObject.activeInHierarchy && outgoing != null && incoming != null;
            if (!useAnim)
            {
                SetAllScreensImmediate(screen);
            }
            else
            {
                _transitionCo = StartCoroutine(TransitionScreensRoutine(outgoing, incoming, screen));
            }

            bool showTaskbar = screen == AppScreen.Home || screen == AppScreen.Catalog || screen == AppScreen.Credit;
            if (taskbar != null)
            {
                taskbar.gameObject.SetActive(showTaskbar);
                SyncTaskbarForScreen(screen);
                taskbar.SetNotificationCount(_pendingNotificationCount);
            }
        }

        private void SetAllScreensImmediate(AppScreen active)
        {
            SetScreenImmediate(splashScreen, active == AppScreen.Splash);
            SetScreenImmediate(homeScreen, active == AppScreen.Home);
            SetScreenImmediate(catalogScreen, active == AppScreen.Catalog);
            SetScreenImmediate(cameraScreen, active == AppScreen.CameraAR);
            SetScreenImmediate(arResultScreen, active == AppScreen.ARResult);
            SetScreenImmediate(creditScreen, active == AppScreen.Credit);
        }

        private static void SetScreenImmediate(MonoBehaviour ctrl, bool active)
        {
            if (ctrl == null) return;
            ctrl.gameObject.SetActive(active);
            RectTransform rt = ctrl.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = Vector2.zero;
                rt.localScale = Vector3.one;
            }
            CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(ctrl.gameObject);
            if (cg != null)
            {
                cg.alpha = active ? 1f : 0f;
                cg.blocksRaycasts = active;
                cg.interactable = active;
            }
        }

        private static int GetPeerTabOrder(AppScreen screen)
        {
            return screen switch
            {
                AppScreen.Home => 0,
                AppScreen.Catalog => 1,
                AppScreen.Credit => 2,
                _ => -1
            };
        }

        private IEnumerator TransitionScreensRoutine(GameObject outgoing, GameObject incoming, AppScreen targetScreen)
        {
            AppScreen prevScreen = GetScreenFromGameObject(outgoing);
            SetScreenIfNeither(splashScreen, outgoing, incoming);
            SetScreenIfNeither(homeScreen, outgoing, incoming);
            SetScreenIfNeither(catalogScreen, outgoing, incoming);
            SetScreenIfNeither(cameraScreen, outgoing, incoming);
            SetScreenIfNeither(arResultScreen, outgoing, incoming);
            SetScreenIfNeither(creditScreen, outgoing, incoming);

            RectTransform outRt = outgoing != null ? outgoing.GetComponent<RectTransform>() : null;
            RectTransform inRt = incoming != null ? incoming.GetComponent<RectTransform>() : null;
            CanvasGroup outCg = NyawangUIAnimator.EnsureCanvasGroup(outgoing);
            CanvasGroup inCg = NyawangUIAnimator.EnsureCanvasGroup(incoming);
            outCg.blocksRaycasts = false;
            outCg.interactable = false;

            incoming.SetActive(true);
            inCg.alpha = 0f;
            inCg.blocksRaycasts = true;
            inCg.interactable = true;

            // Material 3 Shared-Axis transition geometry:
            // Peer tabs slide smoothly left/right with depth settle; modal screens slide subtly vertically.
            int fromOrder = GetPeerTabOrder(prevScreen);
            int toOrder = GetPeerTabOrder(targetScreen);
            bool isPeerTabs = fromOrder >= 0 && toOrder >= 0 && fromOrder != toOrder;
            bool isModalEnter = targetScreen == AppScreen.CameraAR || targetScreen == AppScreen.ARResult;

            Vector2 inStartPos;
            Vector2 outEndPos;
            float inStartScale;
            float outEndScale;
            if (isPeerTabs)
            {
                float dir = toOrder > fromOrder ? 1f : -1f;
                inStartPos = new Vector2(44f * dir, 0f);
                outEndPos = new Vector2(-34f * dir, 0f);
                inStartScale = 0.975f;
                outEndScale = 0.985f;
            }
            else if (isModalEnter)
            {
                inStartPos = new Vector2(0f, -52f);
                outEndPos = new Vector2(0f, 18f);
                inStartScale = 0.97f;
                outEndScale = 0.98f;
            }
            else
            {
                inStartPos = new Vector2(0f, 22f);
                outEndPos = new Vector2(0f, -26f);
                inStartScale = 0.975f;
                outEndScale = 0.975f;
            }

            if (outRt != null)
            {
                outRt.anchoredPosition = Vector2.zero;
                outRt.localScale = Vector3.one;
            }
            if (inRt != null)
            {
                inRt.anchoredPosition = inStartPos;
                inRt.localScale = Vector3.one * inStartScale;
            }

            float elapsed = 0f;
            const float dur = 0.28f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float raw = Mathf.Clamp01(elapsed / dur);
                float motion = NyawangUIAnimator.EmphasizedDecelerate(raw);
                float outAlpha = 1f - NyawangUIAnimator.EaseOutCubic(Mathf.Clamp01(raw * 1.45f));
                float inAlpha = NyawangUIAnimator.EaseOutCubic(Mathf.Clamp01((raw - 0.06f) * 1.25f));

                if (outCg != null) outCg.alpha = outAlpha;
                if (inCg != null) inCg.alpha = inAlpha;

                if (outRt != null)
                {
                    outRt.anchoredPosition = Vector2.LerpUnclamped(Vector2.zero, outEndPos, motion);
                    outRt.localScale = Vector3.one * Mathf.LerpUnclamped(1f, outEndScale, motion);
                }
                if (inRt != null)
                {
                    inRt.anchoredPosition = Vector2.LerpUnclamped(inStartPos, Vector2.zero, motion);
                    inRt.localScale = Vector3.one * Mathf.LerpUnclamped(inStartScale, 1f, motion);
                }
                yield return null;
            }

            if (outRt != null)
            {
                outRt.anchoredPosition = Vector2.zero;
                outRt.localScale = Vector3.one;
            }
            if (inRt != null)
            {
                inRt.anchoredPosition = Vector2.zero;
                inRt.localScale = Vector3.one;
            }
            if (outCg != null) outCg.alpha = 0f;
            outgoing.SetActive(false);
            if (inCg != null) inCg.alpha = 1f;
            SetAllScreensImmediate(targetScreen);
            _transitionCo = null;
        }

        private AppScreen GetScreenFromGameObject(GameObject go)
        {
            if (go == null) return _currentScreen;
            if (splashScreen != null && splashScreen.gameObject == go) return AppScreen.Splash;
            if (homeScreen != null && homeScreen.gameObject == go) return AppScreen.Home;
            if (catalogScreen != null && catalogScreen.gameObject == go) return AppScreen.Catalog;
            if (cameraScreen != null && cameraScreen.gameObject == go) return AppScreen.CameraAR;
            if (arResultScreen != null && arResultScreen.gameObject == go) return AppScreen.ARResult;
            if (creditScreen != null && creditScreen.gameObject == go) return AppScreen.Credit;
            return _currentScreen;
        }

        private static void SetScreenIfNeither(MonoBehaviour ctrl, GameObject a, GameObject b)
        {
            if (ctrl == null) return;
            GameObject go = ctrl.gameObject;
            if (go != a && go != b && go.activeSelf) go.SetActive(false);
        }

        private GameObject GetScreenRoot(AppScreen screen)
        {
            return screen switch
            {
                AppScreen.Splash => splashScreen != null ? splashScreen.gameObject : null,
                AppScreen.Home => homeScreen != null ? homeScreen.gameObject : null,
                AppScreen.Catalog => catalogScreen != null ? catalogScreen.gameObject : null,
                AppScreen.CameraAR => cameraScreen != null ? cameraScreen.gameObject : null,
                AppScreen.ARResult => arResultScreen != null ? arResultScreen.gameObject : null,
                AppScreen.Credit => creditScreen != null ? creditScreen.gameObject : null,
                _ => null
            };
        }

        private void SyncTaskbarForScreen(AppScreen screen)
        {
            if (taskbar == null) return;
            switch (screen)
            {
                case AppScreen.Home:
                    taskbar.SetActiveTab(TaskbarTab.Beranda);
                    break;
                case AppScreen.Catalog:
                    taskbar.SetActiveTab(TaskbarTab.Koleksi);
                    break;
                case AppScreen.Credit:
                    taskbar.SetActiveTab(TaskbarTab.Credit);
                    break;
            }
        }

        private void RefreshAllViews()
        {
            int unlocked = progressService != null ? progressService.UnlockedCount : 0;
            CulturalItemData featured = GetHighlightedItem();
            Sprite featuredSprite = featured != null ? (IsUnlocked(featured.id) ? featured.unlockedSprite : featured.lockedSprite) : null;

            homeScreen?.Refresh(unlocked, items.Count, featured, featuredSprite);
            catalogScreen?.Refresh();
            cameraScreen?.SetCatalogItems(items, IsUnlocked);
            taskbar?.SetNotificationCount(_pendingNotificationCount);
        }

        private CulturalItemData GetHighlightedItem()
        {
            if (_selectedItem != null && IsUnlocked(_selectedItem.id)) return _selectedItem;
            if (progressService != null && !string.IsNullOrEmpty(progressService.LastUnlockedId))
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].id == progressService.LastUnlockedId && IsUnlocked(items[i].id))
                        return items[i];
                }
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (IsUnlocked(items[i].id)) return items[i];
            }
            return items.Count > 0 ? items[0] : null;
        }

        private bool IsUnlocked(string id)
        {
            return progressService != null && progressService.IsUnlocked(id);
        }
    }
}
