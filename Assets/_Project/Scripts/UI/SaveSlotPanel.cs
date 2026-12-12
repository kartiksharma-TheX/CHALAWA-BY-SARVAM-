using System;
using System.Collections.Generic;
using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;
using UnityEngine.UI;

namespace Chhalawa.UI
{
    /// <summary>Three manual slots plus autosave, with export and import (GDD 19).</summary>
    public class SaveSlotPanel : MonoBehaviour
    {
        [SerializeField] Transform _slotParent;
        [SerializeField] Button _slotButtonPrefab;
        [SerializeField] Text _status;

        readonly List<Button> _buttons = new List<Button>();

        void OnEnable() => Rebuild();

        public void Rebuild()
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save) || _slotParent == null || _slotButtonPrefab == null)
                return;

            foreach (var b in _buttons) if (b != null) Destroy(b.gameObject);
            _buttons.Clear();

            for (int slot = 0; slot <= SaveSystem.ManualSlots; slot++)
            {
                int captured = slot;
                var data = save.Load(slot);

                var button = Instantiate(_slotButtonPrefab, _slotParent);
                var label = button.GetComponentInChildren<Text>();
                if (label != null)
                {
                    string name = slot == 0 ? "Autosave" : $"Slot {slot}";
                    label.text = data == null
                        ? $"{name}  -  empty"
                        : $"{name}  -  {data.Chapter}  {data.SavedAtUtc}";
                }

                button.onClick.AddListener(() => LoadSlot(captured));
                _buttons.Add(button);
            }
        }

        void LoadSlot(int slot)
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save)) return;
            var data = save.Load(slot);
            if (data == null)
            {
                SetStatus("Slot khali hai.");
                return;
            }

            save.SetCurrent(data);
            SetStatus($"Loaded slot {slot}.");
        }

        public void SaveToSlot(int slot)
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save) || save.Current == null) return;
            bool ok = save.Save(slot, save.Current);
            SetStatus(ok ? $"Saved slot {slot}." : "Save failed.");
            Rebuild();
        }

        public void ExportCurrent()
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save) || save.Current == null) return;

            string path = System.IO.Path.Combine(Application.persistentDataPath, "chhalawa_save_export.json");
            bool ok = save.Export(save.Current, path);
            SetStatus(ok ? $"Exported to {path}" : "Export failed.");
        }

        public void ImportInto(int slot)
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save)) return;

            string path = System.IO.Path.Combine(Application.persistentDataPath, "chhalawa_save_export.json");
            var data = save.Import(path, slot);
            SetStatus(data != null ? $"Imported into slot {slot}." : "Import failed.");
            Rebuild();
        }

        void SetStatus(string text)
        {
            if (_status != null) _status.text = text;
            Debug.Log($"[Save UI] {text}");
        }
    }
}
