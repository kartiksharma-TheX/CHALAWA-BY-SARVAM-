using System.Collections.Generic;
using UnityEngine;

namespace Apex.Racing
{
    /// <summary>
    /// Registry of the eight APEX: WORLD TOUR destinations. Each has a unique closed
    /// spline, atmosphere profile and prop set. Tokyo Neon District is the fully-dressed
    /// Phase 3 destination; every other track is drivable with its own lighting, fog,
    /// weather and props, with dressing depth documented per map in DEVELOPMENT_ROADMAP.md.
    /// </summary>
    public static class TrackCatalog
    {
        private static List<TrackDefinition> _all;
        public static IReadOnlyList<TrackDefinition> All => _all ??= Build();
        public static TrackDefinition Find(string id)
        {
            foreach (var t in All) if (t.id == id) return t;
            return null;
        }

        private static Vector3[] P(params float[] xyz)
        {
            var pts = new Vector3[xyz.Length / 3];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector3(xyz[i * 3], xyz[i * 3 + 1], xyz[i * 3 + 2]);
            return pts;
        }

        private static List<TrackDefinition> Build()
        {
            var list = new List<TrackDefinition>();

            // ---- MAP 01 TOKYO NEON DISTRICT (Phase 3 fully-dressed) ----
            list.Add(new TrackDefinition
            {
                id = "tokyo-neon",
                displayName = "Tokyo Neon District",
                map = MapId.TokyoNeonDistrict,
                description = "Rain-slicked expressways between neon canyons. Tunnels, elevated sweeps and tight alley corners through Shinjuku-inspired streets.",
                controlPoints = P(
                      0, 0, -380,   150, 0, -330,   260, 0, -180,   300, 6,  -20,
                    240, 12,  120,   90, 6,  200,   -80, 0,  170,  -220, 0,   60,
                   -290, 0,  -120,  -240, 3, -290,  -120, 6, -370),
                roadWidth = 10.5f,
                barrierOffset = 6.6f,
                defaultLaps = 3,
                weather = Weather.Wet,
                night = true,
                skyAmbient = new Color(0.14f, 0.12f, 0.22f),
                fogColor = new Color(0.10f, 0.07f, 0.18f),
                fogDensity = 0.011f,
                roadTint = new Color(0.42f, 0.42f, 0.5f),
                neonSlogans = new[] { "APEX", "MIDNIGHT DRIVE", "NEON SYNDICATE", "TURBO RAMEN", "VELOCITY", "TOKYO GT" },
                props = new[]
                {
                    EnvProp.Run(PropKind.NeonSign, 0.02f, 0.98f, 55f, 9.5f, 4.2f),
                    EnvProp.Run(PropKind.LampPost, 0.0f, 1.0f, 42f, -7.5f, 0f),
                    EnvProp.Run(PropKind.CityBlock, 0.0f, 1.0f, 70f, 14f, 0f),
                    EnvProp.Run(PropKind.CityBlock, 0.0f, 1.0f, 70f, -14f, 0f),
                    EnvProp.Run(PropKind.TunnelShell, 0.46f, 0.62f, 14f, 0f, 0f),
                    EnvProp.Run(PropKind.Gantry, 0.12f, 0.9f, 260f, 0f, 5.6f),
                    EnvProp.Run(PropKind.SpectatorStand, 0.28f, 0.30f, 30f, 10f, 0f),
                },
                recommendedRating = 20,
                xpReward = 420,
                creditReward = 9000
            });

            // ---- MAP 02 DUBAI DESERT HIGHWAY ----
            list.Add(new TrackDefinition
            {
                id = "dubai-desert",
                displayName = "Dubai Desert Highway",
                map = MapId.DubaiDesertHighway,
                description = "Endless multi-lane expressway under the desert sun. Huge interchange sweeps, dune vistas and a skyline that never blinks.",
                controlPoints = P(
                      0, 0, -520,   260, 0, -470,   430, 0, -260,   480, 4,  -40,
                    420, 10,   170,  180, 14,  320,   -60, 8,  330,  -330, 0,  200,
                   -490, 0,    40, -480, 0,  -180,  -320, 0, -380,  -140, 0, -500),
                roadWidth = 13f,
                barrierOffset = 8.6f,
                defaultLaps = 2,
                weather = Weather.Sandstorm,
                night = false,
                skyAmbient = new Color(0.85f, 0.78f, 0.62f),
                fogColor = new Color(0.78f, 0.68f, 0.50f),
                fogDensity = 0.008f,
                roadTint = new Color(0.75f, 0.73f, 0.68f),
                props = new[]
                {
                    EnvProp.Run(PropKind.DuneMound, 0.0f, 1.0f, 90f, 26f, 0f),
                    EnvProp.Run(PropKind.DuneMound, 0.0f, 1.0f, 90f, -26f, 0f),
                    EnvProp.Run(PropKind.CityBlock, 0.30f, 0.42f, 120f, 34f, 0f),
                    EnvProp.Run(PropKind.Billboard, 0.1f, 0.9f, 300f, 11f, 5f),
                    EnvProp.Run(PropKind.Gantry, 0.15f, 0.85f, 340f, 0f, 6.5f),
                },
                recommendedRating = 30,
                xpReward = 380,
                creditReward = 7500
            });

            // ---- MAP 03 ALPINE MOUNTAIN PASS ----
            list.Add(new TrackDefinition
            {
                id = "alpine-pass",
                displayName = "Alpine Mountain Pass",
                map = MapId.AlpineMountainPass,
                description = "Snow-loaded hairpins above the treeline. Cliff edges, rock tunnels and whiteout fog through the cols.",
                controlPoints = P(
                      0, 0, -420,   120, 18, -380,  190, 44, -250,  160, 70, -110,
                     60, 96,  -60,   -40, 118, -140,  -180, 96, -220,  -260, 66, -120,
                   -300, 40,   40,  -240, 18,  160,  -120, 6,  130,   -60, 0,   -80,
                    -20, 0,  -280),
                roadWidth = 8.5f,
                barrierOffset = 5.4f,
                defaultLaps = 3,
                weather = Weather.Snow,
                night = false,
                skyAmbient = new Color(0.88f, 0.90f, 0.96f),
                fogColor = new Color(0.85f, 0.88f, 0.95f),
                fogDensity = 0.016f,
                roadTint = new Color(0.85f, 0.87f, 0.92f),
                props = new[]
                {
                    EnvProp.Run(PropKind.SnowPine, 0.0f, 1.0f, 34f, 9f, 0f),
                    EnvProp.Run(PropKind.SnowPine, 0.0f, 1.0f, 34f, -9f, 0f),
                    EnvProp.Run(PropKind.CliffRock, 0.0f, 1.0f, 65f, 16f, 0f),
                    EnvProp.Run(PropKind.TunnelShell, 0.18f, 0.30f, 14f, 0f, 0f),
                    EnvProp.Run(PropKind.Gantry, 0.5f, 0.9f, 400f, 0f, 5.2f),
                },
                recommendedRating = 35,
                xpReward = 460,
                creditReward = 9500
            });

            // ---- MAP 04 MIAMI COASTLINE ----
            list.Add(new TrackDefinition
            {
                id = "miami-coast",
                displayName = "Miami Coastline",
                map = MapId.MiamiCoastline,
                description = "Palms, pastel towers and a sunset boulevard along the Atlantic. Sunset and night variants via event selection.",
                controlPoints = P(
                      0, 0, -350,   170, 0, -300,   290, 0, -140,   320, 0,   60,
                    240, 0,  210,   60, 0,  260,   -140, 0,  230,  -300, 0,  120,
                   -350, 0,   -60, -260, 0, -220,  -140, 0, -330),
                roadWidth = 12f,
                barrierOffset = 7.6f,
                defaultLaps = 3,
                weather = Weather.Clear,
                night = false,
                skyAmbient = new Color(0.95f, 0.75f, 0.55f),
                fogColor = new Color(0.85f, 0.6f, 0.45f),
                fogDensity = 0.007f,
                roadTint = new Color(0.68f, 0.66f, 0.63f),
                props = new[]
                {
                    EnvProp.Run(PropKind.PalmTree, 0.0f, 1.0f, 26f, 10f, 0f),
                    EnvProp.Run(PropKind.PalmTree, 0.0f, 1.0f, 26f, -10f, 0f),
                    EnvProp.Run(PropKind.CityBlock, 0.35f, 0.55f, 80f, 22f, 0f),
                    EnvProp.Run(PropKind.AdvertisingBoard, 0.1f, 0.9f, 210f, -9f, 3.4f),
                    EnvProp.Run(PropKind.SpectatorStand, 0.15f, 0.17f, 24f, 11f, 0f),
                },
                recommendedRating = 25,
                xpReward = 400,
                creditReward = 8000
            });

            // ---- MAP 05 LONDON NIGHT CIRCUIT ----
            list.Add(new TrackDefinition
            {
                id = "london-night",
                displayName = "London Night Circuit",
                map = MapId.LondonNightCircuit,
                description = "Wet asphalt under heritage facades and steel towers. Bridges, underpasses and a financial district canyon run.",
                controlPoints = P(
                      0, 0, -300,   130, 0, -330,   250, 4, -260,   330, 8, -130,
                    360, 8,   30,  300, 2,  170,   180, 0,  240,    20, 0,  250,
                   -160, 0,  200,  -300, 2,   90,  -330, 6,  -60,  -260, 4, -200,
                   -130, 0, -290),
                roadWidth = 9.5f,
                barrierOffset = 6.0f,
                defaultLaps = 3,
                weather = Weather.Rain,
                night = true,
                skyAmbient = new Color(0.16f, 0.17f, 0.24f),
                fogColor = new Color(0.13f, 0.14f, 0.20f),
                fogDensity = 0.015f,
                roadTint = new Color(0.32f, 0.33f, 0.40f),
                props = new[]
                {
                    EnvProp.Run(PropKind.CityBlock, 0.0f, 1.0f, 85f, 12f, 0f),
                    EnvProp.Run(PropKind.CityBlock, 0.0f, 1.0f, 85f, -12f, 0f),
                    EnvProp.Run(PropKind.LampPost, 0.0f, 1.0f, 30f, 7f, 0f),
                    EnvProp.Run(PropKind.TunnelShell, 0.58f, 0.70f, 13f, 0f, 0f),
                    EnvProp.Run(PropKind.Gantry, 0.2f, 0.85f, 280f, 0f, 5.4f),
                },
                recommendedRating = 40,
                xpReward = 470,
                creditReward = 9800
            });

            // ---- MAP 06 ITALIAN COAST ----
            list.Add(new TrackDefinition
            {
                id = "italian-coast",
                displayName = "Italian Coast",
                map = MapId.ItalianCoast,
                description = "Clifftop switchbacks above a turquoise sea. Mediterranean villages, stone tunnels and long coastal straights.",
                controlPoints = P(
                      0, 0, -330,   150, 6, -350,   280, 12, -230,  330, 4,  -60,
                    280, 0,  110,   120, 0,  190,   -40, 10,  230,  -200, 16,  140,
                   -320, 22,  20,  -310, 8,  -150,  -190, 0, -260,   -60, 0, -330),
                roadWidth = 9f,
                barrierOffset = 5.8f,
                defaultLaps = 3,
                weather = Weather.Clear,
                night = false,
                skyAmbient = new Color(0.82f, 0.88f, 0.95f),
                fogColor = new Color(0.75f, 0.83f, 0.92f),
                fogDensity = 0.006f,
                roadTint = new Color(0.72f, 0.70f, 0.66f),
                props = new[]
                {
                    EnvProp.Run(PropKind.CliffRock, 0.0f, 1.0f, 70f, 12f, 0f),
                    EnvProp.Run(PropKind.PineTree, 0.0f, 1.0f, 40f, -9f, 0f),
                    EnvProp.Run(PropKind.CityBlock, 0.25f, 0.32f, 44f, -18f, 0f),
                    EnvProp.Run(PropKind.TunnelShell, 0.66f, 0.74f, 12f, 0f, 0f),
                    EnvProp.Run(PropKind.AdvertisingBoard, 0.1f, 0.9f, 260f, 8f, 3f),
                },
                recommendedRating = 30,
                xpReward = 430,
                creditReward = 8800
            });

            // ---- MAP 07 INDUSTRIAL NIGHT RUN ----
            list.Add(new TrackDefinition
            {
                id = "industrial-night",
                displayName = "Industrial Night Run",
                map = MapId.IndustrialNightRun,
                description = "Freight yards, warehouse canyons and sodium-arc lighting. A technical street course between concrete tunnels.",
                controlPoints = P(
                      0, 0, -280,   140, 0, -300,   250, 0, -180,   270, 0,   -10,
                    210, 0,  130,   110, 0,  210,    -60, 0,  230,  -230, 0,  140,
                   -300, 0,    0,  -250, 0, -160,  -130, 0, -250),
                roadWidth = 10f,
                barrierOffset = 6.3f,
                defaultLaps = 3,
                weather = Weather.Fog,
                night = true,
                skyAmbient = new Color(0.13f, 0.12f, 0.10f),
                fogColor = new Color(0.16f, 0.14f, 0.10f),
                fogDensity = 0.018f,
                roadTint = new Color(0.36f, 0.35f, 0.33f),
                props = new[]
                {
                    EnvProp.Run(PropKind.Warehouse, 0.0f, 1.0f, 95f, 15f, 0f),
                    EnvProp.Run(PropKind.ContainerStack, 0.0f, 1.0f, 45f, 9f, 0f),
                    EnvProp.Run(PropKind.LampPost, 0.0f, 1.0f, 34f, -7.5f, 0f),
                    EnvProp.Run(PropKind.TunnelShell, 0.38f, 0.52f, 15f, 0f, 0f),
                    EnvProp.Run(PropKind.Gantry, 0.1f, 0.9f, 250f, 0f, 5.8f),
                },
                recommendedRating = 35,
                xpReward = 450,
                creditReward = 9200
            });

            // ---- MAP 08 HYPERLOOP GRAND CIRCUIT ----
            list.Add(new TrackDefinition
            {
                id = "hyperloop-grand",
                displayName = "Hyperloop Grand Circuit",
                map = MapId.HyperloopGrandCircuit,
                description = "The flagship: a futurist roller-coaster circuit with elevation swings, banking and a 340 km/h main straight.",
                controlPoints = P(
                      0, 0, -400,   200, 6, -390,   350, 22, -230,  370, 40,   -30,
                    260, 54,  120,   90, 30,  190,   -120, 12,  210,  -330, 28,   90,
                   -380, 44,  -90,  -280, 18, -230,  -120, 4, -330,    60, 0,  -410),
                roadWidth = 11f,
                barrierOffset = 6.9f,
                defaultLaps = 2,
                weather = Weather.Clear,
                night = true,
                skyAmbient = new Color(0.10f, 0.14f, 0.30f),
                fogColor = new Color(0.08f, 0.11f, 0.26f),
                fogDensity = 0.009f,
                roadTint = new Color(0.30f, 0.32f, 0.45f),
                props = new[]
                {
                    EnvProp.Run(PropKind.NeonSign, 0.0f, 1.0f, 120f, 12f, 6f),
                    EnvProp.Run(PropKind.Gantry, 0.05f, 0.95f, 180f, 0f, 6.8f),
                    EnvProp.Run(PropKind.CityBlock, 0.2f, 0.35f, 130f, 30f, 0f),
                    EnvProp.Run(PropKind.AdvertisingBoard, 0.0f, 1.0f, 300f, -10f, 4.5f),
                },
                recommendedRating = 60,
                xpReward = 600,
                creditReward = 13000
            });

            return list;
        }
    }
}
