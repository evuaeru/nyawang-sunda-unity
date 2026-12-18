using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public enum TaskbarTab
    {
        Beranda,
        Koleksi,
        Panduan,
        Credit
    }

    public sealed class TaskbarController : MonoBehaviour
    {
        [SerializeField] private Button berandaButton;
        [SerializeField] private Image berandaIcon;
        [SerializeField] private TMP_Text berandaLabel;
        [SerializeField] private Sprite berandaDefaultSprite;
        [SerializeField] private Sprite berandaActiveSprite;

        [SerializeField] private Button koleksiButton;
        [SerializeField] private Image koleksiIcon;
        [SerializeField] private TMP_Text koleksiLabel;
        [SerializeField] private Sprite koleksiDefaultSprite;
        [SerializeField] private Sprite koleksiActiveSprite;

        [SerializeField] private Button scanCenterButton;

        [SerializeField] private Button panduanButton;
        [SerializeField] private Image panduanIcon;
        [SerializeField] private TMP_Text panduanLabel;
        [SerializeField] private Sprite panduanDefaultSprite;
        [SerializeField] private Sprite panduanActiveSprite;

        [SerializeField] private Button creditButton;
        [SerializeField] private Image creditIcon;
        [SerializeField] private TMP_Text creditLabel;
        [SerializeField] private Sprite creditDefaultSprite;
        [SerializeField] private Sprite creditActiveSprite;

        [SerializeField] private GameObject notificationBadgeRoot;
        [SerializeField] private TMP_Text notificationBadgeText;

        private static readonly Color ActiveTextColor = new Color32(0x35, 0x13, 0x0B, 0xFF);
        private static readonly Color DefaultTextColor = new Color32(0x73, 0x73, 0x73, 0xFF);

        private TaskbarTab _currentTab = TaskbarTab.Beranda;
        private Coroutine _popCo;

        public event Action<TaskbarTab> OnTabSelected;
        public event Action OnScanCenterClicked;

        public void Configure(
            Button berandaBtn, Image berandaIcn, TMP_Text berandaLbl, Sprite berandaDef, Sprite berandaAct,
            Button koleksiBtn, Image koleksiIcn, TMP_Text koleksiLbl, Sprite koleksiDef, Sprite koleksiAct,
            Button scanBtn,
            Button panduanBtn, Image panduanIcn, TMP_Text panduanLbl, Sprite panduanDef, Sprite panduanAct,
            Button creditBtn, Image creditIcn, TMP_Text creditLbl, Sprite creditDef, Sprite creditAct,
            GameObject badgeRoot, TMP_Text badgeTxt)
        {
            berandaButton = berandaBtn; berandaIcon = berandaIcn; berandaLabel = berandaLbl;
            berandaDefaultSprite = berandaDef; berandaActiveSprite = berandaAct;

            koleksiButton = koleksiBtn; koleksiIcon = koleksiIcn; koleksiLabel = koleksiLbl;
            koleksiDefaultSprite = koleksiDef; koleksiActiveSprite = koleksiAct;

            scanCenterButton = scanBtn;

            panduanButton = panduanBtn; panduanIcon = panduanIcn; panduanLabel = panduanLbl;
            panduanDefaultSprite = panduanDef; panduanActiveSprite = panduanAct;

            creditButton = creditBtn; creditIcon = creditIcn; creditLabel = creditLbl;
            creditDefaultSprite = creditDef; creditActiveSprite = creditAct;

            notificationBadgeRoot = badgeRoot;
            notificationBadgeText = badgeTxt;
        }

        private void Awake()
        {
            if (berandaButton != null) berandaButton.onClick.AddListener(() => OnTabSelected?.Invoke(TaskbarTab.Beranda));
            if (koleksiButton != null) koleksiButton.onClick.AddListener(() => OnTabSelected?.Invoke(TaskbarTab.Koleksi));
            if (scanCenterButton != null) scanCenterButton.onClick.AddListener(() => OnScanCenterClicked?.Invoke());
            if (panduanButton != null) panduanButton.onClick.AddListener(() => OnTabSelected?.Invoke(TaskbarTab.Panduan));
            if (creditButton != null) creditButton.onClick.AddListener(() => OnTabSelected?.Invoke(TaskbarTab.Credit));
        }

        public void SetActiveTab(TaskbarTab activeTab)
        {
            bool changed = _currentTab != activeTab;
            _currentTab = activeTab;

            ApplyTabState(berandaIcon, berandaLabel, berandaDefaultSprite, berandaActiveSprite, activeTab == TaskbarTab.Beranda);
            ApplyTabState(koleksiIcon, koleksiLabel, koleksiDefaultSprite, koleksiActiveSprite, activeTab == TaskbarTab.Koleksi);
            ApplyTabState(panduanIcon, panduanLabel, panduanDefaultSprite, panduanActiveSprite, activeTab == TaskbarTab.Panduan);
            ApplyTabState(creditIcon, creditLabel, creditDefaultSprite, creditActiveSprite, activeTab == TaskbarTab.Credit);

            if (changed && gameObject.activeInHierarchy)
            {
                Image popTarget = activeTab switch
                {
                    TaskbarTab.Beranda => berandaIcon,
                    TaskbarTab.Koleksi => koleksiIcon,
                    TaskbarTab.Panduan => panduanIcon,
                    TaskbarTab.Credit => creditIcon,
                    _ => null
                };
                if (popTarget != null)
                {
                    if (_popCo != null) StopCoroutine(_popCo);
                    _popCo = StartCoroutine(PopIcon(popTarget.rectTransform));
                }
            }
        }

        private IEnumerator PopIcon(RectTransform rt)
        {
            if (rt == null) yield break;
            float elapsed = 0f;
            const float dur = 0.28f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(elapsed / dur);
                float ease = NyawangUIAnimator.EaseOutBack(n, 1.35f);
                float s = Mathf.LerpUnclamped(0.84f, 1f, ease);
                rt.localScale = Vector3.one * s;
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        public void SetNotificationCount(int unreadNewCount)
        {
            if (notificationBadgeRoot == null) return;
            bool show = unreadNewCount > 0;
            notificationBadgeRoot.SetActive(show);
            if (show && notificationBadgeText != null)
            {
                notificationBadgeText.text = unreadNewCount > 9 ? "9+" : unreadNewCount.ToString();
            }
        }

        private static void ApplyTabState(Image icon, TMP_Text label, Sprite defaultSpr, Sprite activeSpr, bool isActive)
        {
            if (icon != null)
            {
                Sprite target = isActive ? activeSpr : defaultSpr;
                if (target != null) icon.sprite = target;
            }
            if (label != null)
            {
                label.color = isActive ? ActiveTextColor : DefaultTextColor;
            }
        }
    }
}
