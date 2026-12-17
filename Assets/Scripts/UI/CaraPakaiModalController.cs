using System;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public class CaraPakaiModalController : MonoBehaviour
    {
        [SerializeField] private Button btnClose;
        [SerializeField] private Button btnBackdropClose;

        public event Action OnCloseRequested;

        public void Configure(Button closeBtn, Button backdropBtn)
        {
            btnClose = closeBtn;
            btnBackdropClose = backdropBtn;
        }

        private void Awake()
        {
            if (btnClose != null) btnClose.onClick.AddListener(() => OnCloseRequested?.Invoke());
            if (btnBackdropClose != null) btnBackdropClose.onClick.AddListener(() => OnCloseRequested?.Invoke());
        }
    }
}
