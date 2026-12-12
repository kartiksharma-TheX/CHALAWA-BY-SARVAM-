using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;
using UnityEngine.UI;

namespace Chhalawa.UI
{
    /// <summary>
    /// Chapter select. Free players abandon and return, so re-entry has to be one tap (GDD 18.1).
    /// A chapter unlocks when the save says it was reached; the first is always open.
    /// </summary>
    public class ChapterSelectPanel : MonoBehaviour
    {
        [System.Serializable]
        public class Row
        {
            public ChapterId Chapter = ChapterId.Ch01;
            public string Title = "Pehli Barf";
            public Button Button;
            public Text Label;
        }

        [SerializeField] MenuController _menu;
        [SerializeField] System.Collections.Generic.List<Row> _rows = new System.Collections.Generic.List<Row>();

        void OnEnable() => Refresh();

        public void Refresh()
        {
            ChapterId reached = ChapterId.Ch01;
            if (ServiceLocator.TryGet<SaveSystem>(out var save) && save.Current != null)
                reached = save.Current.Chapter;

            foreach (var row in _rows)
            {
                bool unlocked = row.Chapter <= reached || row.Chapter == ChapterId.Ch01;
                if (row.Button != null) row.Button.interactable = unlocked;
                if (row.Label != null)
                    row.Label.text = unlocked ? row.Title : $"{row.Title}  (locked)";
            }
        }

        public void Pick(int chapterIndex)
        {
            if (_menu != null) _menu.LoadChapter(chapterIndex);
        }
    }
}
