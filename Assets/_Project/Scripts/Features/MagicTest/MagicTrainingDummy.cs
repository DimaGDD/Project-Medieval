using System;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Presentation;
using Game.Features.MagicSystem.Reactions;
using Game.Features.MagicSystem.Statuses;
using Game.Features.MagicSystem.Targeting;
using UnityEngine;

namespace Game.Features.MagicTest
{
    [RequireComponent(typeof(StatusController), typeof(MagicTarget), typeof(BurnView))]
    public sealed class MagicTrainingDummy : MonoBehaviour, IDamageable, ICombatTarget, IHealable, IResistancePenalty
    {
        public const int MaxHealth = 200;
        public float Health { get; private set; } = MaxHealth;
        public event Action<DamageContext, DamageResult> OnHit;
        public bool LogDamage = true;
        public StatusDefinition Wet, Blind;
        public Faction Team = Faction.Enemy;
        public bool Undead;
        public Faction Faction => Team;
        public MagicTag Traits => Undead ? MagicTag.Undead : MagicTag.None;
        public bool IsDead => Health <= 0;
        public float ResistancePenalty { get; set; }
        public StatusDefinition Poison;
        public int PoisonStacks => _statuses ? _statuses.GetStacks(Poison) : 0;
        public bool IsWet => _statuses && _statuses.HasStatus(Wet);
        public bool IsBlind => _statuses && _statuses.HasStatus(Blind);

        public void Soak(IStatusSource source)
        {
            if (isActiveAndEnabled && Health > 0) _statuses.ApplyStatus(Wet, source);
        }

        public void Heal(float amount)
        {
            if (!IsDead && amount > 0) Health = Mathf.Min(MaxHealth, Health + amount);
        }
        public BurnView View { get; private set; }
        private Vector3 _home;
        private Collider _body;
        private MagicTarget _target;
        private StatusController _statuses;

        private void Awake()
        {
            _home = transform.position;
            _body = GetComponent<Collider>();
            _target = GetComponent<MagicTarget>();
            _statuses = GetComponent<StatusController>();
            View = GetComponent<BurnView>();
        }

        public DamageResult TakeDamage(DamageContext context)
        {
            if (Health <= 0) return default;
            float amount = Mathf.Max(context.BaseAmount, 0);
            if (amount > 0 && TryGetComponent<IDamageAbsorber>(out var barrier))
                amount = barrier.Absorb(amount);
            amount = Mathf.Min(amount, Health);
            Health -= amount;
            var result = new DamageResult { FinalDamage = amount, Killed = Health <= 0 };
            if (result.Killed) _target.Alive = _body.enabled = false;
            OnHit?.Invoke(context, result);
            return result;
        }

        private void OnEnable() => OnHit += Report;
        private void OnDisable() => OnHit -= Report;

        private void Report(DamageContext hit, DamageResult result)
        {
            if (!LogDamage) return;
            Debug.Log($"[{name}] {hit.Source?.SourceObject?.name} / {hit.Type} " +
                $"DamageResult FinalDamage={result.FinalDamage} Killed={result.Killed} HP={Health}", this);
        }

        private void LateUpdate()
        {
            if (Health <= 0 && _statuses.HasStatus(View.Burn)) _statuses.RemoveStatus(View.Burn);
        }

        public void Move(float offset) => transform.position = _home + Vector3.right * offset;

        public void ResetTarget()
        {
            gameObject.SetActive(true);
            if (TryGetComponent<ReactionReceiver>(out var reactions)) reactions.ResetState();
            Team = Faction.Enemy;
            Undead = false;
            ResistancePenalty = 0;
            _statuses.RemoveStatus(Poison);
            _statuses.RemoveStatus(Wet);
            _statuses.RemoveStatus(Blind);
            _statuses.RemoveStatus(View.Burn);
            Health = MaxHealth;
            _target.Alive = _body.enabled = true;
            Move(0);
        }
    }
}
