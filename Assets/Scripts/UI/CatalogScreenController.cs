using System;
using System.Collections;
using System.Collections.Generic;
using NyawangSunda.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public class CatalogScreenController : MonoBehaviour
    {
        [Header("Navigation")]
        [SerializeField] private Button btnBack;
        [SerializeField] private TMP_Text progressText;

        [Header("Category Tabs")]
        [SerializeField] private Button btnTabSenjata;
        [SerializeField] private Button btnTabBatik;
        [SerializeField] private Button btnTabRumah;
        [SerializeField] private Image imgTabSenjata;
        [SerializeField] private Image imgTabBatik;
        [SerializeField] private Image imgTabRumah;
        [SerializeField] private Sprite sprTabSenjataDefault;
        [SerializeField] private Sprite sprTabSenjataActive;
        [SerializeField] private Sprite sprTabBatikDefault;
        [SerializeField] private Sprite sprTabBatikActive;
        [SerializeField] private Sprite sprTabRumahDefault;
        [SerializeField] private Sprite sprTabRumahActive;

        [Header("Grid Cards")]
        [SerializeField] private CatalogItemCardView[] cardSlots;
        [SerializeField] private ScrollRect scrollRect;

        [Header("Locked Toast Prompt")]
        [SerializeField] private GameObject lockedToastRoot;
        [SerializeField] private TMP_Text lockedToastText;
        [SerializeField] private Button btnToastScan;

        [Header("Demo Utility")]
        [SerializeField] private Button btnDemoToggleAll;
        [SerializeField] private TMP_Text btnDemoLabel;

        private readonly List<CulturalItemData> _allItems = new List<CulturalItemData>();
        private CulturalCategory _activeCategory = CulturalCategory.Senjata;
        private Func<string, bool> _isUnlockedCheck;
        private Coroutine _toastCoroutine;

        public event Action OnBackRequested;
        public event Action OnScanRequested;
        public event Action<CulturalItemData> OnUnlockedItemClicked;
        public event Action OnDemoToggleAllRequested;

        public void Configure(
            Button backBtn,
            TMP_Text progressLbl,
            Button senjataBtn, Image senjataImg, Sprite senjataDef, Sprite senjataAct,
            Button batikBtn, Image batikImg, Sprite batikDef, Sprite batikAct,
            Button rumahBtn, Image rumahImg, Sprite rumahDef, Sprite rumahAct,
            CatalogItemCardView[] slots,
            ScrollRect gridScroll,
            GameObject toastRoot, TMP_Text toastTxt, Button toastScanBtn,
            Button demoBtn, TMP_Text demoLbl)
        {
            btnBack = backBtn;
            progressText = progressLbl;

            btnTabSenjata = senjataBtn;
            imgTabSenjata = senjataImg;
            sprTabSenjataDefault = senjataDef;
            sprTabSenjataActive = senjataAct;

            btnTabBatik = batikBtn;
            imgTabBatik = batikImg;
            sprTabBatikDefault = batikDef;
            sprTabBatikActive = batikAct;

            btnTabRumah = rumahBtn;
            imgTabRumah = rumahImg;
            sprTabRumahDefault = rumahDef;
            sprTabRumahActive = rumahAct;

            cardSlots = slots;
            scrollRect = gridScroll;
            lockedToastRoot = toastRoot;
            lockedToastText = toastTxt;
            btnToastScan = toastScanBtn;
            btnDemoToggleAll = demoBtn;
            btnDemoLabel = demoLbl;
        }

        private void Awake()
        {
            if (btnBack != null) btnBack.onClick.AddListener(() => OnBackRequested?.Invoke());
            if (btnTabSenjata != null) btnTabSenjata.onClick.AddListener(() => SelectCategory(CulturalCategory.Senjata));
            if (btnTabBatik != null) btnTabBatik.onClick.AddListener(() => SelectCategory(CulturalCategory.Batik));
            if (btnTabRumah != null) btnTabRumah.onClick.AddListener(() => SelectCategory(CulturalCategory.RumahAdat));
            if (btnToastScan != null) btnToastScan.onClick.AddListener(() => OnScanRequested?.Invoke());
            if (btnDemoToggleAll != null) btnDemoToggleAll.onClick.AddListener(() => OnDemoToggleAllRequested?.Invoke());
        }

        private void OnDisable()
        {
            if (lockedToastRoot != null) lockedToastRoot.SetActive(false);
        }

        public void Initialize(IReadOnlyList<CulturalItemData> items, Func<string, bool> isUnlockedCheck)
        {
            _allItems.Clear();
            if (items != null) _allItems.AddRange(items);
            _isUnlockedCheck = isUnlockedCheck;
            RefreshView();
        }

        public void SelectCategory(CulturalCategory category)
        {
            _activeCategory = category;
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
            }
            RefreshView();
        }

        public void RefreshView()
        {
            UpdateTabVisual(imgTabSenjata, sprTabSenjataDefault, sprTabSenjataActive, _activeCategory == CulturalCategory.Senjata);
            UpdateTabVisual(imgTabBatik, sprTabBatikDefault, sprTabBatikActive, _activeCategory == CulturalCategory.Batik);
            UpdateTabVisual(imgTabRumah, sprTabRumahDefault, sprTabRumahActive, _activeCategory == CulturalCategory.RumahAdat);

            int unlockedTotal = 0;
            List<CulturalItemData> filtered = new List<CulturalItemData>(4);
            for (int i = 0; i < _allItems.Count; i++)
            {
                CulturalItemData item = _allItems[i];
                bool unlocked = _isUnlockedCheck != null && _isUnlockedCheck(item.id);
                if (unlocked) unlockedTotal++;
                if (item.category == _activeCategory)
                {
                    filtered.Add(item);
                }
            }

            if (progressText != null)
            {
                progressText.text = $"{unlockedTotal}/{_allItems.Count} Kartu Terkoleksi";
            }

            if (btnDemoLabel != null)
            {
                btnDemoLabel.text = unlockedTotal >= _allItems.Count && _allItems.Count > 0 ? "Reset" : "Buka Demo";
            }

            if (cardSlots == null) return;
            for (int i = 0; i < cardSlots.Length; i++)
            {
                if (cardSlots[i] == null) continue;
                if (i < filtered.Count)
                {
                    CulturalItemData item = filtered[i];
                    bool unlocked = _isUnlockedCheck != null && _isUnlockedCheck(item.id);
                    cardSlots[i].Bind(item, unlocked, HandleCardClicked);
                }
                else
                {
                    cardSlots[i].Bind(null, false, null);
                }
            }
        }

        private void HandleCardClicked(CulturalItemData item, bool isUnlocked)
        {
            if (item == null) return;

            if (isUnlocked)
            {
                if (lockedToastRoot != null) lockedToastRoot.SetActive(false);
                OnUnlockedItemClicked?.Invoke(item);
            }
            else
            {
                ShowLockedToast($"\"{item.title}\" masih terkunci. Scan kartu fisik di Kamera AR untuk membukanya!");
            }
        }

        private void ShowLockedToast(string message)
        {
            if (lockedToastRoot == null) return;
            if (lockedToastText != null) lockedToastText.text = message;
            lockedToastRoot.SetActive(true);
            if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
            _toastCoroutine = StartCoroutine(HideToastAfterDelay(3.5f));
        }

        private IEnumerator HideToastAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (lockedToastRoot != null) lockedToastRoot.SetActive(false);
            _toastCoroutine = null;
        }

        private static void UpdateTabVisual(Image tabImage, Sprite defSprite, Sprite actSprite, bool active)
        {
            if (tabImage == null) return;
            Sprite target = active ? actSprite : defSprite;
            if (target != null) tabImage.sprite = target;
        }
    }
}
