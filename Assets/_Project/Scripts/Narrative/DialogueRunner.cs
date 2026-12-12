using System;
using System.Collections;
using Chhalawa.Audio;
using Chhalawa.Core;
using UnityEngine;

namespace Chhalawa.Narrative
{
    /// <summary>
    /// Plays a sequence: voice on the voice bus, subtitle from the clip markers, music ducked
    /// under every line (GDD 14.2). One runner, many sequences.
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        [SerializeField] AudioSource _voiceSource;
        [SerializeField] MonoBehaviour _subtitleSink;   // any ISubtitleSink, wired in the inspector
        [SerializeField] AudioBus _audioBus;

        public bool IsPlaying { get; private set; }
        public event Action<string> SequenceFinished;   // sequence id
        public event Action<DialogueLine> LineStarted;

        Coroutine _runner;

        public void Play(DialogueDatabase sequence)
        {
            if (sequence == null || sequence.Count == 0) return;
            if (_runner != null) StopCoroutine(_runner);
            _runner = StartCoroutine(Run(sequence));
        }

        [SerializeField] System.Collections.Generic.List<DialogueDatabase> _sequences =
            new System.Collections.Generic.List<DialogueDatabase>();

        /// <summary>Called by interactions through DialogueRunnerRef, so scenes never hold direct references.</summary>
        public void PlayById(string sequenceId)
        {
            if (string.IsNullOrEmpty(sequenceId) || _sequences == null) return;

            foreach (var sequence in _sequences)
            {
                if (sequence == null || sequence.SequenceId != sequenceId) continue;
                Play(sequence);
                return;
            }

            Debug.LogWarning($"[Dialogue] sequence {sequenceId} is not registered on this runner.");
        }

        public void Stop()
        {
            if (_runner != null) StopCoroutine(_runner);
            _runner = null;
            IsPlaying = false;
            if (_audioBus != null) _audioBus.DuckForDialogue(false);
        }

        IEnumerator Run(DialogueDatabase sequence)
        {
            IsPlaying = true;
            var settings = ServiceLocator.TryGet<GameSettings>(out var s) ? s : GameSettings.Defaults();
            var track = (SubtitleTrack)settings.Subtitles;

            for (int i = 0; i < sequence.Count; i++)
            {
                var line = sequence.At(i);
                if (line == null) continue;

                LineStarted?.Invoke(line);

                var clip = line.ClipFor(settings.Voice);
                if (_voiceSource != null && clip != null)
                {
                    _voiceSource.clip = clip;
                    _voiceSource.Play();
                }

                if (_audioBus != null) _audioBus.DuckForDialogue(true);
                if (_subtitleSink is ISubtitleSink sink) sink.Enqueue(line, track);

                float duration = line.DurationFor(clip);
                yield return new WaitForSeconds(duration);
            }

            if (_audioBus != null) _audioBus.DuckForDialogue(false);
            IsPlaying = false;
            _runner = null;
            SequenceFinished?.Invoke(sequence.SequenceId);
        }
    }
}
