using System;
using System.Collections.Generic;

namespace Game.Features.MagicSystem.Presets
{
    public readonly struct SpellValidationResult
    {
        public bool IsValid { get; }
        public IReadOnlyList<SpellPresetErrorCode> Errors { get; }

        private SpellValidationResult(bool isValid, IReadOnlyList<SpellPresetErrorCode> errors)
        {
            IsValid = isValid;
            Errors = errors ?? Array.Empty<SpellPresetErrorCode>();
        }

        public static SpellValidationResult Valid()
        {
            return new SpellValidationResult(true, Array.Empty<SpellPresetErrorCode>());
        }

        public static SpellValidationResult Invalid(params SpellPresetErrorCode[] errors)
        {
            return Invalid((IEnumerable<SpellPresetErrorCode>)errors);
        }

        public static SpellValidationResult Invalid(IEnumerable<SpellPresetErrorCode> errors)
        {
            var distinct = new List<SpellPresetErrorCode>();
            var seen = new HashSet<SpellPresetErrorCode>();
            if (errors != null)
            {
                foreach (var error in errors)
                {
                    if (seen.Add(error))
                    {
                        distinct.Add(error);
                    }
                }
            }
            return new SpellValidationResult(distinct.Count == 0, distinct);
        }
    }
}
