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

    public class NyawangUIManager : MonoBehaviour
    {
        [Header("Data & Progress")]
        [SerializeField] private List<CulturalItemData> catalogItems = new List<CulturalItemData>();
        [SerializeField] private CollectionProgressService progressService;

        [Header("Screens")]
        [SerializeField] private SplashScreenController splashScreen;
        [SerializeField] private HomeScreenController homeScreen;
        [SerializeField] private CatalogScreenController catalogScreen;
        [SerializeField] private CameraARController cameraARScreen;
        [SerializeField] private ARResultController arResultScreen;
        [SerializeField] private CreditScreenController creditScreen;

        [Header("Overlays & Navigation")]
        [SerializeField] private CaraPakaiModalController caraPakaiModal;
        [SerializeField] private TutorialOverlayController tutorialOverlay;
        [SerializeField] private TaskbarController taskbar;

        private AppScreen _currentScreen = AppScreen.Splash;
        private AppScreen _arReturnScreen = AppScreen.Home;

        public void Configure(
            List<CulturalItemData> items,
            CollectionProgressService progress,
            SplashScreenController splash,
            HomeScreenController home,
            CatalogScreenController catalog,
            CameraARController cameraAr,
            ARResultController arResult,
            CreditScreenController credit,
            CaraPakaiModalController caraPakai,
            TutorialOverlayController tutorial,
            TaskbarController sharedTaskbar)
        {
            catalogItems = items ?? new List<CulturalItemData>();
            progressService = progress;
            splashScreen = splash;
            homeScreen = home;
            catalogScreen = catalog;
            cameraARScreen = cameraAr;
            arResultScreen = arResult;
            creditScreen = credit;
            caraPakaiModal = caraPakai;
            tutorialOverlay = tutorial;
            taskbar = sharedTaskbar;
        }

        private void Awake()
        {
            if (progressService == null)
            {
                progressService = GetComponent<CollectionProgressService>();
                if (progressService == null)
                {
                    progressService = gameObject.AddComponent<CollectionProgressService>();
                }
            }

            BindEvents();
        }

        private void Start()
        {
            progressService.Load();

            if (catalogScreen != null)
            {
                catalogScreen.Initialize(catalogItems, progressService.IsUnlocked);
            }
            if (cameraARScreen != null)
            {
                cameraARScreen.Initialize(catalogItems, progressService.IsUnlocked);
            }

            RefreshProgressBoundViews();
            ShowScreen(AppScreen.Splash);
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            if (tutorialOverlay != null && tutorialOverlay.gameObject.activeSelf)
            {
                tutorialOverlay.gameObject.SetActive(false);
                return;
            }
            if (caraPakaiModal != null && caraPakaiModal.gameObject.activeSelf)
            {
                CloseCaraPakaiModal();
                return;
            }
            if (_currentScreen == AppScreen.ARResult)
            {
                ShowScreen(_arReturnScreen);
                return;
            }
            if (_currentScreen == AppScreen.CameraAR || _currentScreen == AppScreen.Catalog || _currentScreen == AppScreen.Credit)
            {
                ShowScreen(AppScreen.Home);
            }
        }

        private void BindEvents()
        {
            if (progressService != null)
            {
                progressService.OnProgressChanged += RefreshProgressBoundViews;
            }

            if (splashScreen != null)
            {
                splashScreen.OnEnterHomeRequested += () => ShowScreen(AppScreen.Home);
            }

            if (homeScreen != null)
            {
                homeScreen.OnScanRequested += () => ShowScreen(AppScreen.CameraAR);
                homeScreen.OnCatalogRequested += () => ShowScreen(AppScreen.Catalog);
                homeScreen.OnCaraPakaiRequested += OpenCaraPakaiModal;
                homeScreen.OnTutorialRequested += OpenTutorialOverlay;
                homeScreen.OnSpotlightItemRequested += item => OpenResultScreen(item, fromCatalogStudio: true, startExpanded: false, returnTo: AppScreen.Home);
            }

            if (catalogScreen != null)
            {
                catalogScreen.OnBackRequested += () => ShowScreen(AppScreen.Home);
                catalogScreen.OnScanRequested += () => ShowScreen(AppScreen.CameraAR);
                catalogScreen.OnUnlockedItemClicked += item => OpenResultScreen(item, fromCatalogStudio: true, startExpanded: true, returnTo: AppScreen.Catalog);
                catalogScreen.OnDemoToggleAllRequested += HandleDemoToggleAll;
            }

            if (cameraARScreen != null)
            {
                cameraARScreen.OnBackRequested += () => ShowScreen(AppScreen.Home);
                cameraARScreen.OnCardScanned += HandleCardScanned;
            }

            if (arResultScreen != null)
            {
                arResultScreen.OnBackRequested += () => ShowScreen(_arReturnScreen);
            }

            if (creditScreen != null)
            {
                creditScreen.OnBackRequested += () => ShowScreen(AppScreen.Home);
            }

            if (caraPakaiModal != null)
            {
                caraPakaiModal.OnCloseRequested += CloseCaraPakaiModal;
            }

            if (taskbar != null)
            {
                taskbar.OnScanClicked += () =>
                {
                    CloseCaraPakaiModal();
                    ShowScreen(AppScreen.CameraAR);
                };
                taskbar.OnTabClicked += HandleTaskbarTab;
            }
        }

        public void ShowScreen(AppScreen screen)
        {
            _currentScreen = screen;

            if (splashScreen != null) splashScreen.gameObject.SetActive(screen == AppScreen.Splash);
            if (homeScreen != null) homeScreen.gameObject.SetActive(screen == AppScreen.Home);
            if (catalogScreen != null) catalogScreen.gameObject.SetActive(screen == AppScreen.Catalog);
            if (cameraARScreen != null) cameraARScreen.gameObject.SetActive(screen == AppScreen.CameraAR);
            if (arResultScreen != null) arResultScreen.gameObject.SetActive(screen == AppScreen.ARResult);
            if (creditScreen != null) creditScreen.gameObject.SetActive(screen == AppScreen.Credit);

            if (caraPakaiModal != null) caraPakaiModal.gameObject.SetActive(false);

            bool showTaskbar = screen == AppScreen.Home || screen == AppScreen.Catalog || screen == AppScreen.Credit;
            if (taskbar != null)
            {
                taskbar.gameObject.SetActive(showTaskbar);
                taskbar.SetActiveTab(MapScreenToTab(screen));
            }
        }

        private void HandleTaskbarTab(TaskbarTab tab)
        {
            switch (tab)
            {
                case TaskbarTab.Beranda:
                    ShowScreen(AppScreen.Home);
                    break;
                case TaskbarTab.Koleksi:
                    ShowScreen(AppScreen.Catalog);
                    break;
                case TaskbarTab.Panduan:
                    if (caraPakaiModal != null && caraPakaiModal.gameObject.activeSelf)
                    {
                        CloseCaraPakaiModal();
                    }
                    else
                    {
                        OpenCaraPakaiModal();
                    }
                    break;
                case TaskbarTab.Credit:
                    ShowScreen(AppScreen.Credit);
                    break;
            }
        }

        private void OpenCaraPakaiModal()
        {
            if (caraPakaiModal != null)
            {
                caraPakaiModal.gameObject.SetActive(true);
            }
            if (taskbar != null)
            {
                taskbar.SetActiveTab(TaskbarTab.Panduan);
            }
        }

        private void CloseCaraPakaiModal()
        {
            if (caraPakaiModal != null)
            {
                caraPakaiModal.gameObject.SetActive(false);
            }
            if (taskbar != null)
            {
                taskbar.SetActiveTab(MapScreenToTab(_currentScreen));
            }
        }

        private void OpenTutorialOverlay()
        {
            if (tutorialOverlay != null)
            {
                tutorialOverlay.gameObject.SetActive(true);
            }
        }

        private void HandleCardScanned(CulturalItemData item)
        {
            if (item == null) return;
            progressService.UnlockItem(item.id);
            OpenResultScreen(item, fromCatalogStudio: false, startExpanded: false, returnTo: AppScreen.Home);
        }

        private void OpenResultScreen(CulturalItemData item, bool fromCatalogStudio, bool startExpanded, AppScreen returnTo)
        {
            if (item == null || arResultScreen == null) return;
            _arReturnScreen = returnTo;
            ShowScreen(AppScreen.ARResult);
            arResultScreen.ShowItem(item, fromCatalogStudio, startExpanded);
        }

        private void HandleDemoToggleAll()
        {
            if (progressService == null) return;
            if (progressService.UnlockedCount >= catalogItems.Count)
            {
                progressService.ResetAll();
            }
            else
            {
                progressService.UnlockAll(catalogItems);
            }
        }

        private void RefreshProgressBoundViews()
        {
            if (progressService == null) return;

            CulturalItemData spotlight = FindItemById(progressService.LastUnlockedId);
            if (spotlight == null && progressService.UnlockedCount > 0)
            {
                for (int i = 0; i < catalogItems.Count; i++)
                {
                    if (progressService.IsUnlocked(catalogItems[i].id))
                    {
                        spotlight = catalogItems[i];
                        break;
                    }
                }
            }

            if (homeScreen != null)
            {
                homeScreen.Refresh(progressService.UnlockedCount, catalogItems.Count, spotlight);
            }
            if (catalogScreen != null)
            {
                catalogScreen.RefreshView();
            }
            if (cameraARScreen != null)
            {
                cameraARScreen.RefreshDrawerStatus();
            }
            if (taskbar != null)
            {
                taskbar.SetBadgeCount(progressService.UnlockedCount == 0 ? 1 : 0);
            }
        }

        private CulturalItemData FindItemById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < catalogItems.Count; i++)
            {
                if (catalogItems[i] != null && catalogItems[i].id == id)
                {
                    return catalogItems[i];
                }
            }
            return null;
        }

        private static TaskbarTab MapScreenToTab(AppScreen screen)
        {
            switch (screen)
            {
                case AppScreen.Home:
                    return TaskbarTab.Beranda;
                case AppScreen.Catalog:
                    return TaskbarTab.Koleksi;
                case AppScreen.Credit:
                    return TaskbarTab.Credit;
                default:
                    return TaskbarTab.None;
            }
        }
    }
}
