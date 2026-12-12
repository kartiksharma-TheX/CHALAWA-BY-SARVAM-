using System.Collections;
using Chhalawa.Core;
using Chhalawa.Platform;
using UnityEngine;
using UnityEngine.UI;

namespace Chhalawa.UI
{
    /// <summary>
    /// The one screen allowed to touch the network: downloads or deletes the 37 MB Hindi voice pack.
    /// Everything else in the game works offline (GDD 14.5, 19).
    /// </summary>
    public class LanguagePanel : MonoBehaviour
    {
        [SerializeField] Text _status;
        [SerializeField] Button _download;
        [SerializeField] Button _delete;
        [SerializeField] Slider _progress;
        [SerializeField] string _packUrl = "";
        [SerializeField] string _packSha256 = "";

        VoicePackManager _packs;
        Coroutine _job;

        void OnEnable()
        {
            if (!ServiceLocator.TryGet<PlatformServices>(out var platform))
            {
                SetStatus("Platform services unavailable.");
                return;
            }

            _packs = platform.VoicePacks;
            Refresh();
        }

        void Refresh()
        {
            bool installed = _packs != null && _packs.IsHindiInstalled;
            if (_download != null) _download.interactable = !installed;
            if (_delete != null) _delete.interactable = installed;
            if (_progress != null) _progress.gameObject.SetActive(false);

            SetStatus(installed
                ? $"Hindi voice installed ({_packs.InstalledBytes / (1024 * 1024)} MB)."
                : "Hindi voice: 37 MB. English is already installed and the game works offline without this.");
        }

        public void Download()
        {
            if (_packs == null || _job != null) return;

            if (string.IsNullOrEmpty(_packUrl))
            {
                SetStatus("No pack URL configured in this build.");
                return;
            }

            _job = StartCoroutine(DownloadRoutine());
        }

        IEnumerator DownloadRoutine()
        {
            if (_progress != null)
            {
                _progress.gameObject.SetActive(true);
                _progress.value = 0f;
            }

            yield return _packs.DownloadHindi(_packUrl, _packSha256,
                p => { if (_progress != null) _progress.value = p; },
                (ok, message) =>
                {
                    SetStatus(message);
                    if (ok && ServiceLocator.TryGet<GameSettings>(out var s))
                    {
                        s.Voice = VoiceLanguage.Hindi;
                        s.LanguageChosenByPlayer = true;
                    }
                });

            _job = null;
            Refresh();
        }

        public void Delete()
        {
            if (_packs == null) return;
            bool ok = _packs.DeleteHindi();

            if (ok && ServiceLocator.TryGet<GameSettings>(out var s) && s.Voice == VoiceLanguage.Hindi)
                s.Voice = VoiceLanguage.English;

            SetStatus(ok ? "Hindi voice removed. 37 MB reclaimed." : "Could not remove the pack.");
            Refresh();
        }

        void SetStatus(string text)
        {
            if (_status != null) _status.text = text;
            Debug.Log($"[Language] {text}");
        }
    }
}
