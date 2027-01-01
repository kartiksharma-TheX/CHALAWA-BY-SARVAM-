using System;
using System.Collections.Generic;

namespace Apex.Racing
{
    /// <summary>One selectable event (mode + laps) on a map.</summary>
    public struct EventDefinition
    {
        public RaceMode Mode;
        public string Name;
        public string Description;
        public int Laps;
        public int UnlockLevel;
    }

    /// <summary>Events offered per map. Every mode listed here is fully implemented
    /// in RaceSession — nothing on this list is decorative.</summary>
    public static class EventCatalog
    {
        public static IReadOnlyList<EventDefinition> ForMap(string mapId)
        {
            // All destinations offer the core championship set; Tokyo Neon adds the boss event.
            var events = new List<EventDefinition>
            {
                new EventDefinition { Mode = RaceMode.ClassicCircuit, Name = "Classic Circuit Race", Description = "Full race, best of the grid.", Laps = 3, UnlockLevel = 0 },
                new EventDefinition { Mode = RaceMode.Sprint, Name = "Sprint Race", Description = "Single flying lap, winner takes all.", Laps = 1, UnlockLevel = 1 },
                new EventDefinition { Mode = RaceMode.TimeTrial, Name = "Time Trial", Description = "Beat the clock. No excuses.", Laps = 3, UnlockLevel = 0 },
                new EventDefinition { Mode = RaceMode.Elimination, Name = "Elimination Race", Description = "Last place drops every 22 seconds.", Laps = 4, UnlockLevel = 4 },
                new EventDefinition { Mode = RaceMode.DriftChallenge, Name = "Drift Challenge", Description = "Score 1500 drift points in 90 seconds.", Laps = 99, UnlockLevel = 3 },
                new EventDefinition { Mode = RaceMode.NitroChallenge, Name = "Nitro Challenge", Description = "Hold nitro for 12 seconds in 100.", Laps = 99, UnlockLevel = 5 },
                new EventDefinition { Mode = RaceMode.CheckpointRush, Name = "Checkpoint Rush", Description = "Pass 34 checkpoints before the clock runs out.", Laps = 99, UnlockLevel = 2 },
                new EventDefinition { Mode = RaceMode.RivalShowdown, Name = "Rival Showdown", Description = "Head-to-head against this map's rival.", Laps = 2, UnlockLevel = 6 },
                new EventDefinition { Mode = RaceMode.Championship, Name = "Championship Series", Description = "Points across the season.", Laps = 3, UnlockLevel = 8 },
                new EventDefinition { Mode = RaceMode.Career, Name = "Career Mode Race", Description = "Advance your World Tour story.", Laps = 3, UnlockLevel = 0 },
                new EventDefinition { Mode = RaceMode.DailyChallenge, Name = "Daily Challenge", Description = "One shot per day. Double XP.", Laps = 2, UnlockLevel = 1 },
                new EventDefinition { Mode = RaceMode.SpecialEvent, Name = "Special Event", Description = "Rotating limited-time challenge.", Laps = 2, UnlockLevel = 10 },
                new EventDefinition { Mode = RaceMode.FinalBoss, Name = "Final Boss Race", Description = "Kael Volkov. Vantablack One. 3 laps to glory.", Laps = 3, UnlockLevel = 20 },
            };
            if (mapId == "tokyo-neon") events.Insert(0, new EventDefinition { Mode = RaceMode.FinalBoss, Name = "Midnight on the Expressway", Description = "Kael Volkov's title defense under the neon.", Laps = 3, UnlockLevel = 15 });
            return events;
        }
    }
}
