using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;

namespace Chhalawa.World
{
    /// <summary>
    /// Swaps one room between 2021 and 2024 behind a closed door (GDD 6, 17).
    /// Three authored layer sets per interior; the shift lasts 40 s and never happens in the open.
    /// </summary>
    public class TimeShiftController : MonoBehaviour
    {
        [System.Serializable]
        public class RoomLayers
        {
            public string RoomId = "Hall";
            public GameObject Present2024;
            public GameObject Past2021;
            public GameObject Frozen2021;
        }

        [SerializeField] List<RoomLayers> _rooms = new List<RoomLayers>();
        [SerializeField] float _shiftSeconds = 40f;
        [SerializeField] AudioSource _shiftAudio;
        [SerializeField] AudioClip _shiftClip;

        public bool IsShifted { get; private set; }
        public string CurrentRoom { get; private set; }

        public event Action<string, bool> Shifted;

        Coroutine _job;

        public bool CanShift(string roomId)
        {
            var room = Find(roomId);
            return room != null && !IsShifted && _job == null;
        }

        public void Shift(string roomId, bool toPast)
        {
            if (!CanShift(roomId)) return;
            _job = StartCoroutine(Run(roomId, toPast));
        }

        IEnumerator Run(string roomId, bool toPast)
        {
            var room = Find(roomId);
            if (room == null) yield break;

            if (_shiftAudio != null && _shiftClip != null) _shiftAudio.PlayOneShot(_shiftClip);

            // Occlusion first: the swap must never be seen. Door closed, or the player is looking away.
            if (room.Present2024 != null) room.Present2024.SetActive(!toPast);
            if (room.Past2021 != null) room.Past2021.SetActive(toPast);
            if (room.Frozen2021 != null) room.Frozen2021.SetActive(false);

            IsShifted = toPast;
            CurrentRoom = roomId;
            Shifted?.Invoke(roomId, toPast);

            if (!toPast)
            {
                _job = null;
                yield break;
            }

            yield return new WaitForSeconds(_shiftSeconds);

            if (room.Past2021 != null) room.Past2021.SetActive(false);
            if (room.Present2024 != null) room.Present2024.SetActive(true);

            IsShifted = false;
            _job = null;
            Shifted?.Invoke(roomId, false);
        }

        public void ShiftFrozen(string roomId)
        {
            var room = Find(roomId);
            if (room == null) return;

            if (room.Present2024 != null) room.Present2024.SetActive(false);
            if (room.Past2021 != null) room.Past2021.SetActive(false);
            if (room.Frozen2021 != null) room.Frozen2021.SetActive(true);

            IsShifted = true;
            CurrentRoom = roomId;
            Shifted?.Invoke(roomId, true);
        }

        RoomLayers Find(string roomId)
        {
            foreach (var room in _rooms)
                if (room != null && room.RoomId == roomId) return room;
            return null;
        }
    }
}
