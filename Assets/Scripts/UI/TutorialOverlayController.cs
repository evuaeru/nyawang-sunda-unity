using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public class TutorialOverlayController : MonoBehaviour
    {
        [SerializeField] private TMP_Text stepCounterText;
        [SerializeField] private TMP_Text tooltipTitleText;
        [SerializeField] private TMP_Text tooltipBodyText;
        [SerializeField] private RectTransform tooltipBoxRect;
        [SerializeField] private Button btnNext;
        [SerializeField] private TMP_Text nextButtonLabel;
        [SerializeField] private Button btnSkip;

        private struct TutorialStep
        {
            public string Title;
            public string Body;
            public float YFromTop;
        }

        private static readonly TutorialStep[] Steps =
        {
            new TutorialStep
            {
                Title = "Selamat Datang di Nyawang Sunda",
                Body = "Aplikasi pengenalan warisan budaya Sunda berbasis Augmented Reality melalui kartu fisik.",
                YFromTop = 210f
            },
            new TutorialStep
            {
                Title = "Mulai Scan Kartu AR",
                Body = "Tekan tombol Mulai Scan Kartu AR atau ikon kamera di tengah taskbar untuk memindai kartu.",
                YFromTop = 340f
            },
            new TutorialStep
            {
                Title = "Jelajahi Koleksi Budaya",
                Body = "Lihat 12 koleksi Senjata Pusaka, Batik Sunda, dan Rumah Adat beserta status terbuka atau terkunci.",
                YFromTop = 480f
            },
            new TutorialStep
            {
                Title = "Sorotan & Panduan",
                Body = "Kartu yang sudah berhasil dipindai akan tampil di Sorotan Budaya dan bisa dibuka kapan saja.",
                YFromTop = 610f
            },
            new TutorialStep
            {
                Title = "Putar & Pelajari Objek 3D",
                Body = "Di layar hasil scan AR, usap objek untuk memutar 3D dan buka panel Lihat Info untuk membaca sejarahnya.",
                YFromTop = 520f
            }
        };

        private int _stepIndex;

        public event Action OnTutorialCompleted;

        public void Configure(
            TMP_Text counterTxt,
            TMP_Text titleTxt,
            TMP_Text bodyTxt,
            RectTransform boxRt,
            Button nextBtn,
            TMP_Text nextLbl,
            Button skipBtn)
        {
            stepCounterText = counterTxt;
            tooltipTitleText = titleTxt;
            tooltipBodyText = bodyTxt;
            tooltipBoxRect = boxRt;
            btnNext = nextBtn;
            nextButtonLabel = nextLbl;
            btnSkip = skipBtn;
        }

        private void Awake()
        {
            if (btnNext != null) btnNext.onClick.AddListener(AdvanceStep);
            if (btnSkip != null) btnSkip.onClick.AddListener(CompleteTutorial);
        }

        private void OnEnable()
        {
            _stepIndex = 0;
            RenderStep();
        }

        private void AdvanceStep()
        {
            _stepIndex++;
            if (_stepIndex >= Steps.Length)
            {
                CompleteTutorial();
                return;
            }
            RenderStep();
        }

        private void CompleteTutorial()
        {
            gameObject.SetActive(false);
            OnTutorialCompleted?.Invoke();
        }

        private void RenderStep()
        {
            TutorialStep step = Steps[_stepIndex];
            if (stepCounterText != null)
            {
                stepCounterText.text = $"Panduan {_stepIndex + 1}/{Steps.Length}";
            }
            if (tooltipTitleText != null) tooltipTitleText.text = step.Title;
            if (tooltipBodyText != null) tooltipBodyText.text = step.Body;
            if (nextButtonLabel != null)
            {
                nextButtonLabel.text = _stepIndex == Steps.Length - 1 ? "Selesai" : "Lanjut";
            }
            if (tooltipBoxRect != null)
            {
                tooltipBoxRect.anchoredPosition = new Vector2(0f, -step.YFromTop);
            }
        }
    }
}
