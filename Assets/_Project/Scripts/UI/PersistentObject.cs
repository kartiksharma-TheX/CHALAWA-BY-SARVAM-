using UnityEngine;

namespace Chhalawa.UI
{
    /// <summary>Keeps a root object alive across scene loads, so subtitles and the HUD survive a chapter change.</summary>
    public class PersistentObject : MonoBehaviour
    {
        void Awake() => DontDestroyOnLoad(gameObject);
    }
}
