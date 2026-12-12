using System;
using Chhalawa.Core;
using Chhalawa.Platform;
using Chhalawa.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chhalawa.UI
{
    /// <summary>Main menu: continue, new game, chapter select, settings, quit. No network, no login.</summary>
    public class MenuController : MonoBehaviour
    {
        [SerializeField] GameObject _mainPanel;
        [SerializeField] GameObject _chapterPanel;
        [SerializeField] GameObject _settingsPanel;
        [SerializeField] string _bootstrapScene = "Bootstrap";
        [SerializeField] string _firstChapterScene = "Ch01_VerticalSlice";

        public event Action<string> SceneRequested;

        public void ContinueGame()
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save) || !save.HasAnySlot) return;
            var data = save.LoadMostRecent();
            if (data == null) return;

            save.SetCurrent(data);
            Load(SceneFor(data.Chapter));
        }

        public void NewGame()
        {
            if (ServiceLocator.TryGet<SaveSystem>(out var save))
            {
                var fresh = new SaveData();
                save.SetCurrent(fresh);
                save.Save(1, fresh);
            }

            Load(_firstChapterScene);
        }

        public void OpenChapters() => Show(_chapterPanel);
        public void OpenSettings() => Show(_settingsPanel);
        public void Back() => Show(_mainPanel);

        public void LoadChapter(int chapterIndex)
        {
            var chapter = (ChapterId)Mathf.Clamp(chapterIndex, 1, 5);
            if (ServiceLocator.TryGet<SaveSystem>(out var save) && save.Current != null)
                save.Current.Chapter = chapter;

            Load(SceneFor(chapter));
        }

        public void Quit()
        {
            if (ServiceLocator.TryGet<SaveSystem>(out var save)) save.SaveAutosave();
            Application.Quit();
        }

        void Show(GameObject panel)
        {
            if (_mainPanel != null) _mainPanel.SetActive(panel == _mainPanel);
            if (_chapterPanel != null) _chapterPanel.SetActive(panel == _chapterPanel);
            if (_settingsPanel != null) _settingsPanel.SetActive(panel == _settingsPanel);
        }

        string SceneFor(ChapterId chapter) => chapter switch
        {
            ChapterId.Ch01 => "Ch01_VerticalSlice",
            ChapterId.Ch02 => "Ch02_Mansion",
            ChapterId.Ch03 => "Ch03_TimeShift",
            ChapterId.Ch04 => "Ch04_ChaarDeewar",
            ChapterId.Ch05 => "Ch05_Obri",
            _ => _firstChapterScene
        };

        void Load(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            SceneRequested?.Invoke(sceneName);
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                SceneManager.LoadScene(sceneName);
            else
                Debug.LogWarning($"[Menu] scene {sceneName} is not in Build Settings.");
        }
    }
}
