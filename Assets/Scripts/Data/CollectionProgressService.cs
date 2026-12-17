using System;
using System.Collections.Generic;
using UnityEngine;

namespace NyawangSunda.Data
{
    public class CollectionProgressService : MonoBehaviour
    {
        private const string PrefsUnlockedKey = "NyawangSunda_UnlockedIds_v1";
        private const string PrefsLastUnlockedKey = "NyawangSunda_LastUnlockedId_v1";

        private readonly HashSet<string> _unlockedIds = new HashSet<string>();
        private string _lastUnlockedId = string.Empty;

        public event Action OnProgressChanged;

        public int UnlockedCount => _unlockedIds.Count;
        public string LastUnlockedId => _lastUnlockedId;

        private void Awake()
        {
            Load();
        }

        public void Load()
        {
            _unlockedIds.Clear();
            string raw = PlayerPrefs.GetString(PrefsUnlockedKey, string.Empty);
            if (!string.IsNullOrEmpty(raw))
            {
                string[] parts = raw.Split(',');
                for (int i = 0; i < parts.Length; i++)
                {
                    string id = parts[i].Trim();
                    if (!string.IsNullOrEmpty(id))
                    {
                        _unlockedIds.Add(id);
                    }
                }
            }

            _lastUnlockedId = PlayerPrefs.GetString(PrefsLastUnlockedKey, string.Empty);
        }

        public bool IsUnlocked(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }
            return _unlockedIds.Contains(itemId);
        }

        public bool UnlockItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                return false;
            }

            bool added = _unlockedIds.Add(itemId);
            _lastUnlockedId = itemId;
            Save();
            OnProgressChanged?.Invoke();
            return added;
        }

        public void UnlockAll(IEnumerable<CulturalItemData> items)
        {
            if (items == null)
            {
                return;
            }

            foreach (CulturalItemData item in items)
            {
                if (item != null && !string.IsNullOrEmpty(item.id))
                {
                    _unlockedIds.Add(item.id);
                    _lastUnlockedId = item.id;
                }
            }

            Save();
            OnProgressChanged?.Invoke();
        }

        public void ResetAll()
        {
            _unlockedIds.Clear();
            _lastUnlockedId = string.Empty;
            PlayerPrefs.DeleteKey(PrefsUnlockedKey);
            PlayerPrefs.DeleteKey(PrefsLastUnlockedKey);
            PlayerPrefs.Save();
            OnProgressChanged?.Invoke();
        }

        private void Save()
        {
            PlayerPrefs.SetString(PrefsUnlockedKey, string.Join(",", _unlockedIds));
            PlayerPrefs.SetString(PrefsLastUnlockedKey, _lastUnlockedId ?? string.Empty);
            PlayerPrefs.Save();
        }
    }
}
