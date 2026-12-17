using System;
using NyawangSunda.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NyawangSunda.UI
{
    public class CatalogItemCardView : MonoBehaviour
    {
        [SerializeField] private Button cardButton;
        [SerializeField] private Image cardImage;
        [SerializeField] private GameObject statusPillRoot;
        [SerializeField] private TMP_Text statusPillText;

        private CulturalItemData _item;
        private bool _isUnlocked;
        private Action<CulturalItemData, bool> _onClicked;

        public void Configure(Button btn, Image img, GameObject pillRoot, TMP_Text pillTxt)
        {
            cardButton = btn;
            cardImage = img;
            statusPillRoot = pillRoot;
            statusPillText = pillTxt;
        }

        private void Awake()
        {
            if (cardButton != null)
            {
                cardButton.onClick.AddListener(() => _onClicked?.Invoke(_item, _isUnlocked));
            }
        }

        public void Bind(CulturalItemData item, bool isUnlocked, Action<CulturalItemData, bool> onClicked)
        {
            _item = item;
            _isUnlocked = isUnlocked;
            _onClicked = onClicked;

            if (item == null)
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            if (cardImage != null)
            {
                Sprite target = isUnlocked ? item.unlockedSprite : item.lockedSprite;
                if (target != null)
                {
                    cardImage.sprite = target;
                    cardImage.preserveAspect = true;
                }
            }

            if (statusPillRoot != null)
            {
                statusPillRoot.SetActive(false);
            }
            if (statusPillText != null)
            {
                statusPillText.text = isUnlocked ? item.title : "Terkunci";
            }
        }
    }
}
