using System;
using System.Collections;
using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;

namespace Chhalawa.AI
{
    /// <summary>
    /// An authored chase: it starts when the Director says so, never runs longer than the cap,
    /// and always ends in geometry the player chose (GDD 6.3, rule 9).
    /// </summary>
    public class ChaseSequence : MonoBehaviour
    {
        [SerializeField] EntityStalker _stalker;
        [SerializeField] Transform _player;
        [SerializeField] float _maxSeconds = 30f;
        [SerializeField] float _openChaseCap = 6f;
        [SerializeField] string _chaseId = "CH04_CORRIDOR";

        public bool IsRunning { get; private set; }
        public event Action<string, bool> ChaseEnded;   // chase id, survived

        Coroutine _job;

        public void Begin()
        {
            if (IsRunning) return;
            _job = StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            IsRunning = true;
            float openTime = 0f;
            float total = 0f;
            bool survived = true;

            while (total < _maxSeconds)
            {
                total += Time.deltaTime;

                bool inOpen = _stalker != null && _stalker.Current == EntityStalker.State.Hunt;
                openTime = inOpen ? openTime + Time.deltaTime : 0f;

                // The stalker must break off after six seconds of open ground.
                if (openTime > _openChaseCap && _stalker != null)
                    _stalker.GoTo(_player != null ? _player.position - _player.forward * 12f : transform.position);

                if (_player != null && Vector3.Distance(_player.position, transform.position) < 1.1f)
                {
                    survived = false;
                    break;
                }

                yield return null;
            }

            IsRunning = false;
            _job = null;
            Record(survived);
            ChaseEnded?.Invoke(_chaseId, survived);
        }

        void Record(bool survived)
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save)) return;
            if (save.Current == null) save.SetCurrent(new SaveData());

            if (!save.Current.FiredScareIds.Contains(_chaseId))
                save.Current.FiredScareIds.Add(_chaseId);
        }
    }
}
