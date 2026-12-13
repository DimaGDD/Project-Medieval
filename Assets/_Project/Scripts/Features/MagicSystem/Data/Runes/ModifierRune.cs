using UnityEngine;

namespace Game.Features.MagicSystem.Data.Runes
{
    [CreateAssetMenu(fileName = "ModifierRune", menuName = "Game/Magic/Rune/Modifier")]
    public class ModifierRune : RuneDefinition
    {
        [SerializeField] private ModifierType _modifierType;
        [SerializeField] private float _value;

        public ModifierType ModifierType { get => _modifierType; set => _modifierType = value; }
        public float Value { get => _value; set => _value = value; }

        public override RuneCategory Category => RuneCategory.Modifier;
    }
}