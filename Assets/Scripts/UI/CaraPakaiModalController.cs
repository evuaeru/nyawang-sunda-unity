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
            if (cardRect != null)
            {
                cardRect.anchoredPosition = new Vector2(0f, -660f);
                cardRect.localScale = Vector3.one * 0.96f;
            }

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
            const float dur = 0.34f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(elapsed / dur);
                float posEase = NyawangUIAnimator.EmphasizedDecelerate(n);
                float bgEase = NyawangUIAnimator.EaseOutCubic(Mathf.Clamp01(n * 1.4f));
                if (backdropGroup != null) backdropGroup.alpha = bgEase;
                if (cardRect != null)
                {
                    cardRect.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(-660f, 0f, posEase));
                    cardRect.localScale = Vector3.one * Mathf.LerpUnclamped(0.96f, 1f, posEase);
                }
                yield return null;
            }
            if (backdropGroup != null) backdropGroup.alpha = 1f;
            if (cardRect != null)
            {
                cardRect.anchoredPosition = Vector2.zero;
                cardRect.localScale = Vector3.one;
            }

            if (stepCards != null)
            {
                for (int i = 0; i < stepCards.Length; i++)
                {
                    if (stepCards[i] == null) continue;
                    CanvasGroup cg = NyawangUIAnimator.EnsureCanvasGroup(stepCards[i].gameObject);
                    StartCoroutine(NyawangUIAnimator.AnimateScaleFade(stepCards[i], cg, 0.93f, 1f, 0f, 1f, 0.28f, i * 0.045f, true));
                }
            }
            _animCo = null;
        }

        private IEnumerator HideRoutine(Action onHidden)
        {
            _isClosing = true;
            float startY = cardRect != null ? cardRect.anchoredPosition.y : 0f;
            float elapsed = 0f;
            const float dur = 0.22f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float raw = Mathf.Clamp01(elapsed / dur);
                float ease = NyawangUIAnimator.EmphasizedAccelerate(raw);
                if (backdropGroup != null) backdropGroup.alpha = Mathf.Lerp(1f, 0f, NyawangUIAnimator.EaseOutCubic(raw));
                if (cardRect != null)
                {
                    cardRect.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(startY, -660f, ease));
                    cardRect.localScale = Vector3.one * Mathf.LerpUnclamped(1f, 0.97f, ease);
                }
                yield return null;
            }
            if (cardRect != null) cardRect.localScale = Vector3.one;
            gameObject.SetActive(false);
            _isClosing = false;
            _animCo = null;
            onHidden?.Invoke();
        }
    }
}
