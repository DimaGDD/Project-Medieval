using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Presets;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicTest
{
    public sealed class MagicDebugCaster : MonoBehaviour, IDamageSource, IStatusSource
    {
        public SpellPreset Preset;
        public Camera Sight;
        public SpellExecutor Executor;
        public MagicTrainingDummy[] Targets;
        public GameObject Wall;
        public bool Focus;
        public bool Moving;
        public bool LoseTarget;
        public bool Ready { get; private set; }
        private float _hideAt = float.PositiveInfinity;
        private EffectGraph _spread, _focus;
        private Quaternion _startRotation;
        public GameObject SourceObject => gameObject;
        public Faction Faction => Faction.Player;
        public MagicTag Tags => MagicTag.None;
        public MagicTag SourceTags => Tags;

        private void Start()
        {
            if (!Preset || !Sight || !Executor || !Executor.Pool || !Wall ||
                Targets == null || Targets.Length != 3 || !Preset.Validate().IsValid)
            {
                Debug.LogError("Fire Sparks: invalid training scene or preset.", this);
                return;
            }
            _startRotation = Sight.transform.rotation;
            var ordered = new SpellAssembly(Preset);
            var reversed = new System.Collections.Generic.List<RuneDefinition>(ordered.Runes);
            (reversed[2], reversed[3]) = (reversed[3], reversed[2]);
            _spread = new SpellCompilationCache(ordered).GetOrCompile().Graph;
            _focus = new SpellCompilationCache(new SpellAssembly(reversed)).GetOrCompile().Graph;
            if (_spread == null || _focus == null)
            {
                Debug.LogError("Fire Sparks: compilation failed.", this);
                return;
            }
            Executor.Pool.Prewarm(51);
            Ready = true;
        }

        public void Cast()
        {
            if (!Ready) return;
            var ray = Sight.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            var point = Physics.Raycast(ray, out var hit, 30f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point : ray.GetPoint(20f);
            Executor.Execute(Focus ? _focus : _spread, new CastContext(this, transform.position,
                point - transform.position));
            if (LoseTarget) _hideAt = Time.time + 0.15f;
        }

        public void ResetRange()
        {
            Executor.Pool.CancelAll();
            _hideAt = float.PositiveInfinity;
            Wall.SetActive(false);
            Moving = LoseTarget = false;
            Sight.transform.rotation = _startRotation;
            foreach (var target in Targets) target.ResetTarget();
        }

        private void Update()
        {
            if (!Ready) return;
            if (Time.time >= _hideAt)
            {
                Targets[0].gameObject.SetActive(false);
                _hideAt = float.PositiveInfinity;
            }
            if (Moving) Targets[0].Move(Mathf.Sin(Time.time * 2f) * 1.4f);
        }
    }
}
