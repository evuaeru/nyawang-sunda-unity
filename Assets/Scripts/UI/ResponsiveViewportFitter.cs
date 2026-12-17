using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    /// <summary>
    /// Keeps the 412x917 portrait design clean in both portrait devices and landscape Editor Game Views.
    /// </summary>
    [ExecuteAlways]
    public class ResponsiveViewportFitter : MonoBehaviour
    {
        [SerializeField] private RectTransform viewportRoot;
        [SerializeField] private GameObject desktopBackdrop;
        [SerializeField] private float referenceWidth = 412f;
        [SerializeField] private float referenceHeight = 917f;

        private int _lastWidth = -1;
        private int _lastHeight = -1;

        private void OnEnable()
        {
            ApplyFit();
        }

        private void Update()
        {
            if (Screen.width != _lastWidth || Screen.height != _lastHeight)
            {
                ApplyFit();
            }
        }

        public void Configure(RectTransform targetViewport, GameObject backdrop)
        {
            viewportRoot = targetViewport;
            desktopBackdrop = backdrop;
            ApplyFit();
        }

        private void ApplyFit()
        {
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;

            if (viewportRoot == null)
            {
                return;
            }

            bool isLandscape = Screen.width > Screen.height;
            if (desktopBackdrop != null)
            {
                desktopBackdrop.SetActive(isLandscape);
            }

            if (isLandscape)
            {
                viewportRoot.anchorMin = new Vector2(0.5f, 0f);
                viewportRoot.anchorMax = new Vector2(0.5f, 1f);
                viewportRoot.pivot = new Vector2(0.5f, 0.5f);
                float aspect = referenceWidth / referenceHeight;
                float canvasWidth = viewportRoot.parent is RectTransform p ? p.rect.height * aspect : referenceWidth;
                if (canvasWidth <= 0f) canvasWidth = referenceWidth;
                viewportRoot.sizeDelta = new Vector2(canvasWidth, 0f);
                viewportRoot.anchoredPosition = Vector2.zero;
            }
            else
            {
                viewportRoot.anchorMin = Vector2.zero;
                viewportRoot.anchorMax = Vector2.one;
                viewportRoot.pivot = new Vector2(0.5f, 0.5f);
                viewportRoot.sizeDelta = Vector2.zero;
                viewportRoot.anchoredPosition = Vector2.zero;
            }
        }
    }
}
