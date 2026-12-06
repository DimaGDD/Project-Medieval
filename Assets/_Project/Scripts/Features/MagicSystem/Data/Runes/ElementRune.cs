using UnityEngine;
using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Statuses;

namespace Game.Features.MagicSystem.Data.Runes
{
    [CreateAssetMenu(fileName = "ElementRune", menuName = "Game/Magic/Rune/Element")]
    public class ElementRune : RuneDefinition
    {
        [SerializeField] private DamageType _damageType;
        [SerializeField] private float _baseDamage;
        [SerializeField] private StatusDefinition _onHitStatus;
        [SerializeField] private int _statusStacks = 1;

        public DamageType DamageType { get => _damageType; set => _damageType = value; }
        public float BaseDamage { get => _baseDamage; set => _baseDamage = value; }
        public StatusDefinition OnHitStatus { get => _onHitStatus; set => _onHitStatus = value; }
        public int StatusStacks { get => _statusStacks; set => _statusStacks = value; }

        public override RuneCategory Category => RuneCategory.Element;
    }
}