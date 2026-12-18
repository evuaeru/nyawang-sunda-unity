using System;
using System.Collections;
using System.Collections.Generic;
using NyawangSunda.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public sealed class HomeScreenController : MonoBehaviour
    {
        [SerializeField] private Button mulaiScanButton;
        [SerializeField] private Button koleksiMenuButton;
        [SerializeField] private Button caraPakaiMenuButton;
        [SerializeField] private Button tutorialButton;
        [SerializeField] private Button lihatSemuaButton;
        [SerializeField] private TMP_Text heroProgressPillText;

        [SerializeField] private Image sorotanLockedImage;
        [SerializeField] private GameObject sorotanUnlockedGroup;
        [SerializeField] private Image sorotanUnlockedThumb;
        [SerializeField] private TMP_Text sorotanUnlockedTitle;
        [SerializeField] private TMP_Text sorotanUnlockedDesc;
        [SerializeField] private Button sorotanCardButton;

        [Header("Entrance Animation Targets")]
        [SerializeField] private RectTransform heroContainer;
        [SerializeField] private RectTransform ctaContainer;
        [SerializeField] private RectTransform menuRowContainer;
        [SerializeField] private RectTransform sorotanSectionContainer;

        [Header("Item Thumbnails (1..12)")]
        [SerializeField] private string[] itemIds;
        [SerializeField] private Sprite[] itemThumbSprites;

        private readonly Dictionary<string, Sprite> _thumbLookup = new Dictionary<string, Sprite>();
        private Coroutine _entranceCo;
        private bool _cachedPositions;
        private Vector2 _heroBasePos;
        private Vector2 _ctaBasePos;
        private Vector2 _ctaShadowBasePos;
        private Vector2 _menuBasePos;
        private Vector2 _sorotanBasePos;

        public event Action OnMulaiScanRequested;
        public event Action OnKoleksiRequested;
        public event Action OnCaraPakaiRequested;
        public event Action OnTutorialRequested;
        public event Action OnSorotanClicked;

        public void Configure(
            Button mulaiScan,
            Button koleksi,
            Button caraPakai,
            Button tutorial,
            TMP_Text progressPill,
            Image lockedImg,
            GameObject unlockedGrp,
            Image unlockedThumb,
            TMP_Text unlockedCat,
            TMP_Text unlockedTtl,
            TMP_Text unlockedDsc,
            Button sorotanBtn)
        {
            mulaiScanButton = mulaiScan;
            koleksiMenuButton = koleksi;
            caraPakaiMenuButton = caraPakai;
            tutorialButton = tutorial;
            heroProgressPillText = progressPill;
            sorotanLockedImage = lockedImg;
            sorotanUnlockedGroup = unlockedGrp;
            sorotanUnlockedThumb = unlockedThumb;
            _ = unlockedCat; // Figma unlocked Sorotan does not show category subtitle, only title + desc
            sorotanUnlockedTitle = unlockedTtl;
            sorotanUnlockedDesc = unlockedDsc;
            sorotanCardButton = sorotanBtn;
        }

        public void ConfigureExtras(
            Button lihatSemua,
            string[] ids,
            Sprite[] thumbs,
            RectTransform hero,
            RectTransform cta,
            RectTransform menuRow,
            RectTransform sorotanSection)
        {
            lihatSemuaButton = lihatSemua;
            itemIds = ids;
            itemThumbSprites = thumbs;
            heroContainer = hero;
            ctaContainer = cta;
            menuRowContainer = menuRow;
            sorotanSectionContainer = sorotanSection;
            BuildThumbLookup();
        }

        private void CacheEntrancePositions()
        {
            if (_cachedPositions) return;
            _cachedPositions = true;
            if (heroContainer != null) _heroBasePos = heroContainer.anchoredPosition;
            if (ctaContainer != null)
            {
                _ctaBasePos = ctaContainer.anchoredPosition;
                if (ctaContainer.parent != null)
                {
                    Transform shadowTr = ctaContainer.parent.Find("CTA_Shadow");
                    if (shadowTr is RectTransform sRt) _ctaShadowBasePos = sRt.anchoredPosition;
                }
            }
            if (menuRowContainer != null) _menuBasePos = menuRowContainer.anchoredPosition;
            if (sorotanSectionContainer != null) _sorotanBasePos = sorotanSectionContainer.anchoredPosition;
        }

        private void Awake()
        {
            CacheEntrancePositions();
            BuildThumbLookup();
            if (mulaiScanButton != null) mulaiScanButton.onClick.AddListener(() => OnMulaiScanRequested?.Invoke());
            if (koleksiMenuButton != null) koleksiMenuButton.onClick.AddListener(() => OnKoleksiRequested?.Invoke());
            if (caraPakaiMenuButton != null) caraPakaiMenuButton.onClick.AddListener(() => OnCaraPakaiRequested?.Invoke());
            if (tutorialButton != null) tutorialButton.onClick.AddListener(() => OnTutorialRequested?.Invoke());
            if (lihatSemuaButton != null) lihatSemuaButton.onClick.AddListener(() => OnKoleksiRequested?.Invoke());
            if (sorotanCardButton != null) sorotanCardButton.onClick.AddListener(() => OnSorotanClicked?.Invoke());
        }

        private void OnEnable()
        {
            CacheEntrancePositions();
            if (_entranceCo != null) StopCoroutine(_entranceCo);
            _entranceCo = StartCoroutine(PlayStaggeredEntrance());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _entranceCo = null;
            ResetEntranceContainer(heroContainer, _heroBasePos);
            ResetEntranceContainer(ctaContainer, _ctaBasePos);
            if (ctaContainer != null && ctaContainer.parent != null)
            {
                Transform shadowTr = ctaContainer.parent.Find("CTA_Shadow");
                if (shadowTr != null) ResetEntranceContainer(shadowTr.GetComponent<RectTransform>(), _ctaShadowBasePos);
            }
            ResetEntranceContainer(menuRowContainer, _menuBasePos);
            ResetEntranceContainer(sorotanSectionContainer, _sorotanBasePos);
        }

        private static void ResetEntranceContainer(RectTransform rt, Vector2 basePos)
        {
            if (rt == null) return;
            CanvasGroup cg = rt.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
            rt.anchoredPosition = basePos;
            rt.localScale = Vector3.one;
        }

        private IEnumerator PlayStaggeredEntrance()
        {
            if (heroContainer != null)
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(heroContainer, NyawangUIAnimator.EnsureCanvasGroup(heroContainer.gameObject), 0f, 1f, _heroBasePos + new Vector2(0f, -14f), _heroBasePos, 0.30f, 0f));
            if (ctaContainer != null)
            {
                StartCoroutine(NyawangUIAnimator.AnimateCardSpringIn(ctaContainer, NyawangUIAnimator.EnsureCanvasGroup(ctaContainer.gameObject), _ctaBasePos + new Vector2(0f, -18f), _ctaBasePos, 0.34f, 0.04f, 0.96f));
                if (ctaContainer.parent != null)
                {
                    Transform shadowTr = ctaContainer.parent.Find("CTA_Shadow");
                    if (shadowTr is RectTransform sRt)
                        StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(sRt, NyawangUIAnimator.EnsureCanvasGroup(sRt.gameObject), 0f, 1f, _ctaShadowBasePos + new Vector2(0f, -18f), _ctaShadowBasePos, 0.34f, 0.04f));
                }
            }
            if (menuRowContainer != null)
                StartCoroutine(NyawangUIAnimator.AnimateCardSpringIn(menuRowContainer, NyawangUIAnimator.EnsureCanvasGroup(menuRowContainer.gameObject), _menuBasePos + new Vector2(0f, -20f), _menuBasePos, 0.36f, 0.09f, 0.95f));
            if (sorotanSectionContainer != null)
                StartCoroutine(NyawangUIAnimator.AnimateCardSpringIn(sorotanSectionContainer, NyawangUIAnimator.EnsureCanvasGroup(sorotanSectionContainer.gameObject), _sorotanBasePos + new Vector2(0f, -22f), _sorotanBasePos, 0.38f, 0.14f, 0.95f));
            yield break;
        }

        private void BuildThumbLookup()
        {
            _thumbLookup.Clear();
            if (itemIds == null || itemThumbSprites == null) return;
            int len = Mathf.Min(itemIds.Length, itemThumbSprites.Length);
            for (int i = 0; i < len; i++)
            {
                if (!string.IsNullOrEmpty(itemIds[i]) && itemThumbSprites[i] != null)
                {
                    _thumbLookup[itemIds[i]] = itemThumbSprites[i];
                }
            }
        }

        public void Refresh(int unlockedCount, int totalCount, CulturalItemData highlightedItem, Sprite highlightSprite)
        {
            BuildThumbLookup();

            if (heroProgressPillText != null)
            {
                heroProgressPillText.text = unlockedCount > 0
                    ? $"{unlockedCount}/{totalCount} Koleksi"
                    : "12 Koleksi Budaya";
            }

            bool hasHighlight = highlightedItem != null && unlockedCount > 0;
            if (sorotanLockedImage != null)
            {
                sorotanLockedImage.gameObject.SetActive(!hasHighlight);
            }

            if (sorotanUnlockedGroup != null)
            {
                sorotanUnlockedGroup.SetActive(hasHighlight);
            }

            if (hasHighlight)
            {
                if (sorotanUnlockedThumb != null)
                {
                    Sprite thumb = null;
                    if (!string.IsNullOrEmpty(highlightedItem.id) && _thumbLookup.TryGetValue(highlightedItem.id, out Sprite found))
                        thumb = found;
                    sorotanUnlockedThumb.sprite = thumb != null ? thumb : highlightSprite;
                    sorotanUnlockedThumb.preserveAspect = true;
                }
                if (sorotanUnlockedTitle != null) sorotanUnlockedTitle.text = highlightedItem.title;
                if (sorotanUnlockedDesc != null) sorotanUnlockedDesc.text = highlightedItem.definisi;
            }
        }
    }
}
