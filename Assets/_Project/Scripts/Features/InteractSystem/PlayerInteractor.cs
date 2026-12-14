using System;
using Game.Features.Interaction;
using UnityEngine;
using Game.Features.Player;

namespace Game.Features.InteractSystem
{
    public class PlayerInteractor : MonoBehaviour
    {
        public event Action<IInteractable> OnTargetChanged;

        [Header("Поиск цели")]
        [SerializeField] private float _radius = 2f;
        [SerializeField] private LayerMask _interactableMask;
        [Tooltip("Как часто ищем цель. Не каждый кадр — экономим производительность.")]
        [Range(0.1f, 1f)] [SerializeField] private float _scanInterval = 0.1f;

        private IInteractable CurrentTarget { get; set; }

        private readonly Collider[] _buffer = new Collider[16];
        private float _scanTimer;
        private PlayerInputHandler _input;

        private void Awake()
        {
            _input = GetComponent<PlayerInputHandler>();
        }

        private void OnEnable()
        {
            _input.InteractPressed += TryInteract;
        }

        private void OnDisable()
        {
            _input.InteractPressed -= TryInteract;
        }

        private void Update()
        {
            _scanTimer -= Time.deltaTime;

            if (_scanTimer <= 0f)
            {
                _scanTimer = _scanInterval;
                FindNearest();
            }
        }

        private void FindNearest()
        {
            print("FindeNearest");

            int count = Physics.OverlapSphereNonAlloc(transform.position, _radius, _buffer, _interactableMask, QueryTriggerInteraction.Collide);

            IInteractable nearest = null;
            float nearestSqrDistance = float.MaxValue;
            bool currentStillValid = false;

            for (int i = 0; i < count; i++)
            {
                Collider col = _buffer[i];
                if (col == null) continue;

                if (!col.TryGetComponent(out IInteractable interactable)) continue;

                if (!interactable.CanInteract(gameObject)) continue;

                if (ReferenceEquals(interactable, CurrentTarget))
                {
                    currentStillValid = true;
                    break;
                }

                float sqrDist = (col.transform.position - transform.position).sqrMagnitude;
                if (sqrDist < nearestSqrDistance)
                {
                    nearestSqrDistance = sqrDist;
                    nearest = interactable;
                }
            }

            IInteractable result = currentStillValid ? CurrentTarget : nearest;

            if (!ReferenceEquals(result, CurrentTarget))
            {
                CurrentTarget = result;
                OnTargetChanged?.Invoke(CurrentTarget);
            }
        }

        private void TryInteract()
        {
            if (!IsTargetValid(CurrentTarget)) return;
            if (!CurrentTarget.CanInteract(gameObject)) return;

            CurrentTarget.Interact(gameObject);
        }

        private static bool IsTargetValid(IInteractable target)
        {
            if (target == null) return false;

            if (target is UnityEngine.Object obj && obj == null) return false;

            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = CurrentTarget != null ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
    }
}
