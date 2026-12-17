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

        private void Awake()
        {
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
            if (_entranceCo != null) StopCoroutine(_entranceCo);
            _entranceCo = StartCoroutine(PlayStaggeredEntrance());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _entranceCo = null;
            ResetEntranceContainer(heroContainer);
            ResetEntranceContainer(ctaContainer);
            if (ctaContainer != null && ctaContainer.parent != null)
            {
                Transform shadowTr = ctaContainer.parent.Find("CTA_Shadow");
                if (shadowTr != null) ResetEntranceContainer(shadowTr.GetComponent<RectTransform>());
            }
            ResetEntranceContainer(menuRowContainer);
            ResetEntranceContainer(sorotanSectionContainer);
        }

        private static void ResetEntranceContainer(RectTransform rt)
        {
            if (rt == null) return;
            CanvasGroup cg = rt.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = 1f;
            rt.localScale = Vector3.one;
        }

        private IEnumerator PlayStaggeredEntrance()
        {
            if (heroContainer != null)
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(null, NyawangUIAnimator.EnsureCanvasGroup(heroContainer.gameObject), 0f, 1f, Vector2.zero, Vector2.zero, 0.25f, 0f));
            if (ctaContainer != null)
            {
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(null, NyawangUIAnimator.EnsureCanvasGroup(ctaContainer.gameObject), 0f, 1f, Vector2.zero, Vector2.zero, 0.28f, 0.04f));
                if (ctaContainer.parent != null)
                {
                    Transform shadowTr = ctaContainer.parent.Find("CTA_Shadow");
                    if (shadowTr != null)
                        StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(null, NyawangUIAnimator.EnsureCanvasGroup(shadowTr.gameObject), 0f, 1f, Vector2.zero, Vector2.zero, 0.28f, 0.04f));
                }
            }
            if (menuRowContainer != null)
                StartCoroutine(NyawangUIAnimator.AnimateScaleFade(menuRowContainer, NyawangUIAnimator.EnsureCanvasGroup(menuRowContainer.gameObject), 0.96f, 1f, 0f, 1f, 0.28f, 0.09f, true));
            if (sorotanSectionContainer != null)
                StartCoroutine(NyawangUIAnimator.AnimateScaleFade(sorotanSectionContainer, NyawangUIAnimator.EnsureCanvasGroup(sorotanSectionContainer.gameObject), 0.96f, 1f, 0f, 1f, 0.28f, 0.14f, true));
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
