using Game.Features.Core.Tags;

namespace Game.Features.Core.Combat
{
    public interface ICombatTarget
    {
        Faction Faction { get; }
        MagicTag Traits { get; }
        bool IsDead { get; }
    }

    public interface IHealable { void Heal(float amount); }
    public interface ITerrainMovement { void SetTerrain(float speedFactor, float grip); }
    public interface IResistancePenalty { float ResistancePenalty { get; set; } }
}
