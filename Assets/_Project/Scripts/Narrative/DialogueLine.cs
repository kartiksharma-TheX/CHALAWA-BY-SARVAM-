using Chhalawa.Core;
using UnityEngine;

namespace Chhalawa.Narrative
{
    /// <summary>
    /// One spoken line. Timings come from the clip, never from a timer (GDD 14.2),
    /// so a subtitle cannot drift away from its audio.
    /// </summary>
    [CreateAssetMenu(menuName = "CHHALAWA/Dialogue Line", fileName = "DLG_New")]
    public class DialogueLine : ScriptableObject
    {
        [Header("Identity")]
        public string LineId = "DLG_000";
        public string Speaker = "AARAV";

        [Header("Voice")]
        public AudioClip HindiVoice;
        public AudioClip EnglishVoice;

        [Header("Subtitles")]
        [TextArea(2, 4)] public string Hindi;
        [TextArea(2, 4)] public string Hinglish;
        [TextArea(2, 4)] public string English;

        [Header("Timing (seconds, from the Hindi clip)")]
        public float StartOffset;
        public float EndOffset = -1f;

        public AudioClip ClipFor(VoiceLanguage language)
        {
            var clip = language == VoiceLanguage.Hindi ? HindiVoice : EnglishVoice;
            if (clip != null) return clip;

            // Never silent by accident: fall back so the scene still reads.
            return language == VoiceLanguage.Hindi ? EnglishVoice : HindiVoice;
        }

        public string TextFor(SubtitleTrack track) => track switch
        {
            SubtitleTrack.Hindi => Hindi,
            SubtitleTrack.Hinglish => Hinglish,
            SubtitleTrack.English => English,
            _ => string.Empty
        };

        public float DurationFor(AudioClip clip)
        {
            if (clip == null) return 2f;
            float end = EndOffset > 0f ? EndOffset : clip.length;
            return Mathf.Max(0.5f, end - StartOffset);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(Hindi) || string.IsNullOrWhiteSpace(Hinglish) || string.IsNullOrWhiteSpace(English))
                Debug.LogWarning($"[DialogueLine] {LineId} is missing one of the three subtitle tracks.", this);
        }
#endif
    }
}
