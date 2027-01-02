using System.Collections.Generic;
using UnityEngine;

namespace Game.Features.MagicSystem.Statuses
{
    [DefaultExecutionOrder(-200)]
    public class StatusTickSystem : MonoBehaviour
    {
        public static StatusTickSystem Instance;

        private static readonly List<StatusController> _controllers = new List<StatusController>();

        public static void Register(StatusController controller)
        {
            if (controller == null) return;
            for (int i = 0; i < _controllers.Count; i++)
            {
                if (_controllers[i] == controller) return;
            }
            _controllers.Add(controller);
        }

        public static bool Contains(StatusController controller)
        {
            for (int i = 0; i < _controllers.Count; i++)
            {
                if (_controllers[i] == controller) return true;
            }
            return false;
        }

        public static void Unregister(StatusController controller)
        {
            if (controller == null) return;
            for (int i = _controllers.Count - 1; i >= 0; i--)
            {
                if (_controllers[i] == controller)
                {
                    _controllers.RemoveAt(i);
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetStatics()
        {
            _controllers.Clear();
            Instance = null;
        }

        private readonly List<StatusController> _snapshot = new();

        private void Awake()
        {
            Instance = this;
            if (!TryGetComponent<Execution.MagicTickManager>(out _))
                gameObject.AddComponent<Execution.MagicTickManager>();
        }

        internal void Tick(float elapsed)
        {
            _snapshot.Clear();
            _snapshot.AddRange(_controllers);
            foreach (var controller in _snapshot)
                if (controller && controller.isActiveAndEnabled) controller.Tick(elapsed);
            _snapshot.Clear();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
