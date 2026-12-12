using UnityEngine;

namespace Chhalawa.Interaction
{
    /// <summary>Raycast from the camera, expose the prompt, forward the interact call.</summary>
    public class InteractionProbe : MonoBehaviour
    {
        [SerializeField] Transform _camera;
        [SerializeField] float _range = 2.2f;
        [SerializeField] LayerMask _mask = ~0;
        [SerializeField] float _probeRadius = 0.12f;

        public IInteractable Current { get; private set; }
        public string CurrentPrompt => Current != null ? Current.Prompt : string.Empty;

        void Update()
        {
            Current = FindTarget();
        }

        IInteractable FindTarget()
        {
            if (_camera == null) return null;
            var origin = _camera.position;
            var direction = _camera.forward;

            if (Physics.SphereCast(origin, _probeRadius, direction, out var hit, _range, _mask,
                                   QueryTriggerInteraction.Collide))
            {
                var target = hit.collider.GetComponentInParent<IInteractable>();
                if (target != null && target.CanInteract) return target;
            }

            return null;
        }

        public bool TryInteract(float speedMultiplier)
        {
            if (Current == null || !Current.CanInteract) return false;
            Current.Interact(speedMultiplier);
            return true;
        }
    }
}
