using System;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public class CreditScreenController : MonoBehaviour
    {
        [SerializeField] private Button btnBack;

        public event Action OnBackRequested;

        public void Configure(Button backBtn)
        {
            btnBack = backBtn;
        }

        private void Awake()
        {
            if (btnBack != null)
            {
                btnBack.onClick.AddListener(() => OnBackRequested?.Invoke());
            }
        }
    }
}
