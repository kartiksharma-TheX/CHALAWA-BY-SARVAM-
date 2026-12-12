using System;
using System.Collections;
using System.Collections.Generic;
using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;

namespace Chhalawa.Interaction.Ch03
{
    /// <summary>
    /// Raise, flash, eject, develop. A photo reveals 2021 residue for a limited time and is
    /// never a universal enemy detector (GDD 6). Eight shots, three packs per chapter.
    /// </summary>
    public class PolaroidCamera : MonoBehaviour
    {
        [SerializeField] Transform _lens;
        [SerializeField] AudioSource _audio;
        [SerializeField] AudioClip _shutter;
        [SerializeField] AudioClip _eject;
        [SerializeField] Light _flash;
        [SerializeField] float _range = 9f;
        [SerializeField] float _developSeconds = 20f;
        [SerializeField] float _residueSeconds = 45f;
        [SerializeField] LayerMask _residueMask = ~0;

        public int ShotsLeft { get; private set; } = 8;
        public bool IsBusy { get; private set; }
        public event Action<string, float> PhotoDeveloped;   // residue id, reveal duration

        readonly List<GameObject> _revealed = new List<GameObject>();

        void Start()
        {
            if (ServiceLocator.TryGet<SaveSystem>(out var save) && save.Current != null)
                ShotsLeft = Mathf.Max(0, save.Current.PolaroidFilm);
        }

        public void Shoot()
        {
            if (IsBusy || ShotsLeft <= 0) return;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            IsBusy = true;
            ShotsLeft--;
            Persist();

            if (_flash != null)
            {
                _flash.enabled = true;
                yield return new WaitForSeconds(0.06f);
                _flash.enabled = false;
            }

            if (_audio != null && _shutter != null) _audio.PlayOneShot(_shutter);

            string residue = FindResidue(out GameObject target);

            yield return new WaitForSeconds(0.25f);
            if (_audio != null && _eject != null) _audio.PlayOneShot(_eject);

            yield return new WaitForSeconds(_developSeconds);

            if (!string.IsNullOrEmpty(residue))
            {
                if (target != null)
                {
                    target.SetActive(true);
                    _revealed.Add(target);
                }

                PhotoDeveloped?.Invoke(residue, _residueSeconds);
                StartCoroutine(HideLater(target, _residueSeconds));
            }
            else
            {
                PhotoDeveloped?.Invoke(string.Empty, 0f);
            }

            IsBusy = false;
        }

        IEnumerator HideLater(GameObject target, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (target != null)
            {
                target.SetActive(false);
                _revealed.Remove(target);
            }
        }

        string FindResidue(out GameObject target)
        {
            target = null;
            if (_lens == null) return string.Empty;

            if (Physics.Raycast(_lens.position, _lens.forward, out var hit, _range, _residueMask))
            {
                var marker = hit.collider.GetComponentInParent<ResidueMarker>();
                if (marker != null)
                {
                    target = marker.gameObject;
                    return marker.ResidueId;
                }
            }

            return string.Empty;
        }

        void Persist()
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save)) return;
            if (save.Current == null) save.SetCurrent(new SaveData());
            save.Current.PolaroidFilm = ShotsLeft;
        }
    }

    /// <summary>Hidden 2021 evidence that only a developed photo reveals.</summary>
    public class ResidueMarker : MonoBehaviour
    {
        public string ResidueId = "RES_CHALK_SEAL";
        public string EvidenceId = "";
    }
}
