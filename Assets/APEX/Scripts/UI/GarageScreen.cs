using System;
using UnityEngine;
using UnityEngine.UI;
using Apex.Core;
using Apex.Garage;
using Apex.Vehicles;
using Apex.Progression;

namespace Apex.UI
{
    /// <summary>
    /// Premium garage: rotating showcase (3D car is in the menu world behind the overlay),
    /// full stats with upgrade preview arrows, seven upgrade lines and complete
    /// visual customization. Every control is wired to GarageService.
    /// </summary>
    public static class GarageScreen
    {
        public static GameObject Build(UIManager ui, bool pushBack)
        {
            var root = ui.MakePanel("Garage", new Color(0f, 0f, 0f, 0f)); // transparent — 3D car shows through
            var progression = ServiceLocator.TryResolve<ProgressionService>(out var p) ? p : null;
            var garage = ServiceLocator.TryResolve<GarageService>(out var g) ? g : null;
            string carId = progression?.Profile.selectedVehicleId ?? "kestrel-s";
            var def = VehicleCatalog.Find(carId);

            // ---- Left panel: stats ----
            var left = AddSidePanel(ui, root, new Vector2(-640f, 0f), new Vector2(600f, 940f), new Color(0.045f, 0.045f, 0.07f, 0.88f));
            var lpanel = new Panel(left, ui.Font);
            var name = lpanel.AddText("CarName", def?.displayName.ToUpper() ?? "UNKNOWN", 44, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Anchor(lpanel, (RectTransform)name.transform, new Vector2(0.5f, 0.93f), Vector2.zero, new Vector2(560f, 64f));
            var cls = lpanel.AddText("CarClass", $"{def?.vehicleClass}  ·  {def?.originCountry}", 22, TextAnchor.MiddleCenter, new Color(0.8f, 0.2f, 0.16f), FontStyle.Bold);
            Anchor(lpanel, (RectTransform)cls.transform, new Vector2(0.5f, 0.875f), Vector2.zero, new Vector2(560f, 36f));

            // Arrows to cycle cars
            var prev = lpanel.AddButton("PrevCar", "<", new Vector2(-245f, 0.93f * 940f - 470f), new Vector2(70f, 64f), () => CycleCar(ui, -1), null, 40);
            Anchor(lpanel, (RectTransform)prev.transform, new Vector2(0.5f, 0.93f), new Vector2(-248f, 0f), new Vector2(64f, 60f));
            var next = lpanel.AddButton("NextCar", ">", new Vector2(245f, 0f), new Vector2(64f, 60f), () => CycleCar(ui, +1), null, 40);
            Anchor(lpanel, (RectTransform)next.transform, new Vector2(0.5f, 0.93f), new Vector2(248f, 0f), new Vector2(64f, 60f));

            var tuned = progression != null && def != null ? progression.TunedStats(def) : default;
            float y = 0.80f;
            StatBar(lpanel, "TOP SPEED", Mathf.InverseLerp(160f, 340f, tuned.topSpeedKmh), $"{tuned.topSpeedKmh:0} km/h", ref y);
            StatBar(lpanel, "ACCELERATION", tuned.acceleration / 1.35f, tuned.acceleration.ToString("0.00"), ref y);
            StatBar(lpanel, "HANDLING", tuned.handling / 1.3f, tuned.handling.ToString("0.00"), ref y);
            StatBar(lpanel, "BRAKING", tuned.braking / 1.35f, tuned.braking.ToString("0.00"), ref y);
            StatBar(lpanel, "GRIP", tuned.grip / 1.3f, tuned.grip.ToString("0.00"), ref y);
            StatBar(lpanel, "NITRO POWER", tuned.nitroPower / 1.4f, tuned.nitroPower.ToString("0.00"), ref y);
            float tuneRating = UpgradeSystem.TuneRating(tuned);
            var tuneTxt = lpanel.AddText("TuneRating", $"TUNE RATING  {tuneRating:0}", 34, TextAnchor.MiddleCenter, new Color(0.95f, 0.55f, 0.15f), FontStyle.Bold);
            Anchor(lpanel, (RectTransform)tuneTxt.transform, new Vector2(0.5f, y - 0.02f), Vector2.zero, new Vector2(540f, 48f));

            if (progression != null && def != null && !progression.IsOwned(def.id))
            {
                string lockTxt = progression.MeetsUnlockRequirement(def)
                    ? $"PURCHASE — {def.purchaseCredits:N0} CR"
                    : $"UNLOCKS AT LEVEL {def.unlockLevel}";
                var buy = lpanel.AddButton("BuyCar", lockTxt, new Vector2(0f, -390f), new Vector2(460f, 74f),
                    () => { if (progression.TryPurchase(def)) { ui.ClearBackStack(); ui.ShowScreen(Build(ui, pushBack)); } },
                    new Color(0.55f, 0.35f, 0.05f), 26);
                Anchor(lpanel, (RectTransform)buy.transform, new Vector2(0.5f, 0.07f), Vector2.zero, new Vector2(460f, 74f));
            }

            // ---- Right panel: customization + upgrades ----
            var right = AddSidePanel(ui, root, new Vector2(640f, 0f), new Vector2(600f, 940f), new Color(0.045f, 0.045f, 0.07f, 0.88f));
            var rpanel = new Panel(right, ui.Font);
            var rtitle = rpanel.AddText("GarageTitle", "GARAGE", 40, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Anchor(rpanel, (RectTransform)rtitle.transform, new Vector2(0.5f, 0.945f), Vector2.zero, new Vector2(560f, 56f));

            var tune = garage?.Tune(carId);
            if (tune != null)
            {
                ColorHexRow(rpanel, "PAINT", GarageService.Paints, tune.paintHex,
                    idx => { garage.SetPaint(carId, idx); RefreshShowcase(); }, new Vector2(0f, 370f));
                ColorHexRow(rpanel, "RIMS", GarageService.RimColors, tune.rimColorHex,
                    idx => { garage.SetRimColor(carId, idx); RefreshShowcase(); }, new Vector2(0f, 265f));
                CycleRow(rpanel, "WHEELS", GarageService.WheelDesigns, tune.wheelDesignIndex,
                    i => { garage.SetWheelDesign(carId, i); RefreshShowcase(); }, new Vector2(0f, 170f));
                CycleRow(rpanel, "SPOILER", GarageService.Spoilers, tune.spoilerIndex,
                    i => { garage.SetSpoiler(carId, i); RefreshShowcase(); }, new Vector2(0f, 100f));
                CycleRow(rpanel, "BODY KIT", GarageService.BodyKits, tune.bodyKitIndex,
                    i => { garage.SetBodyKit(carId, i); RefreshShowcase(); }, new Vector2(0f, 30f));
                CycleRow(rpanel, "UNDERGLOW", GarageService.Underglows, tune.underglowIndex,
                    i => { garage.SetUnderglow(carId, i); RefreshShowcase(); }, new Vector2(0f, -40f));
                CycleRow(rpanel, "CALIPERS", GarageService.BrakeCalipers, tune.brakeCaliperIndex,
                    i => { garage.SetBrakeCaliper(carId, i); RefreshShowcase(); }, new Vector2(0f, -110f));
                CycleRow(rpanel, "DECAL", GarageService.Decals, IndexOfDecal(tune.decalId),
                    i => { garage.SetDecal(carId, i); RefreshShowcase(); }, new Vector2(0f, -180f));
            }

            // Upgrades
            var upTitle = rpanel.AddText("UpTitle", "PERFORMANCE UPGRADES", 24, TextAnchor.MiddleCenter, new Color(0.9f, 0.3f, 0.2f), FontStyle.Bold);
            Anchor(rpanel, (RectTransform)upTitle.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, -268f), new Vector2(560f, 34f));
            float uy = -315f;
            UpgradeRow(ui, rpanel, garage, carId, "ENGINE", UpgradeCategory.Engine, ref uy);
            UpgradeRow(ui, rpanel, garage, carId, "TURBO", UpgradeCategory.Turbo, ref uy);
            UpgradeRow(ui, rpanel, garage, carId, "GEARBOX", UpgradeCategory.Transmission, ref uy);
            UpgradeRow(ui, rpanel, garage, carId, "TYRES", UpgradeCategory.Tyres, ref uy);
            UpgradeRow(ui, rpanel, garage, carId, "SUSPENSION", UpgradeCategory.Suspension, ref uy);
            UpgradeRow(ui, rpanel, garage, carId, "BRAKES", UpgradeCategory.Brakes, ref uy);
            UpgradeRow(ui, rpanel, garage, carId, "NITRO", UpgradeCategory.Nitro, ref uy);

            var bpanel = new Panel(root.GameObject, ui.Font);
            var backBtn = bpanel.AddButton("Back", "SAVE & BACK", Vector2.zero, new Vector2(400f, 74f), () =>
            {
                if (ServiceLocator.TryResolve<GaragePersistence>(out var gp)) gp.Save();
                ui.GoBack();
            }, new Color(0.72f, 0.08f, 0.08f), 28);
            Anchor(bpanel, (RectTransform)backBtn.transform, new Vector2(0.5f, 0.085f), Vector2.zero, new Vector2(400f, 74f));

            return root.GameObject;
        }

        private static GameObject AddSidePanel(UIManager ui, Panel root, Vector2 anchoredPos, Vector2 size, Color color)
        {
            var go = new GameObject("SidePanel", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(root.GameObject.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static void StatBar(Panel panel, string label, float normalized, string valueText, ref float y)
        {
            var t = panel.AddText("L_" + label, label, 20, TextAnchor.MiddleLeft, new Color(0.75f, 0.75f, 0.82f));
            Anchor(panel, (RectTransform)t.transform, new Vector2(0.06f, y), Vector2.zero, new Vector2(300f, 30f));
            var v = panel.AddText("V_" + label, valueText, 20, TextAnchor.MiddleRight, new Color(0.95f, 0.95f, 1f));
            Anchor(panel, (RectTransform)v.transform, new Vector2(0.94f, y), Vector2.zero, new Vector2(200f, 30f));
            var slider = panel.AddSlider("B_" + label, Vector2.zero, new Vector2(520f, 22f), Mathf.Clamp01(normalized), null);
            slider.interactable = false;
            var sr = (RectTransform)slider.transform;
            sr.anchorMin = new Vector2(0.5f, y - 0.032f); sr.anchorMax = new Vector2(0.5f, y - 0.032f);
            sr.pivot = new Vector2(0.5f, 0.5f);
            sr.sizeDelta = new Vector2(520f, 22f);
            y -= 0.078f;
        }

        private static void ColorHexRow(Panel panel, string label, (string name, Color color)[] options, string currentHex, Action<int> onPick, Vector2 pos)
        {
            var t = panel.AddText("L_" + label, label, 18, TextAnchor.MiddleLeft, new Color(0.75f, 0.75f, 0.82f));
            Anchor(panel, (RectTransform)t.transform, new Vector2(0.5f, 0.5f), pos + new Vector2(0f, 26f), new Vector2(520f, 26f));
            float startX = -((options.Length - 1) * 46f) / 2f;
            for (int i = 0; i < options.Length; i++)
            {
                int idx = i;
                bool selected = string.Equals(options[i].color.ToHexRGB(), currentHex, StringComparison.OrdinalIgnoreCase);
                var swatch = panel.AddButton($"{label}_{i}", "", pos + new Vector2(startX + i * 46f, -6f),
                    new Vector2(40f, 40f), () => onPick(idx), options[i].color, 10);
                if (selected)
                {
                    var ol = swatch.gameObject.AddComponent<Outline>();
                    ol.effectColor = Color.white;
                    ol.effectDistance = new Vector2(3f, 3f);
                }
            }
        }

        private static void CycleRow(Panel panel, string label, string[] options, int index, Action<int> onCycle, Vector2 pos)
        {
            var t = panel.AddText("L_" + label, label, 18, TextAnchor.MiddleLeft, new Color(0.75f, 0.75f, 0.82f));
            Anchor(panel, (RectTransform)t.transform, new Vector2(0.5f, 0.5f), pos + new Vector2(-190f, 0f), new Vector2(160f, 30f));
            string current = index >= 0 && index < options.Length ? options[index] : options[0];
            var btn = panel.AddButton("C_" + label, current, pos + new Vector2(120f, 0f), new Vector2(300f, 46f),
                () => onCycle((index + 1) % options.Length), new Color(0.10f, 0.10f, 0.15f), 20);
        }

        private static void UpgradeRow(UIManager ui, Panel panel, GarageService garage, string carId,
            string label, UpgradeCategory category, ref float y)
        {
            var tune = garage.Tune(carId);
            int level = CategoryLevel(tune, category);
            int cost = garage.PreviewCost(carId, category);
            string pips = new string('●', level) + new string('○', UpgradeSystem.MaxLevel - level);

            var t = panel.AddText("U_" + label, $"{label,-10}  {pips}", 19, TextAnchor.MiddleLeft, new Color(0.85f, 0.85f, 0.9f));
            Anchor(panel, (RectTransform)t.transform, new Vector2(0.5f, 0.5f), new Vector2(-95f, y), new Vector2(300f, 34f));
            string costText = cost < 0 ? "MAX" : $"{cost:N0}";
            var btn = panel.AddButton("UB_" + label, costText, new Vector2(170f, y), new Vector2(150f, 40f),
                () =>
                {
                    if (garage.TryPurchaseUpgrade(carId, category))
                    {
                        ServiceLocator.TryResolve<GaragePersistence>(out var gp);
                        gp?.Save();
                        // Rebuild to reflect new levels and stats.
                        ui.ClearBackStack();
                        ui.ShowScreen(Build(ui, true));
                    }
                },
                cost < 0 ? new Color(0.15f, 0.15f, 0.15f) : new Color(0.14f, 0.30f, 0.10f), 18);
            y -= 44f;
        }

        private static int CategoryLevel(VehicleTune t, UpgradeCategory c) => c switch
        {
            UpgradeCategory.Engine => t.engine,
            UpgradeCategory.Turbo => t.turbo,
            UpgradeCategory.Transmission => t.transmission,
            UpgradeCategory.Tyres => t.tyres,
            UpgradeCategory.Suspension => t.suspension,
            UpgradeCategory.Brakes => t.brakes,
            UpgradeCategory.Nitro => t.nitro,
            _ => 0
        };

        private static int IndexOfDecal(string decalId)
        {
            for (int i = 0; i < GarageService.Decals.Length; i++)
                if (GarageService.Decals[i].Equals(decalId, StringComparison.OrdinalIgnoreCase)) return i;
            return 0;
        }

        private static void Anchor(Panel panel, RectTransform child, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            child.anchorMin = anchor; child.anchorMax = anchor;
            child.pivot = anchor;
            child.anchoredPosition = offset;
            child.sizeDelta = size;
        }

        private static void RefreshShowcase()
        {
            ServiceLocator.TryResolve<ShowcasePresenter>(out var presenter);
            presenter?.Refresh();
        }

        private static void CycleCar(UIManager ui, int direction)
        {
            var progression = ServiceLocator.TryResolve<ProgressionService>(out var p) ? p : null;
            var garage = ServiceLocator.TryResolve<GarageService>(out var g) ? g : null;
            if (progression == null || garage == null) return;
            var owned = new System.Collections.Generic.List<string>(progression.Profile.ownedVehicleIds);
            if (owned.Count == 0) return;
            int idx = owned.IndexOf(progression.Profile.selectedVehicleId);
            idx = (idx + direction + owned.Count) % owned.Count;
            progression.Profile.selectedVehicleId = owned[idx];
            RefreshShowcase();
            ui.ClearBackStack();
            ui.ShowScreen(Build(ui, true));
        }
    }

    /// <summary>Persistence hook so screens can flush the save without assembly refs to SaveSystem.</summary>
    public sealed class GaragePersistence
    {
        private readonly Action _save;
        public GaragePersistence(Action save) => _save = save;
        public void Save() => _save?.Invoke();
    }

    /// <summary>Implemented by the menu scene bootstrap to rebuild the 3D showcase car.</summary>
    public sealed class ShowcasePresenter
    {
        public Action RefreshAction;
        public void Refresh() => RefreshAction?.Invoke();
    }

    internal static class ColorExt
    {
        public static string ToHexRGB(this Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
