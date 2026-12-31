using Game.Features.Core.Combat;
using UnityEngine;

namespace Game.Features.MagicSystem.Targeting
{
    [DisallowMultipleComponent]
    public sealed class MagicTarget : MonoBehaviour
    {
        public Transform AimPoint;
        public bool Alive = true;
        public int PriorityId;
        private Component _owner;
        public Vector3 Position => AimPoint ? AimPoint.position : transform.position;
        public bool Available => Alive && isActiveAndEnabled && _owner;
        private void OnEnable() => _owner = GetComponent<IDamageable>() as Component;
    }
}
