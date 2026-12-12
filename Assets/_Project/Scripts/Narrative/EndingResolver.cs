using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;

namespace Chhalawa.Narrative
{
    /// <summary>
    /// Three endings, decided by state the player actually produced (GDD 12).
    /// Jal needs a completed burial, Bandh is what happens if the Obri is never opened,
    /// Naam needs any six of the eight side investigations.
    /// </summary>
    public class EndingResolver : MonoBehaviour
    {
        [SerializeField] DialogueDatabase _jal;
        [SerializeField] DialogueDatabase _bandh;
        [SerializeField] DialogueDatabase _naam;
        [SerializeField] DialogueRunner _runner;

        public string Resolve()
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save) || save.Current == null)
                return ChapterFlags.EndingBandh;

            var data = save.Current;

            if (!data.ObriOpened)
                return Commit(data, ChapterFlags.EndingBandh, _bandh);

            int sides = CountSideInvestigations(data);
            if (sides >= ChapterFlags.NaamRequiredSideCount)
                return Commit(data, ChapterFlags.EndingNaam, _naam);

            return Commit(data, ChapterFlags.EndingJal, _jal);
        }

        public int CountSideInvestigations(SaveData data)
        {
            string[] ids =
            {
                ChapterFlags.SidePosters, ChapterFlags.SideLedger, ChapterFlags.SideBells,
                ChapterFlags.SideOrchard, ChapterFlags.SidePhoto, ChapterFlags.SideClock,
                ChapterFlags.SideMedicine, ChapterFlags.SideDiary
            };

            int count = 0;
            foreach (var id in ids)
                if (data.CompletedSideInvestigationIds.Contains(id)) count++;

            return count;
        }

        string Commit(SaveData data, string endingId, DialogueDatabase sequence)
        {
            data.EndingId = endingId;
            if (_runner != null && sequence != null) _runner.Play(sequence);
            Debug.Log($"[Ending] {endingId}");
            return endingId;
        }
    }
}
