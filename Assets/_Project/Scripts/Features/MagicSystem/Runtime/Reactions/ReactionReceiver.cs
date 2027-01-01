using System.Collections.Generic;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.Reactions
{
    [DisallowMultipleComponent, RequireComponent(typeof(StatusController))]
    public sealed class ReactionReceiver : MonoBehaviour
    {
        public ReactionRuleLibrary Library;
        [SerializeField] private MonoBehaviour _surfaceSink, _vfxSink;
        public ISurfaceRequestSink Surfaces { get; set; }
        public IReactionVfxSink Visuals { get; set; }

        private const int ChainLimit = 32;
        private readonly ReactionSystem _system = new();
        private readonly Queue<ReactionContext> _pending = new();
        private readonly HashSet<ReactionRule> _seen = new();
        private StatusController _statuses;
        private IDamageable _target;
        private bool _executing;

        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            _statuses = GetComponent<StatusController>();
            _target = GetComponent<IDamageable>();
            Surfaces ??= _surfaceSink as ISurfaceRequestSink ?? GetComponent<ISurfaceRequestSink>();
            Visuals ??= _vfxSink as IReactionVfxSink ?? GetComponent<IReactionVfxSink>();
            _statuses.OnStatusApplied += Applied;
            if (_target != null) _target.OnHit += Hit;
        }

        private void Start()
        {
            if (!Library || Surfaces != null) return;
            foreach (var rule in Library.Rules)
                if (rule && rule.Outcomes != null && System.Array.Exists(rule.Outcomes, e => e.Action == ReactionAction.CreateSurface))
                {
                    Debug.LogWarning("ReactionReceiver has no surface request sink.", this);
                    break;
                }
        }

        private void OnDisable()
        {
            if (_statuses) _statuses.OnStatusApplied -= Applied;
            if (_target != null) _target.OnHit -= Hit;
            ResetState();
        }

        public void ResetState()
        {
            _system.Reset();
            _pending.Clear();
            _seen.Clear();
        }

        private void Hit(DamageContext hit, DamageResult result)
        {
            if (!Library || !(result.FinalDamage > 0) || result.WasDodged || result.Killed) return;
            Check(hit.Tags, _statuses.GetAggregateTags(), hit.Source, hit.Source as IStatusSource, hit.StatusFilter);
        }

        private void Applied(StatusInstance incoming)
        {
            if (!Library) return;
            var others = TagMask.None;
            var active = _statuses.ActiveStatuses;
            bool present = false;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] == incoming) present = true;
                else others = others.Add(active[i].Definition.Tags);
            }
            if (!present) return;
            var source = incoming.Source is CasterStatusSource adapter ? adapter.Caster : incoming.Source as IDamageSource;
            Check(incoming.Definition.Tags, others, source, incoming.Source, null);
        }

        private void Check(TagMask incoming, TagMask target, IDamageSource source, IStatusSource statusSource,
            IHitStatusFilter filter)
        {
            var rule = ReactionSystem.Select(Library, incoming, target);
            if (!rule || _seen.Contains(rule)) return;
            if (_seen.Count >= ChainLimit)
            {
                Debug.LogWarning("Reaction chain limit reached.", this);
                return;
            }
            _seen.Add(rule);
            var context = new ReactionContext(rule, _system.Begin(rule, Time.timeAsDouble), source, statusSource, transform.position);
            ReactionOutcomeExecutor.Filter(context, filter);
            _pending.Enqueue(context);
            if (_executing) return;
            _executing = true;
            try
            {
                while (_pending.Count > 0 && isActiveAndEnabled)
                    ReactionOutcomeExecutor.Execute(_pending.Dequeue(), _statuses, _target, Surfaces, Visuals);
            }
            finally
            {
                _executing = false;
                _seen.Clear();
                _pending.Clear();
            }
        }
    }
}
