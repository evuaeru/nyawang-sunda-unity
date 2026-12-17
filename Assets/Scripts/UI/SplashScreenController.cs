using System;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public class SplashScreenController : MonoBehaviour
    {
        [SerializeField] private Image spinnerImage;
        [SerializeField] private Sprite[] spinnerFrames;
        [SerializeField] private Button btnMasukBeranda;
        [SerializeField] private float frameInterval = 0.16f;

        private int _frameIndex;
        private float _timer;

        public event Action OnEnterHomeRequested;

        public void Configure(Image spinner, Sprite[] frames, Button enterButton)
        {
            spinnerImage = spinner;
            spinnerFrames = frames;
            btnMasukBeranda = enterButton;
        }

        private void Awake()
        {
            if (btnMasukBeranda != null)
            {
                btnMasukBeranda.onClick.AddListener(() => OnEnterHomeRequested?.Invoke());
            }
        }

        private void OnEnable()
        {
            _frameIndex = 0;
            _timer = 0f;
            ApplyFrame();
        }

        private void Update()
        {
            if (spinnerFrames == null || spinnerFrames.Length == 0)
            {
                return;
            }

            _timer += Time.deltaTime;
            if (_timer >= frameInterval)
            {
                _timer -= frameInterval;
                _frameIndex = (_frameIndex + 1) % spinnerFrames.Length;
                ApplyFrame();
            }
        }

        private void ApplyFrame()
        {
            if (spinnerImage != null && spinnerFrames != null && spinnerFrames.Length > 0)
            {
                spinnerImage.sprite = spinnerFrames[_frameIndex];
            }
        }
    }
}
