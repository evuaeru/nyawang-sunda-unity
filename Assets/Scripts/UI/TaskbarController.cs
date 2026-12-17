using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public enum TaskbarTab
    {
        None = -1,
        Beranda = 0,
        Koleksi = 1,
        Panduan = 2,
        Credit = 3
    }

    public class TaskbarController : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button btnBeranda;
        [SerializeField] private Button btnKoleksi;
        [SerializeField] private Button btnScanCenter;
        [SerializeField] private Button btnPanduan;
        [SerializeField] private Button btnCredit;

        [Header("Icons")]
        [SerializeField] private Image iconBeranda;
        [SerializeField] private Image iconKoleksi;
        [SerializeField] private Image iconPanduan;
        [SerializeField] private Image iconCredit;

        [Header("Labels")]
        [SerializeField] private TMP_Text labelBeranda;
        [SerializeField] private TMP_Text labelKoleksi;
        [SerializeField] private TMP_Text labelPanduan;
        [SerializeField] private TMP_Text labelCredit;

        [Header("Icon Sprites")]
        [SerializeField] private Sprite sprBerandaDefault;
        [SerializeField] private Sprite sprBerandaActive;
        [SerializeField] private Sprite sprKoleksiDefault;
        [SerializeField] private Sprite sprKoleksiActive;
        [SerializeField] private Sprite sprPanduanDefault;
        [SerializeField] private Sprite sprPanduanActive;
        [SerializeField] private Sprite sprCreditDefault;
        [SerializeField] private Sprite sprCreditActive;

        [Header("Notification Badge")]
        [SerializeField] private GameObject badgeRoot;
        [SerializeField] private TMP_Text badgeLabel;

        private static readonly Color ActiveTextColor = new Color32(0x35, 0x13, 0x0B, 0xFF);
        private static readonly Color InactiveTextColor = new Color32(0x73, 0x73, 0x73, 0xFF);

        public event Action<TaskbarTab> OnTabClicked;
        public event Action OnScanClicked;

        public void Configure(
            Button berandaBtn, Image berandaIcon, TMP_Text berandaLbl, Sprite berandaDef, Sprite berandaAct,
            Button koleksiBtn, Image koleksiIcon, TMP_Text koleksiLbl, Sprite koleksiDef, Sprite koleksiAct,
            Button scanBtn,
            Button panduanBtn, Image panduanIcon, TMP_Text panduanLbl, Sprite panduanDef, Sprite panduanAct,
            Button creditBtn, Image creditIcon, TMP_Text creditLbl, Sprite creditDef, Sprite creditAct,
            GameObject badgeObj, TMP_Text badgeTxt)
        {
            btnBeranda = berandaBtn;
            iconBeranda = berandaIcon;
            labelBeranda = berandaLbl;
            sprBerandaDefault = berandaDef;
            sprBerandaActive = berandaAct;

            btnKoleksi = koleksiBtn;
            iconKoleksi = koleksiIcon;
            labelKoleksi = koleksiLbl;
            sprKoleksiDefault = koleksiDef;
            sprKoleksiActive = koleksiAct;

            btnScanCenter = scanBtn;

            btnPanduan = panduanBtn;
            iconPanduan = panduanIcon;
            labelPanduan = panduanLbl;
            sprPanduanDefault = panduanDef;
            sprPanduanActive = panduanAct;

            btnCredit = creditBtn;
            iconCredit = creditIcon;
            labelCredit = creditLbl;
            sprCreditDefault = creditDef;
            sprCreditActive = creditAct;

            badgeRoot = badgeObj;
            badgeLabel = badgeTxt;
        }

        private void Awake()
        {
            if (btnBeranda != null) btnBeranda.onClick.AddListener(() => OnTabClicked?.Invoke(TaskbarTab.Beranda));
            if (btnKoleksi != null) btnKoleksi.onClick.AddListener(() => OnTabClicked?.Invoke(TaskbarTab.Koleksi));
            if (btnScanCenter != null) btnScanCenter.onClick.AddListener(() => OnScanClicked?.Invoke());
            if (btnPanduan != null) btnPanduan.onClick.AddListener(() => OnTabClicked?.Invoke(TaskbarTab.Panduan));
            if (btnCredit != null) btnCredit.onClick.AddListener(() => OnTabClicked?.Invoke(TaskbarTab.Credit));
        }

        public void SetActiveTab(TaskbarTab tab)
        {
            UpdateTabVisual(iconBeranda, labelBeranda, sprBerandaDefault, sprBerandaActive, tab == TaskbarTab.Beranda);
            UpdateTabVisual(iconKoleksi, labelKoleksi, sprKoleksiDefault, sprKoleksiActive, tab == TaskbarTab.Koleksi);
            UpdateTabVisual(iconPanduan, labelPanduan, sprPanduanDefault, sprPanduanActive, tab == TaskbarTab.Panduan);
            UpdateTabVisual(iconCredit, labelCredit, sprCreditDefault, sprCreditActive, tab == TaskbarTab.Credit);
        }

        public void SetBadgeCount(int count)
        {
            if (badgeRoot == null) return;
            bool visible = count > 0;
            badgeRoot.SetActive(visible);
            if (visible && badgeLabel != null)
            {
                badgeLabel.text = count > 99 ? "99+" : count.ToString();
            }
        }

        private static void UpdateTabVisual(Image icon, TMP_Text label, Sprite defSprite, Sprite actSprite, bool active)
        {
            if (icon != null)
            {
                Sprite target = active ? actSprite : defSprite;
                if (target != null) icon.sprite = target;
            }
            if (label != null)
            {
                label.color = active ? ActiveTextColor : InactiveTextColor;
            }
        }
    }
}
