using System;
using NyawangSunda.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public class HomeScreenController : MonoBehaviour
    {
        [Header("Navigation Buttons")]
        [SerializeField] private Button btnMulaiScan;
        [SerializeField] private Button btnKoleksiBudaya;
        [SerializeField] private Button btnCaraPakai;
        [SerializeField] private Button btnTutorial;

        [Header("Sorotan Budaya Card")]
        [SerializeField] private Image sorotanLockedImage;
        [SerializeField] private GameObject sorotanUnlockedGroup;
        [SerializeField] private Image sorotanUnlockedThumb;
        [SerializeField] private TMP_Text sorotanUnlockedCategory;
        [SerializeField] private TMP_Text sorotanUnlockedTitle;
        [SerializeField] private TMP_Text sorotanUnlockedDesc;
        [SerializeField] private Button btnSorotanCard;

        [Header("Header Status")]
        [SerializeField] private TMP_Text collectionProgressPillText;

        private CulturalItemData _currentSpotlightItem;

        public event Action OnScanRequested;
        public event Action OnCatalogRequested;
        public event Action OnCaraPakaiRequested;
        public event Action OnTutorialRequested;
        public event Action<CulturalItemData> OnSpotlightItemRequested;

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
            btnMulaiScan = mulaiScan;
            btnKoleksiBudaya = koleksi;
            btnCaraPakai = caraPakai;
            btnTutorial = tutorial;
            collectionProgressPillText = progressPill;
            sorotanLockedImage = lockedImg;
            sorotanUnlockedGroup = unlockedGrp;
            sorotanUnlockedThumb = unlockedThumb;
            sorotanUnlockedCategory = unlockedCat;
            sorotanUnlockedTitle = unlockedTtl;
            sorotanUnlockedDesc = unlockedDsc;
            btnSorotanCard = sorotanBtn;
        }

        private void Awake()
        {
            if (btnMulaiScan != null) btnMulaiScan.onClick.AddListener(() => OnScanRequested?.Invoke());
            if (btnKoleksiBudaya != null) btnKoleksiBudaya.onClick.AddListener(() => OnCatalogRequested?.Invoke());
            if (btnCaraPakai != null) btnCaraPakai.onClick.AddListener(() => OnCaraPakaiRequested?.Invoke());
            if (btnTutorial != null) btnTutorial.onClick.AddListener(() => OnTutorialRequested?.Invoke());
            if (btnSorotanCard != null)
            {
                btnSorotanCard.onClick.AddListener(() =>
                {
                    if (_currentSpotlightItem != null)
                    {
                        OnSpotlightItemRequested?.Invoke(_currentSpotlightItem);
                    }
                    else
                    {
                        OnScanRequested?.Invoke();
                    }
                });
            }
        }

        public void Refresh(int unlockedCount, int totalCount, CulturalItemData spotlightItem)
        {
            _currentSpotlightItem = spotlightItem;

            if (collectionProgressPillText != null)
            {
                collectionProgressPillText.text = unlockedCount > 0
                    ? $"Terkoleksi {unlockedCount}/{totalCount}"
                    : "Scan Kartu AR";
            }

            bool hasUnlocked = spotlightItem != null;
            if (sorotanLockedImage != null)
            {
                sorotanLockedImage.gameObject.SetActive(!hasUnlocked);
            }
            if (sorotanUnlockedGroup != null)
            {
                sorotanUnlockedGroup.SetActive(hasUnlocked);
            }

            if (hasUnlocked)
            {
                if (sorotanUnlockedThumb != null && spotlightItem.unlockedSprite != null)
                {
                    sorotanUnlockedThumb.sprite = spotlightItem.unlockedSprite;
                }
                if (sorotanUnlockedCategory != null)
                {
                    sorotanUnlockedCategory.text = spotlightItem.categoryLabel;
                }
                if (sorotanUnlockedTitle != null)
                {
                    sorotanUnlockedTitle.text = spotlightItem.title;
                }
                if (sorotanUnlockedDesc != null)
                {
                    sorotanUnlockedDesc.text = spotlightItem.definisi;
                }
            }
        }
    }
}
