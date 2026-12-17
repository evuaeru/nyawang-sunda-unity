using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public sealed class SplashScreenController : MonoBehaviour
    {
        [SerializeField] private Image spinnerImage;
        [SerializeField] private Image spinnerTrackImage;
        [SerializeField] private Sprite[] spinnerFrames;
        [SerializeField] private Button enterHomeButton;
        [SerializeField] private float loadingDuration = 0.90f;
        [SerializeField] private RectTransform emblemRt;
        [SerializeField] private RectTransform badgeRt;
        [SerializeField] private RectTransform logoTextRt;
        [SerializeField] private RectTransform taglineRt;
        [SerializeField] private RectTransform ornamentRt;

        public event Action OnEnterHomeRequested;

        private bool _isLoadingTransition;
        private float _loadingElapsed;
        private float _spinAngle;
        private Coroutine _entranceCo;
        private Coroutine _loadingCo;

        public bool IsLoading => _isLoadingTransition;

        public void Configure(Image spinner, Sprite[] frames, Button enterButton)
        {
            spinnerImage = spinner;
            spinnerFrames = frames;
            enterHomeButton = enterButton;
        }

        public void ConfigureTrack(Image track)
        {
            spinnerTrackImage = track;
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
            _loadingElapsed = 0f;
            _spinAngle = 0f;

            if (enterHomeButton != null) enterHomeButton.interactable = true;

            SetupSpinnerVisuals(visible: false, fillAmount: 0f, alpha: 0f);

            if (_entranceCo != null) StopCoroutine(_entranceCo);
            _entranceCo = StartCoroutine(PlayEntranceSequence());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _entranceCo = null;
            _loadingCo = null;
            _isLoadingTransition = false;
            ResetEntranceTargets();
        }

        private static void EnsureCenterPivot(RectTransform rt)
        {
            if (rt == null) return;
            Vector2 targetPivot = new Vector2(0.5f, 0.5f);
            if ((rt.pivot - targetPivot).sqrMagnitude > 0.0001f)
            {
                float w = rt.rect.width > 1f ? rt.rect.width : rt.sizeDelta.x;
                float h = rt.rect.height > 1f ? rt.rect.height : rt.sizeDelta.y;
                rt.anchoredPosition += new Vector2((targetPivot.x - rt.pivot.x) * w, (targetPivot.y - rt.pivot.y) * h);
                rt.pivot = targetPivot;
            }
        }

        private void SetupSpinnerVisuals(bool visible, float fillAmount, float alpha)
        {
            Sprite fullRing = ResolveFullRingSprite();

            if (spinnerTrackImage != null)
            {
                EnsureCenterPivot(spinnerTrackImage.rectTransform);
                if (fullRing != null) spinnerTrackImage.sprite = fullRing;
                spinnerTrackImage.type = Image.Type.Simple;
                spinnerTrackImage.preserveAspect = true;
                spinnerTrackImage.rectTransform.localRotation = Quaternion.identity;
                spinnerTrackImage.color = new Color(1f, 1f, 1f, visible ? alpha * 0.22f : 0f);
                spinnerTrackImage.gameObject.SetActive(visible);
            }

            if (spinnerImage != null)
            {
                EnsureCenterPivot(spinnerImage.rectTransform);
                if (fullRing != null) spinnerImage.sprite = fullRing;
                spinnerImage.type = Image.Type.Filled;
                spinnerImage.fillMethod = Image.FillMethod.Radial360;
                spinnerImage.fillOrigin = (int)Image.Origin360.Top;
                spinnerImage.fillClockwise = true;
                spinnerImage.preserveAspect = true;
                spinnerImage.fillAmount = Mathf.Clamp(fillAmount, 0.15f, 0.88f);
                spinnerImage.color = new Color(1f, 1f, 1f, visible ? alpha : 0f);
                spinnerImage.rectTransform.localRotation = Quaternion.identity;
                spinnerImage.gameObject.SetActive(visible);
            }
        }

        private Sprite ResolveFullRingSprite()
        {
            if (spinnerFrames != null && spinnerFrames.Length > 0)
            {
                for (int i = spinnerFrames.Length - 1; i >= 0; i--)
                {
                    if (spinnerFrames[i] != null) return spinnerFrames[i];
                }
            }
            return spinnerImage != null ? spinnerImage.sprite : null;
        }

        private void ResetEntranceTargets()
        {
            if (emblemRt != null)
            {
                emblemRt.localScale = Vector3.one;
                NyawangUIAnimator.EnsureCanvasGroup(emblemRt.gameObject).alpha = 1f;
            }
            if (badgeRt != null)
            {
                badgeRt.anchoredPosition = new Vector2(badgeRt.anchoredPosition.x, -417f);
                NyawangUIAnimator.EnsureCanvasGroup(badgeRt.gameObject).alpha = 1f;
            }
            if (logoTextRt != null)
            {
                logoTextRt.anchoredPosition = new Vector2(logoTextRt.anchoredPosition.x, -434f);
                NyawangUIAnimator.EnsureCanvasGroup(logoTextRt.gameObject).alpha = 1f;
            }
            if (taglineRt != null)
            {
                taglineRt.anchoredPosition = new Vector2(taglineRt.anchoredPosition.x, -486f);
                NyawangUIAnimator.EnsureCanvasGroup(taglineRt.gameObject).alpha = 1f;
            }
            if (ornamentRt != null)
            {
                ornamentRt.anchoredPosition = Vector2.zero;
                NyawangUIAnimator.EnsureCanvasGroup(ornamentRt.gameObject).alpha = 1f;
            }
            if (enterHomeButton != null)
            {
                NyawangUIAnimator.EnsureCanvasGroup(enterHomeButton.gameObject).alpha = 1f;
            }
        }

        private IEnumerator PlayEntranceSequence()
        {
            if (emblemRt != null)
                StartCoroutine(NyawangUIAnimator.AnimateScaleFade(emblemRt, NyawangUIAnimator.EnsureCanvasGroup(emblemRt.gameObject), 0.88f, 1f, 0f, 1f, 0.45f, 0f, true));
            if (badgeRt != null)
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(badgeRt, NyawangUIAnimator.EnsureCanvasGroup(badgeRt.gameObject), 0f, 1f, new Vector2(badgeRt.anchoredPosition.x, -429f), new Vector2(badgeRt.anchoredPosition.x, -417f), 0.36f, 0.10f));
            if (logoTextRt != null)
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(logoTextRt, NyawangUIAnimator.EnsureCanvasGroup(logoTextRt.gameObject), 0f, 1f, new Vector2(logoTextRt.anchoredPosition.x, -448f), new Vector2(logoTextRt.anchoredPosition.x, -434f), 0.40f, 0.16f));
            if (taglineRt != null)
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(taglineRt, NyawangUIAnimator.EnsureCanvasGroup(taglineRt.gameObject), 0f, 1f, new Vector2(taglineRt.anchoredPosition.x, -499f), new Vector2(taglineRt.anchoredPosition.x, -486f), 0.38f, 0.22f));
            if (ornamentRt != null)
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(ornamentRt, NyawangUIAnimator.EnsureCanvasGroup(ornamentRt.gameObject), 0f, 1f, new Vector2(0f, -20f), Vector2.zero, 0.50f, 0.08f));
            if (enterHomeButton != null)
            {
                // Animate CanvasGroup alpha only so we never conflict with NyawangButtonFeedback scale
                CanvasGroup btnCg = NyawangUIAnimator.EnsureCanvasGroup(enterHomeButton.gameObject);
                StartCoroutine(NyawangUIAnimator.AnimateFadeSlide(null, btnCg, 0f, 1f, Vector2.zero, Vector2.zero, 0.36f, 0.26f));
            }
            yield break;
        }

        private void HandleEnterClicked()
        {
            if (_isLoadingTransition) return;
            _isLoadingTransition = true;
            _loadingElapsed = 0f;
            _spinAngle = 0f;
            if (enterHomeButton != null) enterHomeButton.interactable = false;

            if (_loadingCo != null) StopCoroutine(_loadingCo);
            _loadingCo = StartCoroutine(LoadingSequenceRoutine());
        }

        private IEnumerator LoadingSequenceRoutine()
        {
            float dur = Mathf.Max(0.45f, loadingDuration);
            SetupSpinnerVisuals(visible: true, fillAmount: 0.20f, alpha: 0f);

            while (_loadingElapsed < dur)
            {
                float dt = Time.unscaledDeltaTime;
                _loadingElapsed += dt;
                float t = Mathf.Clamp01(_loadingElapsed / dur);

                float fadeAlpha = Mathf.Clamp01(t / 0.18f);
                // Smooth breathing radial arc (0.24 -> 0.80) while rotating continuously around exact center
                float arcFill = 0.24f + 0.56f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 0.85f));

                _spinAngle -= 360f * dt;

                if (spinnerTrackImage != null)
                {
                    spinnerTrackImage.color = new Color(1f, 1f, 1f, fadeAlpha * 0.22f);
                }

                if (spinnerImage != null)
                {
                    spinnerImage.color = new Color(1f, 1f, 1f, fadeAlpha);
                    spinnerImage.fillAmount = arcFill;
                    spinnerImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, _spinAngle);
                }

                yield return null;
            }

            _isLoadingTransition = false;
            _loadingCo = null;
            OnEnterHomeRequested?.Invoke();
        }
    }
}
