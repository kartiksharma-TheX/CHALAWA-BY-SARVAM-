using Chhalawa.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace Chhalawa.UI
{
    /// <summary>
    /// Shows the interaction prompt and owns the touch button. Never colour-only (GDD 15.1):
    /// the prompt carries a word and a shape, not just a highlight.
    /// </summary>
    public class InteractionPromptView : MonoBehaviour
    {
        [SerializeField] InteractionProbe _probe;
        [SerializeField] Text _label;
        [SerializeField] GameObject _promptRoot;
        [SerializeField] Button _touchButton;

        void Awake()
        {
            if (_touchButton != null)
                _touchButton.onClick.AddListener(OnTouchInteract);
        }

        void OnDestroy()
        {
            if (_touchButton != null)
                _touchButton.onClick.RemoveListener(OnTouchInteract);
        }

        void Update()
        {
            bool has = _probe != null && _probe.Current != null;
            if (_promptRoot != null) _promptRoot.SetActive(has);
            if (has && _label != null) _label.text = _probe.CurrentPrompt;
        }

        public void OnTouchInteract()
        {
            if (_probe == null) return;
            _probe.TryInteract(1f);
        }
    }
}
