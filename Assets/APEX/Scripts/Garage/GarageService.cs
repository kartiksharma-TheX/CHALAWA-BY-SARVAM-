using System.Collections.Generic;
using UnityEngine;
using Apex.Vehicles;
using Apex.Progression;
using Apex.Core;

namespace Apex.Garage
{
    /// <summary>
    /// Garage operations: inspect, rotate, paint, wheels, brakes, spoilers, body kits,
    /// underglow, decals and the seven upgrade lines. Owns no UI — screens call into it.
    /// All choices persist to the save via ProgressionService.
    /// </summary>
    public sealed class GarageService
    {
        private readonly ProgressionService _progression;
        public GarageService(ProgressionService progression) => _progression = progression;

        public static readonly (string name, Color color)[] Paints =
        {
            ("Stealth Black", new Color(0.045f, 0.045f, 0.055f)),
            ("Obsidian", new Color(0.02f, 0.02f, 0.03f)),
            ("Midnight Steel", new Color(0.10f, 0.11f, 0.14f)),
            ("Graphite Silver", new Color(0.35f, 0.36f, 0.40f)),
            ("Crimson Fury", new Color(0.55f, 0.03f, 0.04f)),
            ("Solar Gold", new Color(0.75f, 0.55f, 0.10f)),
            ("Apex Red", new Color(0.72f, 0.04f, 0.06f)),
            ("Racing White", new Color(0.92f, 0.92f, 0.90f)),
        };

        public static readonly (string name, Color color)[] RimColors =
        {
            ("Titanium", new Color(0.62f, 0.63f, 0.68f)),
            ("Gunmetal", new Color(0.25f, 0.25f, 0.28f)),
            ("Gold", new Color(0.85f, 0.68f, 0.25f)),
            ("Bronze", new Color(0.55f, 0.38f, 0.20f)),
            ("Satin Black", new Color(0.05f, 0.05f, 0.05f)),
            ("Crimson", new Color(0.65f, 0.08f, 0.08f)),
        };

        public static readonly string[] WheelDesigns = { "Turbine", "Split-Five", "Mesh GT", "Aero Disc", "Forged RS" };
        public static readonly string[] Spoilers = { "Factory", "Ducktail", "GT Wing", "Swan-Neck Wing", "Active Aero" };
        public static readonly string[] BodyKits = { "Factory", "Carbon Aero", "Widebody", "Track Pack" };
        public static readonly string[] Underglows = { "Off", "Red", "Cyan", "Violet", "Ice White", "Lime" };
        public static readonly string[] BrakeCalipers = { "Factory Red", "Yellow", "Cyan", "Black", "Gold" };
        public static readonly string[] Decals = { "None", "Number 7", "Apex Stripe", "Sponsor Array", "Drift King", "World Tour Gold" };

        public IReadOnlyList<ApexVehicleDefinition> OwnedVehicles()
        {
            var owned = new List<ApexVehicleDefinition>();
            foreach (var def in VehicleCatalog.All)
                if (_progression.IsOwned(def.id)) owned.Add(def);
            return owned;
        }

        public void SelectVehicle(string vehicleId)
        {
            if (_progression.IsOwned(vehicleId)) _progression.Profile.selectedVehicleId = vehicleId;
        }

        public string SelectedVehicleId => _progression.Profile.selectedVehicleId;

        public VehicleTune Tune(string vehicleId) => _progression.GetTune(vehicleId);

        public void SetPaint(string vehicleId, int paintIndex)
        {
            var t = _progression.GetTune(vehicleId);
            paintIndex = Mathf.Clamp(paintIndex, 0, Paints.Length - 1);
            t.paintHex = ColorUtility.ToHtmlStringRGB(Paints[paintIndex].color);
        }

        public void SetRimColor(string vehicleId, int rimIndex)
        {
            var t = _progression.GetTune(vehicleId);
            rimIndex = Mathf.Clamp(rimIndex, 0, RimColors.Length - 1);
            t.rimColorHex = ColorUtility.ToHtmlStringRGB(RimColors[rimIndex].color);
        }

        public void SetWheelDesign(string vehicleId, int design) => _progression.GetTune(vehicleId).wheelDesignIndex = Mathf.Clamp(design, 0, WheelDesigns.Length - 1);
        public void SetSpoiler(string vehicleId, int spoiler) => _progression.GetTune(vehicleId).spoilerIndex = Mathf.Clamp(spoiler, 0, Spoilers.Length - 1);
        public void SetBodyKit(string vehicleId, int kit) => _progression.GetTune(vehicleId).bodyKitIndex = Mathf.Clamp(kit, 0, BodyKits.Length - 1);
        public void SetUnderglow(string vehicleId, int glow) => _progression.GetTune(vehicleId).underglowIndex = Mathf.Clamp(glow, 0, Underglows.Length - 1);
        public void SetBrakeCaliper(string vehicleId, int caliper) => _progression.GetTune(vehicleId).brakeCaliperIndex = Mathf.Clamp(caliper, 0, BrakeCalipers.Length - 1);
        public void SetDecal(string vehicleId, int decal) => _progression.GetTune(vehicleId).decalId = Decals[Mathf.Clamp(decal, 0, Decals.Length - 1)];

        public bool TryPurchaseUpgrade(string vehicleId, UpgradeCategory category) =>
            _progression.TryBuyUpgrade(vehicleId, category);

        public VehicleStats PreviewStats(string vehicleId)
        {
            var def = VehicleCatalog.Find(vehicleId);
            return def == null ? default : _progression.TunedStats(def);
        }

        public int PreviewCost(string vehicleId, UpgradeCategory category)
        {
            var t = _progression.GetTune(vehicleId);
            int current = category switch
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
            return UpgradeSystem.CostFor(category, current);
        }
    }
}
