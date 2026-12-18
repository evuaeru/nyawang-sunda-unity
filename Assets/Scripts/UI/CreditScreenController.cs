using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public sealed class CreditScreenController : MonoBehaviour
    {
        [SerializeField] private Button backButton;
        [SerializeField] private RectTransform bannerRect;
        [SerializeField] private RectTransform[] entryContainers;

        public event Action OnBackRequested;

        private Coroutine _entranceCo;

        public void Configure(Button backBtn)
        {
            backButton = backBtn;
        }

        public void ConfigureAnimationTargets(RectTransform banner, RectTransform[] entries)
        {
            bannerRect = banner;
            entryContainers = entries;
        }

        private void Awake()
        {
            if (backButton != null) backButton.onClick.AddListener(() => OnBackRequested?.Invoke());
        }

        private void OnEnable()
        {
            if (_entranceCo != null) StopCoroutine(_entranceCo);
            _entranceCo = StartCoroutine(PlayEntrance());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _entranceCo = null;
            if (bannerRect != null)
            {
                CanvasGroup cg = bannerRect.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 1f;
                bannerRect.localScale = Vector3.one;
            }
            if (entryContainers != null)
            {
                for (int i = 0; i < entryContainers.Length; i++)
                {
                    RectTransform rt = entryContainers[i];
                    if (rt == null) continue;
                    CanvasGroup cg = rt.GetComponent<CanvasGroup>();
                    if (cg != null) cg.alpha = 1f;
                    rt.localScale = Vector3.one;
                }
            }
        }

        private IEnumerator PlayEntrance()
        {
            if (bannerRect != null)
            {
                CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(bannerRect.gameObject);
                StartCoroutine(NyawangUIAnimator.AnimateScaleFade(bannerRect, cg, 0.95f, 1f, 0f, 1f, 0.30f, 0f, false));
            }
            if (entryContainers != null)
            {
                for (int i = 0; i < entryContainers.Length; i++)
                {
                    RectTransform rt = entryContainers[i];
                    if (rt == null) continue;
                    CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(rt.gameObject);
                    StartCoroutine(NyawangUIAnimator.AnimateScaleFade(rt, cg, 0.94f, 1f, 0f, 1f, 0.26f, 0.07f + i * 0.055f, true));
                }
            }
            yield break;
        }
    }
}
