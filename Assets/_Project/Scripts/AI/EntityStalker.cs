using Chhalawa.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Chhalawa.AI
{
    /// <summary>
    /// Five-state stalker (GDD 9). Deliberately slow and readable: 1.4 m/s walk,
    /// 4.2 m/s charge with a 0.6 s audible tell, never more than six seconds of open chase.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EntityStalker : MonoBehaviour
    {
        public enum State { Dormant, Patrol, Investigate, Stalk, Hunt, Retreat }

        [Header("Speeds (GDD 6.3)")]
        [SerializeField] float _patrolSpeed = 1.4f;
        [SerializeField] float _chargeSpeed = 4.2f;
        [SerializeField] float _tellSeconds = 0.6f;

        [Header("Ranges")]
        [SerializeField] float _stalkDistance = 18f;
        [SerializeField] float _huntDistance = 7f;
        [SerializeField] float _loseDistance = 26f;
        [SerializeField] float _maxOpenChaseSeconds = 6f;

        [Header("Refs")]
        [SerializeField] Transform _player;
        [SerializeField] AudioSource _voice;
        [SerializeField] AudioClip _tellClip;

        NavMeshAgent _agent;
        State _state = State.Dormant;
        float _stateEntered;
        float _openChaseTime;

        public State Current => _state;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = _patrolSpeed;
            _agent.stoppingDistance = 1.2f;
        }

        void Update()
        {
            if (_player == null) return;

            float distance = Vector3.Distance(transform.position, _player.position);
            _openChaseTime += Time.deltaTime;

            switch (_state)
            {
                case State.Dormant:
                    if (distance < _stalkDistance) Enter(State.Stalk);
                    break;

                case State.Patrol:
                    if (distance < _stalkDistance) Enter(State.Stalk);
                    break;

                case State.Stalk:
                    if (distance < _huntDistance) Enter(State.Hunt);
                    else if (distance > _loseDistance) Enter(State.Retreat);
                    break;

                case State.Hunt:
                    _agent.speed = _chargeSpeed;
                    _agent.SetDestination(_player.position);
                    if (_openChaseTime > _maxOpenChaseSeconds || distance > _loseDistance)
                        Enter(State.Retreat);
                    break;

                case State.Retreat:
                    _agent.speed = _patrolSpeed;
                    if (distance > _loseDistance) Enter(State.Patrol);
                    break;

                case State.Investigate:
                    if (distance < _stalkDistance) Enter(State.Stalk);
                    break;
            }
        }

        void Enter(State next)
        {
            _state = next;
            _stateEntered = Time.time;
            _openChaseTime = 0f;

            if (next == State.Hunt && _voice != null && _tellClip != null)
                _voice.PlayOneShot(_tellClip);

            if (next == State.Retreat)
                _agent.ResetPath();
        }

        /// <summary>The Director calls this; the entity never picks its own scares.</summary>
        public void GoTo(Vector3 worldPosition)
        {
            if (_agent == null || !_agent.isOnNavMesh) return;
            Enter(State.Investigate);
            _agent.SetDestination(worldPosition);
        }

        public float TimeInState => Time.time - _stateEntered;
    }
}
