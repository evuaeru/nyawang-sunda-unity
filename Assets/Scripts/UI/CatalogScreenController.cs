using System;
using System.Collections;
using System.Collections.Generic;
using NyawangSunda.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public sealed class CatalogScreenController : MonoBehaviour
    {
        [Header("Header Controls")]
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private Button demoToggleButton;
        [SerializeField] private TMP_Text demoToggleText;

        [Header("Native Pill Tabs (Frame 5)")]
        [SerializeField] private Button senjataTabButton;
        [SerializeField] private Image senjataTabBg;
        [SerializeField] private TMP_Text senjataTabLabel;
        [SerializeField] private Image senjataBadgeBg;
        [SerializeField] private TMP_Text senjataBadgeText;

        [SerializeField] private Button batikTabButton;
        [SerializeField] private Image batikTabBg;
        [SerializeField] private TMP_Text batikTabLabel;
        [SerializeField] private Image batikBadgeBg;
        [SerializeField] private TMP_Text batikBadgeText;

        [SerializeField] private Button rumahTabButton;
        [SerializeField] private Image rumahTabBg;
        [SerializeField] private TMP_Text rumahTabLabel;
        [SerializeField] private Image rumahBadgeBg;
        [SerializeField] private TMP_Text rumahBadgeText;

        [Header("Legacy Sprite Tabs (Fallback)")]
        [SerializeField] private Image senjataTabImage;
        [SerializeField] private Image batikTabImage;
        [SerializeField] private Image rumahTabImage;
        [SerializeField] private Sprite senjataDefaultSprite;
        [SerializeField] private Sprite senjataActiveSprite;
        [SerializeField] private Sprite batikDefaultSprite;
        [SerializeField] private Sprite batikActiveSprite;
        [SerializeField] private Sprite rumahDefaultSprite;
        [SerializeField] private Sprite rumahActiveSprite;

        [Header("Cards & Grid")]
        [SerializeField] private CatalogItemCardView[] cardSlots;
        [SerializeField] private ScrollRect scrollRect;

        [Header("Locked Toast")]
        [SerializeField] private GameObject lockedToastRoot;
        [SerializeField] private TMP_Text lockedToastText;
        [SerializeField] private Button lockedToastScanButton;

        private static readonly Color ActivePillBg = new Color32(0xA4, 0x42, 0x2A, 0xFF);
        private static readonly Color DefaultPillBg = new Color32(0xF5, 0xEB, 0xE1, 0xFF);
        private static readonly Color ActiveTextCol = Color.white;
        private static readonly Color DefaultTextCol = new Color32(0x27, 0x27, 0x27, 0xFF);
        private static readonly Color ActiveBadgeBgCol = new Color(1f, 1f, 1f, 0.25f);
        private static readonly Color DefaultBadgeBgCol = new Color32(0xDD, 0xCB, 0xB8, 0xFF);
        private static readonly Color DefaultBadgeTxtCol = new Color32(0x2D, 0x2D, 0x2D, 0xFF);

        private readonly List<CulturalItemData> _items = new List<CulturalItemData>();
        private CulturalCategory _activeCategory = CulturalCategory.Senjata;
        private Func<string, bool> _isUnlockedLookup;
        private Coroutine _toastCo;
        private Coroutine _scrollCo;
        private Coroutine _entranceCo;
        private Coroutine _restoreScrollCo;
        private bool _hasScrollState;
        private float _savedScrollPosition = 1f;
        private bool _isRestoringScroll;

        public CulturalCategory ActiveCategory => _activeCategory;

        public event Action OnBackRequested;
        public event Action<CulturalItemData> OnUnlockedItemSelected;
        public event Action OnScanFromLockedToastRequested;
        public event Action OnDemoToggleRequested;

        public void Configure(
            Button backBtn,
            TMP_Text progressTxt,
            Button senBtn, Image senImg, Sprite senDef, Sprite senAct,
            Button batBtn, Image batImg, Sprite batDef, Sprite batAct,
            Button rumBtn, Image rumImg, Sprite rumDef, Sprite rumAct,
            CatalogItemCardView[] cards,
            ScrollRect scroll,
            GameObject toastRoot, TMP_Text toastTxt, Button toastScanBtn,
            Button demoBtn, TMP_Text demoTxt)
        {
            backButton = backBtn;
            progressText = progressTxt;
            senjataTabButton = senBtn; senjataTabImage = senImg; senjataDefaultSprite = senDef; senjataActiveSprite = senAct;
            batikTabButton = batBtn; batikTabImage = batImg; batikDefaultSprite = batDef; batikActiveSprite = batAct;
            rumahTabButton = rumBtn; rumahTabImage = rumImg; rumahDefaultSprite = rumDef; rumahActiveSprite = rumAct;
            cardSlots = cards;
            scrollRect = scroll;
            lockedToastRoot = toastRoot;
            lockedToastText = toastTxt;
            lockedToastScanButton = toastScanBtn;
            demoToggleButton = demoBtn;
            demoToggleText = demoTxt;
        }

        public void ConfigureNativeTabs(
            Image senBg, TMP_Text senLbl, Image senBdgBg, TMP_Text senBdgTxt,
            Image batBg, TMP_Text batLbl, Image batBdgBg, TMP_Text batBdgTxt,
            Image rumBg, TMP_Text rumLbl, Image rumBdgBg, TMP_Text rumBdgTxt)
        {
            senjataTabBg = senBg; senjataTabLabel = senLbl; senjataBadgeBg = senBdgBg; senjataBadgeText = senBdgTxt;
            batikTabBg = batBg; batikTabLabel = batLbl; batikBadgeBg = batBdgBg; batikBadgeText = batBdgTxt;
            rumahTabBg = rumBg; rumahTabLabel = rumLbl; rumahBadgeBg = rumBdgBg; rumahBadgeText = rumBdgTxt;
        }

        private void Awake()
        {
            if (backButton != null) backButton.onClick.AddListener(() => OnBackRequested?.Invoke());
            if (senjataTabButton != null) senjataTabButton.onClick.AddListener(() => SelectCategory(CulturalCategory.Senjata, true));
            if (batikTabButton != null) batikTabButton.onClick.AddListener(() => SelectCategory(CulturalCategory.Batik, true));
            if (rumahTabButton != null) rumahTabButton.onClick.AddListener(() => SelectCategory(CulturalCategory.RumahAdat, true));
            if (lockedToastScanButton != null) lockedToastScanButton.onClick.AddListener(() => OnScanFromLockedToastRequested?.Invoke());
            if (demoToggleButton != null) demoToggleButton.onClick.AddListener(() => OnDemoToggleRequested?.Invoke());
            if (scrollRect != null) scrollRect.onValueChanged.AddListener(HandleScrollSpy);
        }

        private void OnEnable()
        {
            if (lockedToastRoot != null) lockedToastRoot.SetActive(false);
            if (!_hasScrollState)
            {
                _hasScrollState = true;
                _activeCategory = CulturalCategory.Senjata;
                _savedScrollPosition = 1f;
            }
            UpdateTabVisuals();
            if (scrollRect != null)
            {
                _isRestoringScroll = true;
                scrollRect.StopMovement();
                if (scrollRect.content != null)
                {
                    Canvas.ForceUpdateCanvases();
                    LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
                }
                scrollRect.verticalNormalizedPosition = _savedScrollPosition;
                if (_restoreScrollCo != null) StopCoroutine(_restoreScrollCo);
                _restoreScrollCo = StartCoroutine(RestoreScrollAfterLayout());
            }
            if (_savedScrollPosition > 0.85f)
            {
                if (_entranceCo != null) StopCoroutine(_entranceCo);
                _entranceCo = StartCoroutine(PlayCardsEntrance());
            }
        }

        private IEnumerator RestoreScrollAfterLayout()
        {
            yield return null;
            if (scrollRect != null)
            {
                if (scrollRect.content != null)
                {
                    Canvas.ForceUpdateCanvases();
                    LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
                }
                scrollRect.StopMovement();
                scrollRect.verticalNormalizedPosition = _savedScrollPosition;
            }
            _isRestoringScroll = false;
            _restoreScrollCo = null;
        }

        private void OnDisable()
        {
            SaveCurrentScrollPosition();
            StopAllCoroutines();
            _toastCo = null;
            _scrollCo = null;
            _entranceCo = null;
            _restoreScrollCo = null;
            _isRestoringScroll = false;
            if (lockedToastRoot != null) lockedToastRoot.SetActive(false);
            if (cardSlots != null)
            {
                for (int i = 0; i < cardSlots.Length; i++)
                {
                    if (cardSlots[i] == null) continue;
                    CanvasGroup cg = cardSlots[i].GetComponent<CanvasGroup>();
                    if (cg != null) cg.alpha = 1f;
                    cardSlots[i].transform.localScale = Vector3.one;
                }
            }
        }

        private void SaveCurrentScrollPosition()
        {
            if (_isRestoringScroll || _scrollCo != null || scrollRect == null || scrollRect.content == null || scrollRect.viewport == null)
            {
                return;
            }
            if (scrollRect.content.rect.height > scrollRect.viewport.rect.height + 1f)
            {
                _savedScrollPosition = Mathf.Clamp01(scrollRect.verticalNormalizedPosition);
                scrollRect.StopMovement();
            }
        }

        public void SetData(List<CulturalItemData> items, Func<string, bool> unlockedLookup)
        {
            _items.Clear();
            if (items != null) _items.AddRange(items);
            _isUnlockedLookup = unlockedLookup;
            Refresh();
        }

        public void SelectCategory(CulturalCategory category)
        {
            SelectCategory(category, false);
        }

        public void SelectCategory(CulturalCategory category, bool smoothScroll)
        {
            if (_restoreScrollCo != null)
            {
                StopCoroutine(_restoreScrollCo);
                _restoreScrollCo = null;
            }
            _isRestoringScroll = false;
            _hasScrollState = true;
            _activeCategory = category;
            UpdateTabVisuals();

            if (scrollRect != null && cardSlots != null && cardSlots.Length >= 12)
            {
                float targetY = category switch
                {
                    CulturalCategory.Senjata => 1f,
                    CulturalCategory.Batik => 0.48f,
                    CulturalCategory.RumahAdat => 0f,
                    _ => 1f
                };
                _savedScrollPosition = targetY;

                if (smoothScroll && gameObject.activeInHierarchy)
                {
                    if (_scrollCo != null) StopCoroutine(_scrollCo);
                    _scrollCo = StartCoroutine(SmoothScrollRoutine(targetY));
                }
                else
                {
                    scrollRect.verticalNormalizedPosition = targetY;
                }
            }
            else
            {
                _savedScrollPosition = 1f;
                Refresh();
                if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void HandleScrollSpy(Vector2 pos)
        {
            if (_isRestoringScroll || _scrollCo != null || !gameObject.activeInHierarchy || cardSlots == null || cardSlots.Length < 12) return;
            if (scrollRect == null || scrollRect.content == null || scrollRect.viewport == null) return;
            if (scrollRect.content.rect.height <= scrollRect.viewport.rect.height + 1f) return;

            _savedScrollPosition = Mathf.Clamp01(pos.y);

            CulturalCategory inferred = pos.y > 0.72f
                ? CulturalCategory.Senjata
                : (pos.y > 0.25f ? CulturalCategory.Batik : CulturalCategory.RumahAdat);

            if (inferred != _activeCategory)
            {
                _activeCategory = inferred;
                UpdateTabVisuals();
            }
        }

        private IEnumerator SmoothScrollRoutine(float targetY)
        {
            float startY = scrollRect.verticalNormalizedPosition;
            float elapsed = 0f;
            float dur = 0.32f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float n = NyawangUIAnimator.EmphasizedDecelerate(Mathf.Clamp01(elapsed / dur));
                scrollRect.verticalNormalizedPosition = Mathf.Lerp(startY, targetY, n);
                yield return null;
            }
            scrollRect.verticalNormalizedPosition = targetY;
            _scrollCo = null;
        }

        private IEnumerator PlayCardsEntrance()
        {
            if (cardSlots == null) yield break;
            int count = Mathf.Min(cardSlots.Length, 8);
            for (int i = 0; i < count; i++)
            {
                if (cardSlots[i] == null || !cardSlots[i].gameObject.activeInHierarchy) continue;
                RectTransform rt = cardSlots[i].GetComponent<RectTransform>();
                CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(cardSlots[i].gameObject);
                StartCoroutine(NyawangUIAnimator.AnimateScaleFade(rt, cg, 0.92f, 1f, 0f, 1f, 0.32f, i * 0.028f, true));
            }
            yield break;
        }

        public void Refresh()
        {
            int unlockedTotal = 0;
            int senCount = 0, batCount = 0, rumCount = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].category == CulturalCategory.Senjata) senCount++;
                else if (_items[i].category == CulturalCategory.Batik) batCount++;
                else if (_items[i].category == CulturalCategory.RumahAdat) rumCount++;

                if (_isUnlockedLookup != null && _isUnlockedLookup(_items[i].id))
                {
                    unlockedTotal++;
                }
            }

            if (senjataBadgeText != null) senjataBadgeText.text = senCount.ToString();
            if (batikBadgeText != null) batikBadgeText.text = batCount.ToString();
            if (rumahBadgeText != null) rumahBadgeText.text = rumCount.ToString();

            if (progressText != null)
            {
                progressText.text = $"{unlockedTotal}/{_items.Count} Kartu Terkoleksi";
            }

            if (demoToggleText != null)
            {
                demoToggleText.text = unlockedTotal >= _items.Count ? "Reset Demo" : "Buka Semua";
            }

            UpdateTabVisuals();

            List<CulturalItemData> display = new List<CulturalItemData>(_items.Count);
            if (cardSlots != null && cardSlots.Length >= 12)
            {
                AppendByCategory(display, CulturalCategory.Senjata);
                AppendByCategory(display, CulturalCategory.Batik);
                AppendByCategory(display, CulturalCategory.RumahAdat);
            }
            else
            {
                AppendByCategory(display, _activeCategory);
            }

            if (cardSlots != null)
            {
                for (int i = 0; i < cardSlots.Length; i++)
                {
                    if (cardSlots[i] == null) continue;
                    CulturalItemData item = i < display.Count ? display[i] : null;
                    bool unlocked = item != null && _isUnlockedLookup != null && _isUnlockedLookup(item.id);
                    cardSlots[i].Bind(item, unlocked, HandleCardClicked);
                }
            }

            if (scrollRect != null && scrollRect.content != null && gameObject.activeInHierarchy)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
            }
        }

        private void AppendByCategory(List<CulturalItemData> target, CulturalCategory category)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].category == category)
                {
                    target.Add(_items[i]);
                }
            }
        }

        private void UpdateTabVisuals()
        {
            ApplyNativeTabVisual(senjataTabBg, senjataTabLabel, senjataBadgeBg, senjataBadgeText, _activeCategory == CulturalCategory.Senjata);
            ApplyNativeTabVisual(batikTabBg, batikTabLabel, batikBadgeBg, batikBadgeText, _activeCategory == CulturalCategory.Batik);
            ApplyNativeTabVisual(rumahTabBg, rumahTabLabel, rumahBadgeBg, rumahBadgeText, _activeCategory == CulturalCategory.RumahAdat);

            if (senjataTabImage != null && senjataActiveSprite != null && senjataDefaultSprite != null)
                senjataTabImage.sprite = _activeCategory == CulturalCategory.Senjata ? senjataActiveSprite : senjataDefaultSprite;
            if (batikTabImage != null && batikActiveSprite != null && batikDefaultSprite != null)
                batikTabImage.sprite = _activeCategory == CulturalCategory.Batik ? batikActiveSprite : batikDefaultSprite;
            if (rumahTabImage != null && rumahActiveSprite != null && rumahDefaultSprite != null)
                rumahTabImage.sprite = _activeCategory == CulturalCategory.RumahAdat ? rumahActiveSprite : rumahDefaultSprite;
        }

        private static void ApplyNativeTabVisual(Image bg, TMP_Text label, Image badgeBg, TMP_Text badgeTxt, bool active)
        {
            if (bg != null) bg.color = active ? ActivePillBg : DefaultPillBg;
            if (label != null) label.color = active ? ActiveTextCol : DefaultTextCol;
            if (badgeBg != null) badgeBg.color = active ? ActiveBadgeBgCol : DefaultBadgeBgCol;
            if (badgeTxt != null) badgeTxt.color = active ? ActiveTextCol : DefaultBadgeTxtCol;
        }

        private void HandleCardClicked(CulturalItemData item)
        {
            if (item == null) return;
            bool unlocked = _isUnlockedLookup != null && _isUnlockedLookup(item.id);
            if (unlocked)
            {
                SaveCurrentScrollPosition();
                OnUnlockedItemSelected?.Invoke(item);
            }
            else
            {
                ShowLockedToast($"Kartu '{item.title}' belum dibuka. Scan kartu fisik terlebih dahulu!");
            }
        }

        public void ShowLockedToast(string message)
        {
            if (lockedToastRoot == null) return;
            if (lockedToastText != null) lockedToastText.text = message;
            lockedToastRoot.SetActive(true);
            if (_toastCo != null) StopCoroutine(_toastCo);
            _toastCo = StartCoroutine(AnimateToastRoutine());
        }

        private IEnumerator AnimateToastRoutine()
        {
            RectTransform rt = lockedToastRoot.GetComponent<RectTransform>();
            CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(lockedToastRoot);
            Vector2 hiddenPos = new Vector2(0f, 68f);
            Vector2 shownPos = new Vector2(0f, 92f);

            yield return NyawangUIAnimator.AnimateFadeSlide(rt, cg, 0f, 1f, hiddenPos, shownPos, 0.22f, 0f, true);

            float wait = 0f;
            while (wait < 2.2f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return NyawangUIAnimator.AnimateFadeSlide(rt, cg, 1f, 0f, shownPos, hiddenPos, 0.18f);
            lockedToastRoot.SetActive(false);
            _toastCo = null;
        }
    }
}
