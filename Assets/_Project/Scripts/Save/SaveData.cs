using System;
using System.Collections.Generic;
using Chhalawa.Core;

namespace Chhalawa.Save
{
    public enum ChapterId { None = 0, Ch01 = 1, Ch02 = 2, Ch03 = 3, Ch04 = 4, Ch05 = 5 }

    [Serializable]
    public class SaveData
    {
        public const int CurrentSchema = 3;

        public int Schema = CurrentSchema;
        public string SavedAtUtc;
        public string SlotLabel = "Slot 1";

        public ChapterId Chapter = ChapterId.Ch01;
        public string ZoneId = "Ch01_Highway";
        public float[] PlayerPosition = new float[3];
        public float PlayerYaw;
        public float Warmth = 72f;
        public int RadioBattery = 3;
        public int PolaroidFilm = 8;

        public List<string> EvidenceIds = new List<string>();
        public List<string> CompletedSideInvestigationIds = new List<string>();
        public List<string> FiredScareIds = new List<string>();
        public bool DoorOpenedOnMimicNight;
        public bool ObriOpened;
        public string EndingId = string.Empty;

        public GameSettings Settings = GameSettings.Defaults();

        /// <summary>Forward migration. Any future schema is added here, never by patching old saves.</summary>
        public static SaveData Migrate(SaveData data)
        {
            if (data == null) return null;

            if (data.Schema < 3)
            {
                data.Settings ??= GameSettings.Defaults();
                data.EvidenceIds ??= new List<string>();
                data.CompletedSideInvestigationIds ??= new List<string>();
                data.FiredScareIds ??= new List<string>();
                data.Schema = 3;
            }

            if (data.Schema > CurrentSchema)
                return null; // written by a newer build; refuse rather than corrupt

            data.Settings.Clamp();
            return data;
        }
    }
}
