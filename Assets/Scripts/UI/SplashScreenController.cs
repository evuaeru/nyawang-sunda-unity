using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public sealed class SplashScreenController : MonoBehaviour
    {
        [SerializeField] private Image spinnerImage;
        [SerializeField] private Sprite[] spinnerFrames;
        [SerializeField] private Button enterHomeButton;
        [SerializeField] private float frameInterval = 0.08f;
        [SerializeField] private float loadingDuration = 1.05f;
        [SerializeField] private RectTransform emblemRt;
        [SerializeField] private RectTransform badgeRt;
        [SerializeField] private RectTransform logoTextRt;
        [SerializeField] private RectTransform taglineRt;
        [SerializeField] private RectTransform ornamentRt;

        public event Action OnEnterHomeRequested;

        private float _timer;
        private int _frameIndex;
        private bool _isLoadingTransition;
        private Coroutine _entranceCo;
        private Coroutine _loadingCo;

        public bool IsLoading => _isLoadingTransition;

        public void Configure(Image spinner, Sprite[] frames, Button enterButton)
        {
            spinnerImage = spinner;
            spinnerFrames = frames;
            enterHomeButton = enterButton;
        }

        public void ConfigureEntranceTargets(
            RectTransform emblem,
            RectTransform badge,
            RectTransform logoText,
            RectTransform tagline,
            RectTransform ornament)
        {
            emblemRt = emblem;
            badgeRt = badge;
            logoTextRt = logoText;
            taglineRt = tagline;
            ornamentRt = ornament;
        }

        private void Awake()
        {
            if (enterHomeButton != null)
            {
                enterHomeButton.onClick.AddListener(HandleEnterClicked);
            }
        }

        private void OnEnable()
        {
            _isLoadingTransition = false;
            _frameIndex = 0;
            _timer = 0f;

            if (enterHomeButton != null) enterHomeButton.interactable = true;

            // On Figma frame "1", spinner fades in cleanly when loading starts;
            // keep a soft idle state until user taps Masuk ke Beranda.
            if (spinnerImage != null)
            {
                if (spinnerFrames != null && spinnerFrames.Length > 1)
                {
                    spinnerImage.sprite = spinnerFrames[1];
                }
                spinnerImage.color = new Color(1f, 1f, 1f, 0.35f);
                spinnerImage.rectTransform.localRotation = Quaternion.identity;
            }

            if (_entranceCo != null) StopCoroutine(_entranceCo);
            _entranceCo = StartCoroutine(PlayEntranceSequence());
        }

        private void OnDisable()
        {
            if (_entranceCo != null) StopCoroutine(_entranceCo);
            if (_loadingCo != null) StopCoroutine(_loadingCo);
            _isLoadingTransition = false;
        }

        private IEnumerator PlayEntranceSequence()
        {
            if (emblemRt != null)
                StartCoroutine(NyawangUIAnimator.AnimateScaleFade(emblemRt, NyawangUIAnimator.EnsureCanvasGroup(emblemRt.gameObject), 0.86f, 1f, 0f, 1f, 0.50f, 0f, true));
            if (badgeRt != null)
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(badgeRt, NyawangUIAnimator.EnsureCanvasGroup(badgeRt.gameObject), 0f, 1f, new Vector2(badgeRt.anchoredPosition.x, -430f), new Vector2(badgeRt.anchoredPosition.x, -417f), 0.38f, 0.12f));
            if (logoTextRt != null)
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(logoTextRt, NyawangUIAnimator.EnsureCanvasGroup(logoTextRt.gameObject), 0f, 1f, new Vector2(logoTextRt.anchoredPosition.x, -448f), new Vector2(logoTextRt.anchoredPosition.x, -434f), 0.42f, 0.18f));
            if (taglineRt != null)
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(taglineRt, NyawangUIAnimator.EnsureCanvasGroup(taglineRt.gameObject), 0f, 1f, new Vector2(taglineRt.anchoredPosition.x, -497f), new Vector2(taglineRt.anchoredPosition.x, -483f), 0.40f, 0.24f));
            if (ornamentRt != null)
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(ornamentRt, NyawangUIAnimator.EnsureCanvasGroup(ornamentRt.gameObject), 0f, 1f, new Vector2(0f, -24f), Vector2.zero, 0.55f, 0.10f));
            if (enterHomeButton != null)
            {
                RectTransform btnRt = enterHomeButton.GetComponent<RectTransform>();
                StartCoroutine(NyawangUIAnimator.AnimateScaleFade(btnRt, NyawangUIAnimator.EnsureCanvasGroup(btnRt.gameObject), 0.90f, 1f, 0f, 1f, 0.40f, 0.28f, true));
            }
            yield break;
        }

        private void Update()
        {
            if (spinnerImage == null) return;

            if (_isLoadingTransition)
            {
                spinnerImage.rectTransform.Rotate(0f, 0f, -280f * Time.unscaledDeltaTime);
            }
            else
            {
                spinnerImage.rectTransform.Rotate(0f, 0f, -65f * Time.unscaledDeltaTime);
            }

            if (spinnerFrames == null || spinnerFrames.Length == 0) return;

            _timer += Time.unscaledDeltaTime;
            float interval = _isLoadingTransition ? frameInterval : frameInterval * 1.8f;
            if (_timer >= interval)
            {
                _timer -= interval;
                _frameIndex = (_frameIndex + 1) % spinnerFrames.Length;
                // Keep frame 0 subtle when cycling during active load so spinner feels continuous
                if (spinnerFrames.Length > 1 && _frameIndex == 0 && _isLoadingTransition)
                    _frameIndex = 1;
                spinnerImage.sprite = spinnerFrames[_frameIndex];
            }
        }

        private void HandleEnterClicked()
        {
            if (_isLoadingTransition) return;
            _isLoadingTransition = true;
            if (enterHomeButton != null) enterHomeButton.interactable = false;

            if (spinnerImage != null)
            {
                spinnerImage.color = Color.white;
                if (spinnerFrames != null && spinnerFrames.Length > 1)
                {
                    _frameIndex = 1;
                    spinnerImage.sprite = spinnerFrames[1];
                }
            }

            if (_loadingCo != null) StopCoroutine(_loadingCo);
            _loadingCo = StartCoroutine(LoadingSequenceRoutine());
        }

        private IEnumerator LoadingSequenceRoutine()
        {
            float elapsed = 0f;
            while (elapsed < loadingDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            _isLoadingTransition = false;
            OnEnterHomeRequested?.Invoke();
        }
    }
}
