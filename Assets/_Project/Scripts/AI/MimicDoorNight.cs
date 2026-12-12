using System;
using System.Collections;
using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;

namespace Chhalawa.AI
{
    /// <summary>
    /// Chapter 2 set piece: four knocks at 1:40 AM, eleven seconds apart, one question allowed
    /// between them, and a door decision the save file remembers (GDD 7.2, event S18).
    /// </summary>
    public class MimicDoorNight : MonoBehaviour
    {
        [SerializeField] ReplayTest _encounter;
        [SerializeField] AudioSource _knockSource;
        [SerializeField] AudioClip _knockClip;
        [SerializeField] float _knockInterval = 11f;
        [SerializeField] int _knocks = 4;
        [SerializeField] bool _doorOpened;

        public bool DoorOpened => _doorOpened;
        public event Action<int> Knocked;
        public event Action<bool> NightResolved;

        public void Begin() => StartCoroutine(Run());

        IEnumerator Run()
        {
            for (int i = 1; i <= _knocks; i++)
            {
                yield return new WaitForSeconds(_knockInterval);

                if (_knockSource != null && _knockClip != null) _knockSource.PlayOneShot(_knockClip);
                Knocked?.Invoke(i);

                if (_encounter != null) _encounter.Begin();
            }

            Resolve();
        }

        /// <summary>Called by the door interactable. Opening it changes Chapter 5's evidence.</summary>
        public void OpenDoor()
        {
            if (_doorOpened) return;
            _doorOpened = true;
            Resolve();
        }

        void Resolve()
        {
            if (ServiceLocator.TryGet<SaveSystem>(out var save))
            {
                if (save.Current == null) save.SetCurrent(new SaveData());
                save.Current.DoorOpenedOnMimicNight = _doorOpened;
            }

            NightResolved?.Invoke(_doorOpened);
            Debug.Log($"[Ch02] mimic night resolved, door opened = {_doorOpened}");
        }
    }
}
