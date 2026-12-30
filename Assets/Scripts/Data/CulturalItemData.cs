using System;
using UnityEngine;

namespace NyawangSunda.Data
{
    public enum CulturalCategory
    {
        Senjata = 0,
        Batik = 1,
        RumahAdat = 2
    }

    [Serializable]
    public class CulturalItemData
    {
        public string id;
        public CulturalCategory category;
        public string categoryLabel;
        public string title;
        public string subtitle;
        public string definisi;
        public string ciriKhas;
        public string sejarah;
        public Sprite lockedSprite;
        public Sprite unlockedSprite;
        public GameObject modelPrefab;
        public AnimationClip animationClip;
        public Texture2D markerTexture;
        public Texture2D detailTexture;
    }
}
