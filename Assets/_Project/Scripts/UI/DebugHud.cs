using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Chhalawa.UI
{
    /// <summary>
    /// On-device readout while the game is a scaffold: which scene is loaded, how many objects
    /// render, where the player is. Removed before release, invaluable while debugging a phone build.
    /// </summary>
    public class DebugHud : MonoBehaviour
    {
        [SerializeField] Text _label;
        float _fps;

        void Awake()
        {
            if (_label == null)
            {
                var canvas = new GameObject("DebugCanvas").AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 999;
                DontDestroyOnLoad(canvas.gameObject);

                var go = new GameObject("DebugLabel");
                go.transform.SetParent(canvas.transform, false);
                _label = go.AddComponent<Text>();
                _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _label.fontSize = 28;
                _label.color = Color.yellow;
                _label.alignment = TextAnchor.UpperLeft;

                var rect = _label.rectTransform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.offsetMin = new Vector2(20f, -160f);
                rect.offsetMax = new Vector2(-20f, -20f);
            }
        }

        void Update()
        {
            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(0.0001f, Time.deltaTime), 0.1f);

            var scene = SceneManager.GetActiveScene();
            int renderers = FindObjectsOfType<Renderer>().Length;
            var cam = Camera.main;
            string camInfo = cam == null ? "no camera" :
                $"{cam.clearFlags} bg={ColorUtility.ToHtmlStringRGB(cam.backgroundColor)}";

            if (_label != null)
                _label.text = $"BUILD {Application.version}\nscene: {scene.name}\nrenderers: {renderers}\nfps: {_fps:0}\ncam: {camInfo}";
        }
    }
}
