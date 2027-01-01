using UnityEngine;
using Apex.Racing;

namespace Apex.Gameplay
{
    /// <summary>Static hand-off between menu (event selection) and the race scene.</summary>
    public static class GameLaunchSelection
    {
        public static string TrackId = "tokyo-neon";
        public static RaceMode Mode = RaceMode.ClassicCircuit;
        public static int Laps = 3;
        public static string RivalIdOverride; // used by RivalShowdown — the map's featured rival

        public static void Set(string trackId, RaceMode mode, int laps)
        {
            TrackId = trackId;
            Mode = mode;
            Laps = Mathf.Max(1, laps);
        }
    }
}
