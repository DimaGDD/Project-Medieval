using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.Execution
{
    // One instance per caster, never per projectile.
    public sealed class CasterStatusSource : IStatusSource
    {
        private readonly IDamageSource _caster;
        public CasterStatusSource(IDamageSource caster) => _caster = caster;
        public IDamageSource Caster => _caster;
        public GameObject SourceObject => _caster.SourceObject;
        public MagicTag SourceTags => _caster.Tags;
    }

    public interface IAimSource { bool TryGetRay(out Ray ray); }

    public readonly struct CastContext
    {
        public readonly IDamageSource Caster;
        public readonly IStatusSource StatusSource;
        public readonly Vector3 Origin;
        public readonly Vector3 Direction;
        public readonly int? TargetId;
        public readonly IAimSource Aim;
        // Step 13 will consume the snapshot. DamageNode already includes rune bonuses.
        public readonly CastStats Stats;

        public CastContext(IDamageSource caster, Vector3 origin, Vector3 direction,
            IStatusSource statusSource = null, int? targetId = null, CastStats? stats = null, IAimSource aim = null)
        {
            Caster = caster;
            StatusSource = statusSource ?? caster as IStatusSource;
            Origin = origin;
            Direction = direction;
            TargetId = targetId;
            Aim = aim;
            Stats = stats ?? new CastStats(1f, 1f, 1f, 0);
        }
    }

    public readonly struct CastStats
    {
        public readonly float DamageMultiplier, RadiusMultiplier, DurationMultiplier;
        public readonly int ExtraProjectiles;

        public CastStats(float damageMultiplier, float radiusMultiplier, float durationMultiplier, int extraProjectiles)
        {
            DamageMultiplier = damageMultiplier;
            RadiusMultiplier = radiusMultiplier;
            DurationMultiplier = durationMultiplier;
            ExtraProjectiles = extraProjectiles;
        }
    }
}
