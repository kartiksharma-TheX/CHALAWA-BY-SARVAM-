using System.Collections.Generic;
using UnityEngine;

namespace Chhalawa.Narrative
{
    /// <summary>A named sequence of lines: one conversation, one radio broadcast, one memory echo.</summary>
    [CreateAssetMenu(menuName = "CHHALAWA/Dialogue Sequence", fileName = "SEQ_New")]
    public class DialogueDatabase : ScriptableObject
    {
        public string SequenceId = "SEQ_000";
        public List<DialogueLine> Lines = new List<DialogueLine>();

        public int Count => Lines?.Count ?? 0;

        public DialogueLine At(int index) =>
            Lines != null && index >= 0 && index < Lines.Count ? Lines[index] : null;
    }
}
