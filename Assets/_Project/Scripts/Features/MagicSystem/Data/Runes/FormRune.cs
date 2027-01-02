using UnityEngine;

namespace Game.Features.MagicSystem.Data.Runes
{
    [CreateAssetMenu(fileName = "FormRune", menuName = "Game/Magic/Rune/Form")]
    public class FormRune : RuneDefinition
    {
        [SerializeField] private DeliveryType _deliveryType;
        [SerializeField] private float _baseSpeed;
        [SerializeField] private float _baseRange;
        [SerializeField] private float _baseRadius;
        [SerializeField] private float _baseDuration;
        [SerializeField] private int _baseProjectileCount = 1;

        [field: SerializeField] public float BaseImpulseForce { get; set; }
        [field: SerializeField] public float BaseAbsorb { get; set; }

        public DeliveryType DeliveryType { get => _deliveryType; set => _deliveryType = value; }
        public float BaseSpeed { get => _baseSpeed; set => _baseSpeed = value; }
        public float BaseRange { get => _baseRange; set => _baseRange = value; }
        public float BaseRadius { get => _baseRadius; set => _baseRadius = value; }
        public float BaseDuration { get => _baseDuration; set => _baseDuration = value; }
        public int BaseProjectileCount { get => _baseProjectileCount; set => _baseProjectileCount = value; }

        public override RuneCategory Category => RuneCategory.Form;
    }
}