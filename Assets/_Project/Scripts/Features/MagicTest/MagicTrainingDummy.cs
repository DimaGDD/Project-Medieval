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
    public sealed class MagicTrainingDummy : MonoBehaviour, IDamageable, ISurfaceRequestSink
    {
        public const int MaxHealth = 200;
        public float Health { get; private set; } = MaxHealth;
        public event Action<DamageContext, DamageResult> OnHit;
        public bool LogDamage = true;
        public StatusDefinition Wet, Blind;
        public int SteamRequests { get; private set; }
        public bool IsWet => _statuses && _statuses.HasStatus(Wet);
        public bool IsBlind => _statuses && _statuses.HasStatus(Blind);

        public void Soak(IStatusSource source)
        {
            if (isActiveAndEnabled && Health > 0) _statuses.ApplyStatus(Wet, source);
        }

        public void Request(in SurfaceRequest request)
        {
            if (request.Id == "Steam") SteamRequests++;
            if (LogDamage) Debug.Log($"[{name}] Surface request {request.Id} at {request.Position}", this);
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
            float amount = Mathf.Clamp(context.BaseAmount, 0, Health);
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
            bool tick = (hit.Tags & MagicTag.Projectile) == 0;
            Debug.Log($"[{name}] {hit.Source?.SourceObject?.name} / {(tick ? "Burn" : "Fire")} " +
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
            SteamRequests = 0;
            _statuses.RemoveStatus(Wet);
            _statuses.RemoveStatus(Blind);
            _statuses.RemoveStatus(View.Burn);
            Health = MaxHealth;
            _target.Alive = _body.enabled = true;
            Move(0);
        }
    }
}
