namespace Chhalawa.Narrative
{
    /// <summary>
    /// Breaks the cycle between dialogue playback and the UI that draws it:
    /// Narrative owns this interface, UI implements it, and neither assembly references the other.
    /// </summary>
    public interface ISubtitleSink
    {
        void Enqueue(DialogueLine line, SubtitleTrack track);
    }
}
