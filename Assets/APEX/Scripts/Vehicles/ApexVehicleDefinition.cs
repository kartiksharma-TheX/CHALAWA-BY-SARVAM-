using System;
using System.Collections.Generic;
using UnityEngine;
using Apex.Core;

namespace Apex.Vehicles
{
    /// <summary>
    /// One playable vehicle. Original name, original styling parameters; models are
    /// generated procedurally by ApexMeshFactory (see TECHNICAL_ARCHITECTURE).
    /// </summary>
    [Serializable]
    public class ApexVehicleDefinition
    {
        public string id;
        public string displayName;
        public VehicleClass vehicleClass;
        public string originCountry;
        public int unlockLevel;          // player level required, 0 = starter
        public int purchaseCredits;      // 0 = owned by default
        public int basePriceHint;        // collection value display
        public VehicleStats baseStats;
        public BodyDesign body;          // procedural model parameters
        public string engineProfile;     // audio profile key
        public string description;
        /// <summary>Resources path of an imported mesh (e.g. "Models/ImportedCars/bluehour/bluehour"), or null for the procedural factory.</summary>
        public string importedModelPath;

        [Serializable]
        public struct BodyDesign
        {
            public float lengthM;      // 4.2 .. 5.2
            public float widthM;       // 1.8 .. 2.15
            public float heightM;      // 1.05 .. 1.35
            public float wedge;        // 0..1 front taper aggressiveness
            public float haunch;       // 0..1 rear fender flare
            public float wingHeight;   // metres above roofline, 0 = integrated ducktail
            public float wingSpan;
            public Color paint;        // deep metallic black family per creative direction
            public bool electric;      // affects exhaust (hidden) and audio profile
        }
    }

    /// <summary>
    /// Runtime catalogue of every vehicle in the game. Single source of truth used by
    /// garage, AI, save system and tests. An editor tool can bake these into
    /// ScriptableObjects later; the game runs correctly without the bake.
    /// </summary>
    public static class VehicleCatalog
    {
        private static List<ApexVehicleDefinition> _all;
        public static IReadOnlyList<ApexVehicleDefinition> All => _all ??= Build();

        public static ApexVehicleDefinition Find(string id)
        {
            foreach (var v in All) if (v.id == id) return v;
            return null;
        }

        private static ApexVehicleDefinition V(
            string id, string name, VehicleClass cls, string country,
            int unlock, int price, VehicleStats stats,
            float len, float wid, float hgt, float wedge, float haunch, float wingH, float wingSpan,
            Color paint, bool electric, string engine, string desc)
        {
            return new ApexVehicleDefinition
            {
                id = id,
                displayName = name,
                vehicleClass = cls,
                originCountry = country,
                unlockLevel = unlock,
                purchaseCredits = price,
                basePriceHint = price,
                baseStats = stats,
                body = new ApexVehicleDefinition.BodyDesign
                {
                    lengthM = len, widthM = wid, heightM = hgt,
                    wedge = wedge, haunch = haunch, wingHeight = wingH, wingSpan = wingSpan,
                    paint = paint, electric = electric
                },
                engineProfile = engine,
                description = desc
            };
        }

        private static Color Black(float v = 0.045f) => new Color(v, v, v * 1.15f, 1f);

        private static List<ApexVehicleDefinition> Build()
        {
            var list = new List<ApexVehicleDefinition>();

            // ---- Starters (owned from the beginning) ----
            var conceptOne = V("apex-concept-one", "APEX Concept One", VehicleClass.ExtremeConcept, "Germany", 0, 0,
                S(330, .95f, .78f, .77f, .72f, .55f, .90f, 1240, 520),
                4.36f, 2.54f, 1.15f, .80f, .60f, .30f, 1.7f, new Color(0.62f, 0.02f, 0.0f), false, "concept",
                "The concept car that started the APEX programme. Mid-engined, sculpted aluminium over carbon — the only production-shaped legend in the tour.");
            conceptOne.importedModelPath = "Models/CarConcept/CarConcept";
            list.Add(conceptOne);

            // ---- CC0 imports (Zuujis CC0 racing pack; licence-clean, fictional, repaintable) ----
            var broadside = V("broadside-b", "Broadside Muscle", VehicleClass.TunedPerformance, "USA", 2, 9000,
                S(218, .66f, .64f, .62f, .58f, .60f, .62f, 1680, 320),
                6.62f, 2.55f, 1.26f, .55f, .38f, .0f, .8f, new Color(0.94f, 0.72f, 0.04f), false, "v8-muscle",
                "Big-block American muscle. Broad shoulders, long bonnet and torque everywhere. (CC0 mesh: Broadside)");
            broadside.importedModelPath = "Models/ImportedCars/broadside/broadside";
            list.Add(broadside);

            var longnote = V("longnote-gt", "Longnote GT", VehicleClass.Supercar, "Italy", 10, 95000,
                S(278, .82f, .74f, .76f, .70f, .52f, .74f, 1540, 445),
                6.16f, 2.62f, 1.11f, .66f, .48f, .20f, 1.5f, new Color(0.08f, 0.28f, 0.55f), false, "v12-hybrid",
                "Twelve-cylinder grand tourer with a front-mid heart. (CC0 mesh: Longnote)");
            longnote.importedModelPath = "Models/ImportedCars/longnote/longnote";
            list.Add(longnote);

            var bluehour = V("bluehour-s", "Bluehour S", VehicleClass.Hypercar, "France", 14, 150000,
                S(300, .90f, .80f, .80f, .76f, .52f, .82f, 1480, 520),
                6.22f, 2.70f, 1.03f, .72f, .52f, .24f, 1.6f, new Color(0.06f, 0.72f, 0.70f), false, "v8-biturbo",
                "Hybrid hypercar in teal — surface tension and downforce. (CC0 mesh: Bluehour)");
            bluehour.importedModelPath = "Models/ImportedCars/bluehour/bluehour";
            list.Add(bluehour);

            var windshift = V("windshift-rs", "Windshift RS", VehicleClass.TrackWeapon, "Japan", 12, 110000,
                S(265, .84f, .78f, .84f, .78f, .50f, .78f, 1420, 480),
                6.28f, 2.68f, 1.20f, .68f, .55f, .45f, 1.4f, new Color(0.10f, 0.72f, 0.18f), false, "race-v6",
                "AWD time-attack weapon with a high wing. Planted through sweepers. (CC0 mesh: Windshift)");
            windshift.importedModelPath = "Models/ImportedCars/windshift/windshift";
            list.Add(windshift);

            var quickstep = V("quickstep-c", "Quickstep Coupe", VehicleClass.StreetSport, "UK", 1, 22000,
                S(205, .55f, .58f, .58f, .56f, .45f, .52f, 1450, 235),
                5.79f, 2.42f, 1.13f, .48f, .32f, .0f, .0f, new Color(0.85f, 0.34f, 0.08f), false, "v6",
                "Light, compact, eager. The weekend toy that teaches throttle discipline. (CC0 mesh: Quickstep)");
            quickstep.importedModelPath = "Models/ImportedCars/quickstep/quickstep";
            list.Add(quickstep);

            var skipjack = V("skipjack-d", "Skipjack Hatch", VehicleClass.StreetSport, "Japan", 0, 12000,
                S(190, .50f, .52f, .52f, .50f, .55f, .48f, 1380, 200),
                5.91f, 2.37f, 1.33f, .42f, .28f, .0f, .0f, new Color(0.92f, 0.92f, 0.90f), false, "i4-turbo",
                "Front-drive pocket rocket. Five doors, five-speed, zero excuses. (CC0 mesh: Skipjack)");
            skipjack.importedModelPath = "Models/ImportedCars/skipjack/skipjack";
            list.Add(skipjack);

            // ---- CC0 import (JaronKBragg7337 / Spectral GT RS; licence-clean, fictional) ----
            var spectral = V("spectral-gt-rs", "Spectral GT RS", VehicleClass.Supercar, "UK", 9, 88000,
                S(276, .82f, .76f, .79f, .75f, .50f, .78f, 1495, 415),
                5.21f, 2.53f, 1.68f, .72f, .50f, .22f, 1.6f, new Color(0.05f, 0.10f, 0.44f), false, "v8-biturbo",
                "Hand-sculpted British clearcoat berlinetta. Carbon tub, machined chrome, ice-blue cockpit glow. (CC0 mesh: Spectral GT RS)");
            spectral.importedModelPath = "Models/ImportedCars/spectral_gt_rs/spectral_gt_rs";
            list.Add(spectral);

            list.Add(V("kestrel-s", "Kestrel S", VehicleClass.StreetSport, "Japan", 0, 0,
                S(218, .58f, .62f, .60f, .60f, .45f, .55f, 1380, 260),
                4.35f, 1.84f, 1.28f, .50f, .35f, .0f, .0f, Black(.05f), false, "i4-turbo",
                "The car every APEX champion starts with. Balanced, honest, quick enough to learn the limit."));

            list.Add(V("corsa-veloce", "Corsa Veloce", VehicleClass.StreetSport, "Italy", 0, 0,
                S(224, .60f, .58f, .58f, .57f, .50f, .55f, 1420, 262),
                4.42f, 1.86f, 1.27f, .55f, .38f, .0f, .0f, Black(.06f), false, "v6",
                "Naturally aspirated Italian theatre — thin and eager with a exhaust note you feel in your chest."));

            list.Add(V("halcyon-es", "Halcyon E-S", VehicleClass.ElectricPerformance, "USA", 2, 28000,
                S(232, .72f, .60f, .62f, .58f, .30f, .70f, 1950, 250),
                4.55f, 1.92f, 1.26f, .62f, .42f, .0f, .0f, Black(.04f), true, "electric",
                "Silent violence. Instant torque, one gear, and a cabin lit like a server room."));

            // ---- Tuned performance ----
            list.Add(V("ronin-gt500", "Ronin GT500", VehicleClass.TunedPerformance, "Japan", 4, 42000,
                S(238, .68f, .66f, .63f, .63f, .62f, .62f, 1520, 305),
                4.48f, 1.86f, 1.25f, .58f, .45f, .22f, 1.5f, Black(.05f), false, "i6-twin",
                "Straight-six, wide tyres, zero apologies. Built for touge passes and apex clipping."));

            list.Add(V("mistral-r", "Mistral R", VehicleClass.TunedPerformance, "France", 5, 48000,
                S(244, .66f, .70f, .64f, .66f, .58f, .60f, 1460, 315),
                4.40f, 1.83f, 1.24f, .52f, .36f, .14f, 1.4f, Black(.05f), false, "i4-turbo",
                "Small, light, rear-biased. The driver's choice for technical circuits."));

            // ---- Supercars ----
            list.Add(V("sereno-lp640", "Sereno LP640", VehicleClass.Supercar, "Italy", 7, 85000,
                S(258, .76f, .70f, .70f, .66f, .48f, .68f, 1570, 350),
                4.55f, 1.95f, 1.18f, .66f, .50f, .20f, 1.55f, Black(.045f), false, "v10",
                "V10 heart, mid-engined balance, an apex predator in every sense that matters."));

            list.Add(V("aurelius-gt", "Aurelius GT", VehicleClass.Supercar, "Germany", 8, 92000,
                S(262, .75f, .73f, .72f, .68f, .44f, .66f, 1610, 348),
                4.60f, 1.93f, 1.22f, .60f, .44f, .26f, 1.6f, Black(.05f), false, "v8-biturbo",
                "Grand tourer bred on the Nordschleife. Calm at 280, feral at 300."));

            list.Add(V("solstice-s8", "Solstice S8", VehicleClass.Supercar, "United Kingdom", 9, 98000,
                S(268, .78f, .71f, .71f, .67f, .40f, .67f, 1590, 360),
                4.58f, 1.94f, 1.19f, .63f, .46f, .28f, 1.7f, Black(.04f), false, "v8-supercharged",
                "British menace with a supercharged V8 and a tail that never fully settles."));

            // ---- Hypercars (deep metallic black flagship direction) ----
            list.Add(V("kaizen-blackwing", "Kaizen Blackwing", VehicleClass.Hypercar, "Japan", 12, 220000,
                S(286, .84f, .78f, .75f, .72f, .55f, .82f, 1740, 395),
                4.75f, 2.02f, 1.12f, .74f, .62f, .34f, 1.9f, Black(.035f), false, "v12-hybrid",
                "The reference hypercar. Deep metallic black over aero carbon. The reason this game exists."));

            list.Add(V("vantablack-one", "Vantablack One", VehicleClass.Hypercar, "Monaco", 14, 265000,
                S(292, .86f, .76f, .74f, .70f, .50f, .84f, 1680, 410),
                4.80f, 2.05f, 1.10f, .76f, .65f, .36f, 2.0f, Black(.028f), false, "v12-hybrid",
                "Monaco engineering, Singapore money, 1,100 horsepower of absolute discretion."));

            list.Add(V("ironclad-gt1000", "Ironclad GT-1000", VehicleClass.Hypercar, "Germany", 16, 240000,
                S(289, .83f, .80f, .77f, .73f, .42f, .80f, 1760, 400),
                4.78f, 2.04f, 1.13f, .70f, .58f, .30f, 1.85f, Black(.04f), false, "w16-hybrid",
                "Four turbos, all-wheel drive, and the fastest Nürburgring lap ever timed."));

            list.Add(V("aurora-x", "Aurora X", VehicleClass.Hypercar, "USA", 18, 275000,
                S(298, .88f, .77f, .73f, .71f, .48f, .88f, 1700, 420),
                4.85f, 2.08f, 1.11f, .78f, .60f, .38f, 2.1f, Black(.03f), false, "v8-hybrid",
                "American excess perfected. Quarter-mile royalty, drag strip certified."));

            // ---- Electric performance ----
            list.Add(V("ion-phantom", "Ion Phantom", VehicleClass.ElectricPerformance, "Germany", 10, 150000,
                S(272, .82f, .75f, .72f, .69f, .30f, .78f, 2100, 355),
                4.70f, 2.00f, 1.15f, .66f, .52f, .18f, 1.6f, Black(.038f), true, "electric",
                "Three motors, torque vectoring, and a soundtrack of pure electron fury."));

            list.Add(V("tempest-eqs", "Tempest e-GT", VehicleClass.ElectricPerformance, "South Korea", 11, 130000,
                S(266, .80f, .76f, .73f, .70f, .28f, .75f, 2050, 348),
                4.68f, 1.98f, 1.14f, .64f, .48f, .16f, 1.5f, Black(.05f), true, "electric",
                "Battery-electric grand touring. Quiet lap records, loud carbon-fibre everything."));

            // ---- Track weapons ----
            list.Add(V("apx-gt3-evo", "APX GT3 Evo", VehicleClass.TrackWeapon, "United Kingdom", 13, 190000,
                S(282, .79f, .84f, .86f, .80f, .46f, .70f, 1350, 425),
                4.70f, 2.00f, 1.08f, .60f, .55f, .42f, 1.95f, Black(.045f), false, "race-v8",
                "Full aero package, slick tyres, ABS off. The fastest thing you can legally race."));

            list.Add(V("meridian-gt4", "Meridian GT4", VehicleClass.TrackWeapon, "France", 9, 120000,
                S(260, .72f, .82f, .80f, .76f, .50f, .62f, 1380, 375),
                4.55f, 1.94f, 1.12f, .55f, .42f, .30f, 1.7f, Black(.05f), false, "race-v6",
                "GT4 paddock special. Downforce first, lap time second, dignity never."));

            // ---- Extreme concepts ----
            list.Add(V("halcyon-wraith", "Halcyon Wraith", VehicleClass.ExtremeConcept, "Switzerland", 20, 480000,
                S(310, .92f, .80f, .74f, .74f, .52f, .92f, 1650, 460),
                4.95f, 2.15f, 1.05f, .82f, .70f, .44f, 2.2f, Black(.025f), true, "concept",
                "A rolling aerodynamic statement. 300+ kph with ten centimetres of ground clearance."));

            list.Add(V("projekt-zenith", "Projekt Zenith", VehicleClass.ExtremeConcept, "United Kingdom", 22, 520000,
                S(318, .94f, .79f, .72f, .73f, .48f, .95f, 1580, 480),
                5.00f, 2.15f, 1.02f, .84f, .72f, .46f, 2.3f, Black(.02f), true, "concept",
                "No mirrors, no roof rails, no compromises. The final word in track-legal excess."));

            // ---- Classic performance ----
            list.Add(V("falke-935-tribute", "Falke 935 Tribute", VehicleClass.ClassicPerformance, "Germany", 6, 70000,
                S(242, .64f, .68f, .66f, .61f, .72f, .55f, 1310, 330),
                4.40f, 1.85f, 1.15f, .55f, .40f, .24f, 1.5f, Black(.05f), false, "flat6-turbo",
                "Seventies Group 5 silhouette, whale tail, and two hundred square metres of lair."));

            list.Add(V("stratos-hredux", "Stratos H-Redux", VehicleClass.ClassicPerformance, "Italy", 7, 75000,
                S(236, .62f, .74f, .64f, .68f, .78f, .55f, 1330, 320),
                4.20f, 1.80f, 1.10f, .58f, .38f, .10f, 1.2f, Black(.055f), false, "v6-mid",
                "Wedge nose, rally pedigree, mid-mounted six. The original apex predator."));

            // ---- More supercars / specials for roster depth ----
            list.Add(V("ninox-s1", "Ninox S1", VehicleClass.Supercar, "Japan", 10, 110000,
                S(264, .77f, .78f, .74f, .72f, .60f, .66f, 1450, 370),
                4.50f, 1.92f, 1.16f, .62f, .44f, .22f, 1.6f, Black(.045f), false, "v8-hybrid",
                "Hybrid-assisted V8 with super handling all-wheel drive. Precision instrument."));

            list.Add(V("dorian-v12", "Dorian V12", VehicleClass.Supercar, "Italy", 12, 135000,
                S(270, .79f, .74f, .76f, .69f, .42f, .68f, 1620, 365),
                4.65f, 1.96f, 1.18f, .65f, .47f, .24f, 1.65f, Black(.05f), false, "v12",
                "Twelve cylinders, rear drive, and a soundtrack recorded in Maranello-adjacent acoustic harmony."));

            list.Add(V("siluro-rs", "Siluro RS", VehicleClass.TunedPerformance, "Sweden", 5, 52000,
                S(240, .67f, .69f, .65f, .64f, .64f, .60f, 1440, 310),
                4.45f, 1.85f, 1.23f, .52f, .38f, .18f, 1.45f, Black(.06f), false, "i6-turbo",
                "Scandinavian safari-spec AWD rocket. Gravel, snow, or tarmac — it does not care."));

            list.Add(V("corvid-z06", "Corvid Z06", VehicleClass.Supercar, "USA", 8, 95000,
                S(263, .78f, .72f, .73f, .70f, .55f, .68f, 1580, 355),
                4.62f, 1.95f, 1.17f, .60f, .45f, .28f, 1.7f, Black(.04f), false, "v8-na",
                "Naturally aspirated small-block, 8,600 rpm, exhaust headers that glow in fourth gear."));

            list.Add(V("valkyrie-am", "Valkyrie AM", VehicleClass.Hypercar, "United Kingdom", 17, 320000,
                S(295, .87f, .81f, .76f, .75f, .44f, .85f, 1330, 440),
                4.75f, 2.00f, 1.05f, .72f, .56f, .30f, 1.8f, Black(.03f), false, "v12-hybrid",
                "Cosworth-derived hybrid V12 in a carbon monocoque. F1 for the road."));

            list.Add(V("onyx-gte", "Onyx GTE", VehicleClass.ClassicPerformance, "USA", 4, 38000,
                S(228, .60f, .63f, .58f, .59f, .58f, .52f, 1660, 250),
                4.50f, 1.88f, 1.30f, .55f, .36f, .20f, 1.5f, Black(.05f), false, "v8-muscle",
                "Late-sixties fastback. Big block torque, drum-brake attitude, modern safety kit."));

            list.Add(V("kestrel-r", "Kestrel R", VehicleClass.StreetSport, "Japan", 3, 26000,
                S(222, .61f, .61f, .59f, .58f, .55f, .52f, 1400, 255),
                4.36f, 1.84f, 1.27f, .50f, .35f, .12f, 1.3f, Black(.055f), false, "i4-turbo",
                "The track-pack Kestrel S. Stiffer springs, bigger sway bars, real menace."));

            list.Add(V("sereno-stradale", "Sereno Stradale", VehicleClass.Supercar, "Italy", 11, 145000,
                S(269, .80f, .73f, .74f, .68f, .46f, .70f, 1560, 375),
                4.58f, 1.95f, 1.19f, .64f, .48f, .26f, 1.7f, Black(.045f), false, "v10",
                "The road-going track weapon. Same engine, slightly fewer bolts removed."));

            list.Add(V("ironclad-s", "Ironclad S", VehicleClass.Hypercar, "Germany", 19, 350000,
                S(300, .89f, .82f, .78f, .75f, .40f, .90f, 1770, 430),
                4.82f, 2.06f, 1.12f, .71f, .60f, .32f, 1.9f, Black(.03f), false, "w16-hybrid",
                "The 1,600-horsepower flagship. Physics-defying launches, Nürburgring royalty."));

            list.Add(V("tempest-v", "Tempest V", VehicleClass.ElectricPerformance, "South Korea", 8, 90000,
                S(255, .74f, .70f, .66f, .66f, .26f, .68f, 1900, 305),
                4.60f, 1.94f, 1.20f, .60f, .45f, .12f, 1.3f, Black(.05f), true, "electric",
                "Electric entry-point. Instant 400 kW and a cabin quieter than the competition’s pit radio."));

            list.Add(V("mistral-trophy", "Mistral Trophy", VehicleClass.TrackWeapon, "France", 15, 165000,
                S(275, .74f, .85f, .84f, .79f, .55f, .64f, 1290, 410),
                4.50f, 1.92f, 1.10f, .57f, .43f, .34f, 1.8f, Black(.04f), false, "race-i4",
                "One-make cup racer. Spec tyres, spec ECU, zero excuses for a missed apex."));

            // 30 vehicles total. The remaining 10 are reserved for post-launch content drops.
            return list;
        }

        private static VehicleStats S(float top, float accel, float handling, float braking, float grip,
            float drift, float nitro, float weight, float ptw)
        {
            return new VehicleStats
            {
                topSpeedKmh = top,
                acceleration = accel,
                handling = handling,
                braking = braking,
                grip = grip,
                driftFactor = drift,
                nitroPower = nitro,
                weightKg = weight,
                powerToWeight = ptw
            };
        }
    }
}
