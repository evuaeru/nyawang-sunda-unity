using System;
using NyawangSunda.Data;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public sealed class CatalogItemCardView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image cardImage;

        private CulturalItemData _item;
        private Action<CulturalItemData> _onClick;

        public void Configure(Button btn, Image img)
        {
            button = btn;
            cardImage = img;
        }

        private void Awake()
        {
            if (button != null)
            {
                button.onClick.AddListener(HandleClick);
            }
        }

        public void Bind(CulturalItemData item, bool isUnlocked, Action<CulturalItemData> onClick)
        {
            _item = item;
            _onClick = onClick;

            if (item == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            if (cardImage != null)
            {
                Sprite target = isUnlocked ? item.unlockedSprite : item.lockedSprite;
                cardImage.sprite = target != null ? target : item.lockedSprite;
                cardImage.color = Color.white;
                cardImage.preserveAspect = true;
                cardImage.enabled = cardImage.sprite != null;
            }
        }

        private void HandleClick()
        {
            if (_item != null)
            {
                _onClick?.Invoke(_item);
            }
        }
    }
}
