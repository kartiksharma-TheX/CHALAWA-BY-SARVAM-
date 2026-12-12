namespace Chhalawa.Core
{
    /// <summary>
    /// Every string the save file, the evidence board and the endings read.
    /// Defined once here so a typo cannot silently break a chapter transition.
    /// </summary>
    public static class ChapterFlags
    {
        // Evidence (GDD 11)
        public const string EvMissingPoster = "EV_MISSING_POSTER";
        public const string EvSlipper = "EV_SLIPPER";
        public const string EvCassette = "EV_CASSETTE";
        public const string EvDiary = "EV_DIARY";
        public const string EvBlueprint = "EV_BLUEPRINT";
        public const string EvPhoto1998 = "EV_PHOTO_1998";
        public const string EvPhoneLog = "EV_PHONE_LOG";

        // Side investigations (GDD 11, eight ship in Part 1)
        public const string SidePosters = "SIDE_POSTERS";
        public const string SideLedger = "SIDE_LEDGER";
        public const string SideBells = "SIDE_BELLS";
        public const string SideOrchard = "SIDE_ORCHARD";
        public const string SidePhoto = "SIDE_PHOTO";
        public const string SideClock = "SIDE_CLOCK";
        public const string SideMedicine = "SIDE_MEDICINE";
        public const string SideDiary = "SIDE_DIARY";

        // Chapter 1 interactions
        public const string Ch01BusOpened = "CH01_BUS_OPENED";
        public const string Ch01RoadblockInspected = "CH01_ROADBLOCK";
        public const string Ch01ChaiTaken = "CH01_CHAI";
        public const string Ch01RadioTaken = "CH01_RADIO";
        public const string Ch01GateTested = "CH01_GATE";

        // Endings (GDD 12)
        public const string EndingJal = "END_JAL";
        public const string EndingBandh = "END_BANDH";
        public const string EndingNaam = "END_NAAM";

        /// <summary>Naam needs any six of the eight side investigations (GDD 2.4).</summary>
        public const int NaamRequiredSideCount = 6;
    }
}
