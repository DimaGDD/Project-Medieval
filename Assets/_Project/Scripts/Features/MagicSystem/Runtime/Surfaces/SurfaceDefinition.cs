using System;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Statuses;
using UnityEngine;

namespace Game.Features.MagicSystem.Surfaces
{
    public enum SurfaceKind { Steam, Water, Fire, Oil, Ice, Poison, Light, Dark }
    [Flags] public enum Recipients { Owner = 1, Ally = 2, Enemy = 4, Neutral = 8, All = 15 }
    public enum SurfaceAction { Hold, Ignite, Heal, Damage, Movement, Resistance, Poison }

    [Serializable]
    public struct SurfaceEffect
    {
        public SurfaceAction Action;
        public Recipients Targets;
        public bool OnlyUndead, ExcludeUndead;
        public StatusDefinition Status;
        public DamageType Type;
        [Min(0)] public float Amount;
        [Range(.01f, 1)] public float Grip;

        public bool Allows(Recipients relation, MagicTag traits)
        {
            bool undead = (traits & MagicTag.Undead) != 0;
            return (Targets & relation) != 0 && (!OnlyUndead || undead) && (!ExcludeUndead || !undead);
        }

        public bool Valid => Targets != 0 && !(OnlyUndead && ExcludeUndead) && float.IsFinite(Amount) && Amount >= 0 &&
            (Action switch
            {
                SurfaceAction.Hold or SurfaceAction.Ignite or SurfaceAction.Poison => Status && Status.DefaultDuration > 0,
                SurfaceAction.Movement => Grip > 0 && Grip <= 1 && Amount <= 1,
                SurfaceAction.Resistance => Amount <= 1,
                SurfaceAction.Damage or SurfaceAction.Heal => Amount > 0,
                _ => false
            });
    }

    [CreateAssetMenu(menuName = "Game/Magic/Surface")]
    public sealed class SurfaceDefinition : ScriptableObject
    {
        public string Id;
        public SurfaceKind Kind;
        [SerializeField] private ulong _tags;
        public MagicTag Tags { get => (MagicTag)_tags | MagicTag.Surface; set => _tags = (ulong)value; }
        public float Radius = 3, Height = 1, Lifetime = 8, TickInterval = 1;
        public float ChainRange = 3, WashInterval = 1, PoisonInterval = 2;
        [Range(.01f, 1)] public float ShrinkFraction = .25f;
        public Color Tint = Color.white;
        public SurfaceView Prefab;
        public Recipients ConductTo = Recipients.All;
        public SurfaceEffect[] OnEnterEffects = Array.Empty<SurfaceEffect>();
        public SurfaceEffect[] OnTickEffects = Array.Empty<SurfaceEffect>();
        public SurfaceEffect[] OnExitEffects = Array.Empty<SurfaceEffect>();

        private static bool Period(float x) => float.IsFinite(x) && x >= .1f && Mathf.Approximately(x * 10, Mathf.Round(x * 10));
        private static bool Check(SurfaceEffect[] effects, bool enter)
        {
            if (effects == null) return false;
            foreach (var e in effects)
                if (!e.Valid || (!enter && e.Action is not (SurfaceAction.Heal or SurfaceAction.Damage))) return false;
            return true;
        }

        public bool Valid => !string.IsNullOrWhiteSpace(Id) && Enum.IsDefined(typeof(SurfaceKind), Kind) &&
            Radius > 0 && Height > 0 && ChainRange >= 0 && float.IsFinite(Radius + Height + ChainRange) &&
            Period(Lifetime) && Period(TickInterval) && Period(WashInterval) && Period(PoisonInterval) &&
            ShrinkFraction > 0 && ShrinkFraction <= 1 && Check(OnEnterEffects, true) &&
            Check(OnTickEffects, false) && Check(OnExitEffects, false);
    }
}
