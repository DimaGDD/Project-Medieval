using System;
using System.Collections.Generic;
using Game.Features.MagicSystem.Data.Runes;

namespace Game.Features.MagicSystem.Presets
{
    public class SpellAssembly
    {
        private readonly List<RuneDefinition> _runes = new List<RuneDefinition>();
        private int _version;

        public int Version => _version;

        public IReadOnlyList<RuneDefinition> Runes => _runes.AsReadOnly();

        public SpellAssembly()
        {
        }

        public SpellAssembly(IEnumerable<RuneDefinition> runes)
        {
            if (runes == null)
            {
                throw new ArgumentNullException(nameof(runes));
            }
            foreach (var rune in runes)
            {
                _runes.Add(rune);
            }
        }

        public SpellAssembly(SpellPreset preset)
        {
            if (preset == null)
            {
                throw new ArgumentNullException(nameof(preset));
            }
            foreach (var rune in preset.Runes)
            {
                _runes.Add(rune);
            }
        }

        public SpellValidationResult Validate()
        {
            return SpellPresetValidator.Validate(Runes);
        }

        public bool TryAddRune(RuneDefinition rune)
        {
            if (rune == null)
            {
                return false;
            }
            if (_runes.Count >= 5)
            {
                return false;
            }

            var prospective = new List<RuneDefinition>(_runes);
            prospective.Add(rune);
            if (ViolatesDuplicatePolicy(prospective))
            {
                return false;
            }

            _runes.Add(rune);
            _version++;
            return true;
        }

        public bool TryReplaceRune(int index, RuneDefinition rune)
        {
            if (rune == null)
            {
                return false;
            }
            if (index < 0 || index >= _runes.Count)
            {
                return false;
            }

            if (ReferenceEquals(_runes[index], rune))
            {
                return true;
            }

            var prospective = new List<RuneDefinition>(_runes);
            prospective[index] = rune;
            if (ViolatesDuplicatePolicy(prospective))
            {
                return false;
            }

            _runes[index] = rune;
            _version++;
            return true;
        }

        public bool TryRemoveRune(int index)
        {
            if (index < 0 || index >= _runes.Count)
            {
                return false;
            }

            _runes.RemoveAt(index);
            _version++;
            return true;
        }

        private static bool ViolatesDuplicatePolicy(IReadOnlyList<RuneDefinition> runes)
        {
            for (int i = 0; i < runes.Count; i++)
            {
                var a = runes[i];
                if (a == null) continue;
                int count = 0;
                for (int j = 0; j < runes.Count; j++)
                {
                    if (runes[j] != null && ReferenceEquals(runes[j], a))
                    {
                        count++;
                    }
                }
                bool isAmp = a.Category == RuneCategory.Amplifier;
                int limit = isAmp ? 2 : 1;
                if (count > limit)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
