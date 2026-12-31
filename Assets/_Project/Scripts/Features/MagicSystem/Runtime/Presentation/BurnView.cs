using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.Presentation
{
    [RequireComponent(typeof(StatusController))]
    public sealed class BurnView : MonoBehaviour
    {
        public StatusDefinition Burn;
        public Renderer Surface;
        public int Stacks { get; private set; }
        private MaterialPropertyBlock _properties;
        private StatusController _controller;

        private void OnEnable()
        {
            _properties ??= new MaterialPropertyBlock();
            _controller = GetComponent<StatusController>();
            _controller.OnStatusApplied += Refresh;
            _controller.OnStatusRemoved += Refresh;
            Refresh(null);
        }

        private void OnDisable()
        {
            _controller.OnStatusApplied -= Refresh;
            _controller.OnStatusRemoved -= Refresh;
            if (Surface) Surface.SetPropertyBlock(null);
            Stacks = 0;
        }

        private void Refresh(StatusInstance _)
        {
            Stacks = _controller.GetStacks(Burn);
            if (!Surface) return;
            _properties.Clear();
            if (Stacks > 0)
                _properties.SetColor("_BaseColor", new Color(1f + Stacks * 0.5f, 0.12f * Stacks, 0.02f));
            Surface.SetPropertyBlock(_properties);
        }
    }
}
