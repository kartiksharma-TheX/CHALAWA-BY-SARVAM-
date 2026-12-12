using System.Collections.Generic;
using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;
using UnityEngine.UI;

namespace Chhalawa.UI
{
    /// <summary>
    /// The player's own deduction surface. Shows what is pinned, what connects, and the side
    /// investigation count the hidden ending needs, so the ending is discoverable (GDD 2.4).
    /// </summary>
    public class EvidenceBoard : MonoBehaviour
    {
        [System.Serializable]
        public class Entry
        {
            public string EvidenceId = ChapterFlags.EvMissingPoster;
            public string Title = "Missing poster";
            [TextArea] public string Body = "";
            public GameObject Card;
        }

        [SerializeField] List<Entry> _entries = new List<Entry>();
        [SerializeField] Text _counter;
        [SerializeField] Text _detail;
        [SerializeField] GameObject _detailRoot;

        SaveData _data;

        void OnEnable()
        {
            if (ServiceLocator.TryGet<SaveSystem>(out var save)) _data = save.Current;
            Refresh();
        }

        public void ShowDetail(int index)
        {
            if (_data == null || index < 0 || index >= _entries.Count) return;

            var entry = _entries[index];
            if (_detailRoot != null) _detailRoot.SetActive(true);
            if (_detail != null) _detail.text = $"{entry.Title}\n\n{entry.Body}";
        }

        public void Refresh()
        {
            int pinned = 0;

            foreach (var entry in _entries)
            {
                bool has = _data != null && _data.EvidenceIds.Contains(entry.EvidenceId);
                if (entry.Card != null) entry.Card.SetActive(has);
                if (has) pinned++;
            }

            int sides = _data == null ? 0 : _data.CompletedSideInvestigationIds.Count;
            if (_counter != null)
                _counter.text = $"Evidence {pinned}/{_entries.Count}   Side {sides}/{ChapterFlags.NaamRequiredSideCount}";
        }
    }
}
