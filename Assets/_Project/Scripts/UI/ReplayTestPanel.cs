using System.Collections.Generic;
using Chhalawa.AI;
using Chhalawa.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Chhalawa.UI
{
    /// <summary>
    /// The interrogation UI: three authored questions, a 1.2 s answer or a 4 s silence,
    /// and the temperature readout that teaches the rule (GDD 5.1). Vertical-safe framing.
    /// </summary>
    public class ReplayTestPanel : MonoBehaviour
    {
        [System.Serializable]
        public class Question
        {
            public string Id = "SAFE_TARA_SONG";
            [TextArea] public string Hindi = "";
            [TextArea] public string Hinglish = "";
            [TextArea] public string English = "";
        }

        [SerializeField] ReplayTest _encounter;
        [SerializeField] GameObject _root;
        [SerializeField] Text _questionText;
        [SerializeField] Text _statusText;
        [SerializeField] Text _temperatureText;
        [SerializeField] Button[] _questionButtons;
        [SerializeField] List<Question> _questions = new List<Question>();

        float _temperature;

        void OnEnable()
        {
            if (_encounter != null)
            {
                _encounter.Answered += OnAnswered;
                _encounter.WentSilent += OnSilent;
                _encounter.Withdrew += OnWithdrew;
            }
        }

        void OnDisable()
        {
            if (_encounter != null)
            {
                _encounter.Answered -= OnAnswered;
                _encounter.WentSilent -= OnSilent;
                _encounter.Withdrew -= OnWithdrew;
            }
        }

        void Start()
        {
            if (_root != null) _root.SetActive(false);
            for (int i = 0; i < _questionButtons.Length && i < _questions.Count; i++)
            {
                int index = i;
                _questionButtons[i].onClick.AddListener(() => Ask(index));
            }
        }

        public void Open()
        {
            if (_root != null) _root.SetActive(true);
            if (_encounter != null) _encounter.Begin();
            Refresh();
        }

        public void Close()
        {
            if (_root != null) _root.SetActive(false);
            if (_encounter != null) _encounter.End();
        }

        void Ask(int index)
        {
            if (_encounter == null || index < 0 || index >= _questions.Count) return;

            var outcome = _encounter.Ask(_questions[index].Id);

            if (outcome == ReplaySession.Outcome.Silent)
            {
                _temperature += ReplaySession.TemperatureRiseOnSilence;
                SetStatus("...");
            }
            else if (outcome == ReplaySession.Outcome.AlreadyAsked)
            {
                SetStatus("Ye sawal poochh liya.");
            }

            Refresh();
        }

        void OnAnswered(string id) => SetStatus("Wo jawab de raha hai.");
        void OnSilent(string id) => SetStatus("Chup.");
        void OnWithdrew() => SetStatus("Wo peeche hat gaya. Ab bhaago.");

        void Refresh()
        {
            if (_temperatureText != null)
                _temperatureText.text = $"{_temperature:0} C";

            if (_questionText != null && _encounter != null)
                _questionText.text = $"Sawal baaki: {_encounter.QuestionsLeft}";
        }

        void SetStatus(string text)
        {
            if (_statusText != null) _statusText.text = text;
        }
    }
}
