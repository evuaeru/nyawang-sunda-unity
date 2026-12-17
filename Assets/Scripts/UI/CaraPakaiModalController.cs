using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public sealed class CaraPakaiModalController : MonoBehaviour
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private Button backdropButton;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup backdropGroup;
        [SerializeField] private RectTransform[] stepCards;

        public event Action OnCloseRequested;

        public bool IsOpen => gameObject.activeSelf && !_isClosing;

        private Coroutine _animCo;
        private bool _isClosing;

        public void Configure(Button closeBtn, Button backdropBtn)
        {
            closeButton = closeBtn;
            backdropButton = backdropBtn;
        }

        public void ConfigureAnimationTargets(RectTransform card, CanvasGroup bgGroup, RectTransform[] cards)
        {
            cardRect = card;
            backdropGroup = bgGroup;
            stepCards = cards;
        }

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(() => OnCloseRequested?.Invoke());
            if (backdropButton != null) backdropButton.onClick.AddListener(() => OnCloseRequested?.Invoke());
        }

        public void ShowAnimated()
        {
            _isClosing = false;
            gameObject.SetActive(true);
            if (!gameObject.activeInHierarchy) return;

            if (_animCo != null) StopCoroutine(_animCo);
            _animCo = StartCoroutine(ShowRoutine());
        }

        public void HideImmediate()
        {
            if (_animCo != null)
            {
                StopCoroutine(_animCo);
                _animCo = null;
            }
            StopAllCoroutines();
            _isClosing = false;
            if (backdropGroup != null) backdropGroup.alpha = 0f;
            if (cardRect != null) cardRect.anchoredPosition = new Vector2(0f, -640f);
            gameObject.SetActive(false);
        }

        public void HideAnimated(Action onHidden = null)
        {
            if (!gameObject.activeSelf)
            {
                onHidden?.Invoke();
                return;
            }
            if (!gameObject.activeInHierarchy)
            {
                gameObject.SetActive(false);
                onHidden?.Invoke();
                return;
            }
            if (_isClosing) return;

            if (_animCo != null) StopCoroutine(_animCo);
            _animCo = StartCoroutine(HideRoutine(onHidden));
        }

        private IEnumerator ShowRoutine()
        {
            if (backdropGroup != null) backdropGroup.alpha = 0f;
            if (cardRect != null) cardRect.anchoredPosition = new Vector2(0f, -640f);

            if (stepCards != null)
            {
                for (int i = 0; i < stepCards.Length; i++)
                {
                    if (stepCards[i] == null) continue;
                    CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(stepCards[i].gameObject);
                    cg.alpha = 0f;
                }
            }

            float elapsed = 0f;
            float dur = 0.28f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(elapsed / dur);
                float ease = NyawangUIAnimator.EaseOutCubic(n);
                if (backdropGroup != null) backdropGroup.alpha = ease;
                if (cardRect != null) cardRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(-640f, 0f, ease));
                yield return null;
            }
            if (backdropGroup != null) backdropGroup.alpha = 1f;
            if (cardRect != null) cardRect.anchoredPosition = Vector2.zero;

            if (stepCards != null)
            {
                for (int i = 0; i < stepCards.Length; i++)
                {
                    if (stepCards[i] == null) continue;
                    CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(stepCards[i].gameObject);
                    StartCoroutine(NyawangUIAnimator.AnimateScaleFade(stepCards[i], cg, 0.94f, 1f, 0f, 1f, 0.22f, i * 0.05f, true));
                }
            }
            _animCo = null;
        }

        private IEnumerator HideRoutine(Action onHidden)
        {
            _isClosing = true;
            float startY = cardRect != null ? cardRect.anchoredPosition.y : 0f;
            float elapsed = 0f;
            float dur = 0.20f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float n = NyawangUIAnimator.EaseOutCubic(Mathf.Clamp01(elapsed / dur));
                if (backdropGroup != null) backdropGroup.alpha = Mathf.Lerp(1f, 0f, n);
                if (cardRect != null) cardRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, -640f, n));
                yield return null;
            }
            gameObject.SetActive(false);
            _isClosing = false;
            _animCo = null;
            onHidden?.Invoke();
        }
    }
}
