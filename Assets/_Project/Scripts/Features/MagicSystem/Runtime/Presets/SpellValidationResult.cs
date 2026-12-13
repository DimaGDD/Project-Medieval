using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Game.Features.MagicSystem.Presets
{
    public readonly struct SpellValidationResult
    {
        private readonly bool _isValid;
        private readonly ReadOnlyCollection<SpellPresetErrorCode> _errors;

        public bool IsValid => _isValid;

        public IReadOnlyList<SpellPresetErrorCode> Errors =>
            _errors ?? new List<SpellPresetErrorCode>().AsReadOnly();

        private SpellValidationResult(bool isValid, IEnumerable<SpellPresetErrorCode> errors)
        {
            _isValid = isValid;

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

            _errors = distinct.AsReadOnly();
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
            return new SpellValidationResult(false, errors);
        }
    }
}
