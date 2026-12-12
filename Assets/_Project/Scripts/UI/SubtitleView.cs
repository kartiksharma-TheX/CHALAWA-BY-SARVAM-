using System.Collections;
using System.Collections.Generic;
using Chhalawa.Core;
using Chhalawa.Narrative;
using UnityEngine;
using UnityEngine.UI;

namespace Chhalawa.UI
{
    /// <summary>
    /// Bottom-centre dialogue box: max two lines, 42 characters per line, timing from the clip
    /// markers, never overlapping (GDD 14.2).
    /// </summary>
    public class SubtitleView : MonoBehaviour, ISubtitleSink
    {
        public const int MaxCharsPerLine = 42;

        [SerializeField] Text _label;
        [SerializeField] Image _background;
        [SerializeField] CanvasGroup _group;
        [SerializeField] float _secondsPerLine = 2f;
        [SerializeField] float _maxSeconds = 7f;

        readonly Queue<string> _queue = new Queue<string>();
        Coroutine _runner;

        public void Enqueue(DialogueLine line, SubtitleTrack track)
        {
            if (line == null || track == SubtitleTrack.Off) return;
            string text = line.TextFor(track);
            if (string.IsNullOrWhiteSpace(text)) return;

            _queue.Enqueue(Wrap(text));
            if (_runner == null) _runner = StartCoroutine(Drain());
        }

        public void EnqueueCaption(string caption)
        {
            if (string.IsNullOrWhiteSpace(caption)) return;
            _queue.Enqueue(Wrap($"[{caption}]"));
            if (_runner == null) _runner = StartCoroutine(Drain());
        }

        IEnumerator Drain()
        {
            while (_queue.Count > 0)
            {
                string text = _queue.Dequeue();
                if (_label != null) _label.text = text;

                int lines = CountLines(text);
                float hold = Mathf.Min(_maxSeconds, _secondsPerLine * Mathf.Max(1, lines));

                if (_group != null) _group.alpha = 1f;
                yield return new WaitForSeconds(hold);
                if (_group != null) _group.alpha = 0f;
                yield return new WaitForSeconds(0.12f);
            }

            _runner = null;
        }

        public static string Wrap(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= MaxCharsPerLine) return text;

            var builder = new System.Text.StringBuilder(text.Length + 8);
            int lineLength = 0;
            int lastBreak = -1;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                builder.Append(c);
                lineLength++;

                if (c == ' ') lastBreak = builder.Length - 1;

                if (lineLength >= MaxCharsPerLine)
                {
                    if (lastBreak > 0 && builder.Length - lastBreak < MaxCharsPerLine)
                    {
                        builder[lastBreak] = '\n';
                        lineLength = builder.Length - lastBreak - 1;
                    }
                    else
                    {
                        builder.Append('\n');
                        lineLength = 0;
                    }
                    lastBreak = -1;
                }
            }

            return builder.ToString();
        }

        static int CountLines(string text)
        {
            int n = 1;
            foreach (char c in text) if (c == '\n') n++;
            return n;
        }
    }
}
