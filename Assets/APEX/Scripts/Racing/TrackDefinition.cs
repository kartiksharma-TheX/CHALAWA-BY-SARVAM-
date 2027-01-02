using System;
using System.Collections.Generic;
using UnityEngine;

namespace Apex.Racing
{
    public enum RaceMode
    {
        Career = 0,
        ClassicCircuit = 1,
        Sprint = 2,
        Elimination = 3,
        TimeTrial = 4,
        CheckpointRush = 5,
        DriftChallenge = 6,
        NitroChallenge = 7,
        RivalShowdown = 8,
        Championship = 9,
        FinalBoss = 10,
        DailyChallenge = 11,
        SpecialEvent = 12
    }

    public enum MapId
    {
        TokyoNeonDistrict, DubaiDesertHighway, AlpineMountainPass, MiamiCoastline,
        LondonNightCircuit, ItalianCoast, IndustrialNightRun, HyperloopGrandCircuit
    }

    public enum Weather { Clear, Wet, Rain, Snow, Sandstorm, Fog }

    public static class MapIdNames
    {
        private static readonly Dictionary<string, MapId> ById = new Dictionary<string, MapId>
        {
            { "tokyo-neon", MapId.TokyoNeonDistrict },
            { "dubai-desert", MapId.DubaiDesertHighway },
            { "alpine-pass", MapId.AlpineMountainPass },
            { "miami-coast", MapId.MiamiCoastline },
            { "london-night", MapId.LondonNightCircuit },
            { "italian-coast", MapId.ItalianCoast },
            { "industrial-night", MapId.IndustrialNightRun },
            { "hyperloop-grand", MapId.HyperloopGrandCircuit },
        };

        public static bool TryParse(string trackId, out MapId map)
        {
            if (trackId != null && ById.TryGetValue(trackId, out map)) return true;
            map = MapId.TokyoNeonDistrict;
            return false;
        }
    }

    /// <summary>
    /// Plain-data track definition. Lap layout comes from a closed Catmull-Rom spline.
    /// All eight world destinations are registered; Tokyo Neon is the fully dressed
    /// Phase 3 destination (see DEVELOPMENT_ROADMAP for per-map status).
    /// </summary>
    [Serializable]
    public class TrackDefinition
    {
        public string id;
        public string displayName;
        public MapId map;
        public string description;
        public Vector3[] controlPoints;   // closed loop
        public float roadWidth = 11f;
        public float barrierOffset = 7.2f; // metres from spline centreline
        public int defaultLaps = 3;
        public Weather weather;
        public bool night;
        public Color skyAmbient = new Color(0.6f, 0.62f, 0.7f);
        public Color fogColor = new Color(0.55f, 0.55f, 0.65f);
        public float fogDensity = 0.006f;
        public Color roadTint = Color.white;
        public string[] neonSlogans;      // Tokyo Neon
        public EnvProp[] props;
        public int recommendedRating;     // tune rating gate for UI hint
        public int xpReward = 300;
        public int creditReward = 6000;
    }

    [Serializable]
    public struct EnvProp
    {
        public PropKind kind;
        public float startT;   // spline param 0..1
        public float endT;     // 0..1, for linear runs (tunnel, gantry rows)
        public float spacing;  // metres between instances for linear runs
        public float lateralOffset; // metres, + = right of direction of travel
        public float height;   // metres above road

        public static EnvProp At(PropKind kind, float t, float lateral = 8f, float height = 0f)
            => new EnvProp { kind = kind, startT = t, endT = t, spacing = 0f, lateralOffset = lateral, height = height };

        public static EnvProp Run(PropKind kind, float t0, float t1, float spacing, float lateral = 8f, float height = 0f)
            => new EnvProp { kind = kind, startT = t0, endT = t1, spacing = Mathf.Max(1f, spacing), lateralOffset = lateral, height = height };
    }

    public enum PropKind
    {
        NeonSign, LampPost, Billboard, Gantry, TunnelShell, PineTree, PalmTree,
        Warehouse, ContainerStack, CliffRock, SnowPine, DuneMound, CityBlock, SpectatorStand, AdvertisingBoard
    }
}
