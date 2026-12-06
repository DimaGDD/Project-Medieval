using System.Collections.Generic;
using UnityEngine;
using Game.Features.MagicSystem.Data.Runes;

namespace Game.Features.MagicSystem.Presets
{
    [CreateAssetMenu(fileName = "SpellPreset", menuName = "Game/Magic/Spell Preset")]
    public class SpellPreset : ScriptableObject
    {
        [SerializeField] private string _id = string.Empty;
        [SerializeField] private string _displayName = string.Empty;
        [SerializeField] private List<RuneDefinition> _runes = new List<RuneDefinition>();

        public string Id => _id;
        public string DisplayName => _displayName;

        public IReadOnlyList<RuneDefinition> Runes
        {
            get
            {
                if (_runes == null)
                {
                    _runes = new List<RuneDefinition>();
                }
                return _runes.AsReadOnly();
            }
        }

        public SpellValidationResult Validate()
        {
            return SpellPresetValidator.Validate(Runes);
        }
    }
}
