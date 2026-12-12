using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Chhalawa.Core
{
    /// <summary>
    /// After the bootstrap scene is ready, load the first playable chapter. Until a menu exists,
    /// this is the whole front end: boot, then Chapter 1.
    /// </summary>
    public class BootFlow : MonoBehaviour
    {
        [SerializeField] string _firstScene = "Ch01_VerticalSlice";
        [SerializeField] float _delay = 0.5f;

        void Start() => StartCoroutine(Run());

        IEnumerator Run()
        {
            yield return new WaitForSeconds(_delay);

            if (!Application.CanStreamedLevelBeLoaded(_firstScene))
            {
                Debug.LogWarning($"[Boot] {_firstScene} is not in Build Settings.");
                yield break;
            }

            Debug.Log($"[Boot] loading {_firstScene}");
            var op = SceneManager.LoadSceneAsync(_firstScene, LoadSceneMode.Single);
            while (op != null && !op.isDone) yield return null;
        }
    }
}
