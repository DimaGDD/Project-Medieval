using UnityEngine;

namespace Game.Features.MagicSystem.Data.Runes
{
    [CreateAssetMenu(fileName = "AmplifierRune", menuName = "Game/Magic/Rune/Amplifier")]
    public class AmplifierRune : RuneDefinition
    {
        [SerializeField] private AmplifierType _amplifierType;
        [SerializeField] private float _multiplier = 0.2f;
        [SerializeField] private int _flatBonus;

        public AmplifierType AmplifierType { get => _amplifierType; set => _amplifierType = value; }
        public float Multiplier { get => _multiplier; set => _multiplier = value; }
        public int FlatBonus { get => _flatBonus; set => _flatBonus = value; }

        public override RuneCategory Category => RuneCategory.Amplifier;
    }
}