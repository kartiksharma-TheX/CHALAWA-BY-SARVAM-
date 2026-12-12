using System.Collections.Generic;
using UnityEngine;

namespace Chhalawa.AI
{
    /// <summary>
    /// Everything the entity has heard in a given place. Law 1: it can only replay
    /// a sound made here (GDD 5). Add a line to this asset the moment it is spoken in-scene.
    /// </summary>
    [CreateAssetMenu(menuName = "CHHALAWA/Entity Voice Library", fileName = "EVL_Devpani")]
    public class EntityVoiceLibrary : ScriptableObject
    {
        [System.Serializable]
        public class HeardLine
        {
            public string QuestionId;      // the question this line can answer
            public string PlaceId;         // zone the line was spoken in
            public AudioClip Clip;         // the replay itself
            public bool Safe;              // teaches the rule instead of costing the player
        }

        public List<HeardLine> Lines = new List<HeardLine>();

        public IEnumerable<string> AnswerableQuestionIds(string placeId)
        {
            foreach (var line in Lines)
            {
                if (line == null || line.Clip == null) continue;
                if (!string.IsNullOrEmpty(placeId) && line.PlaceId != placeId) continue;
                yield return line.QuestionId;
            }
        }

        public AudioClip ClipFor(string questionId)
        {
            foreach (var line in Lines)
                if (line != null && line.QuestionId == questionId) return line.Clip;
            return null;
        }
    }
}
