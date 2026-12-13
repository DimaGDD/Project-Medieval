using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Features.MagicSystem.Data.Runes;

namespace Game.Features.MagicSystem.Presets
{
    public static class SpellPresetValidator
    {
        public static SpellValidationResult Validate(IReadOnlyList<RuneDefinition> runes)
        {
            var errors = new List<SpellPresetErrorCode>();

            if (runes == null)
            {
                runes = Array.Empty<RuneDefinition>();
            }

            // 1. No null entries (including destroyed UnityEngine.Object instances).
            bool hasNull = false;
            for (int i = 0; i < runes.Count; i++)
            {
                if (runes[i] == null)
                {
                    hasNull = true;
                    break;
                }
            }
            if (hasNull)
            {
                errors.Add(SpellPresetErrorCode.NullRune);
            }

            // 2. Total rune count is 2..5.
            if (runes.Count < 2)
            {
                errors.Add(SpellPresetErrorCode.TooFewRunes);
            }
            else if (runes.Count > 5)
            {
                errors.Add(SpellPresetErrorCode.TooManyRunes);
            }

            // Count forms/elements and modifier+amplifier.
            int formCount = 0;
            int elementCount = 0;
            int modAmpCount = 0;
            for (int i = 0; i < runes.Count; i++)
            {
                var rune = runes[i];
                if (rune == null) continue;
                switch (rune.Category)
                {
                    case RuneCategory.Form:
                        formCount++;
                        break;
                    case RuneCategory.Element:
                        elementCount++;
                        break;
                    case RuneCategory.Modifier:
                    case RuneCategory.Amplifier:
                        modAmpCount++;
                        break;
                }
            }

            // 3. Exactly one FormRune.
            if (formCount == 0)
            {
                errors.Add(SpellPresetErrorCode.MissingForm);
            }
            else if (formCount > 1)
            {
                errors.Add(SpellPresetErrorCode.MultipleForms);
            }

            // 4. Exactly one ElementRune.
            if (elementCount == 0)
            {
                errors.Add(SpellPresetErrorCode.MissingElement);
            }
            else if (elementCount > 1)
            {
                errors.Add(SpellPresetErrorCode.MultipleElements);
            }

            // 5. At most 3 runes whose category is Modifier or Amplifier.
            if (modAmpCount > 3)
            {
                errors.Add(SpellPresetErrorCode.TooManyModifiersAndAmplifiers);
            }

            // 6. Duplicate asset policy.
            bool duplicateNonAmp = false;
            bool ampLimitExceeded = false;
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
                    if (isAmp)
                    {
                        ampLimitExceeded = true;
                    }
                    else
                    {
                        duplicateNonAmp = true;
                    }
                }
            }
            if (duplicateNonAmp)
            {
                errors.Add(SpellPresetErrorCode.DuplicateRune);
            }
            if (ampLimitExceeded)
            {
                errors.Add(SpellPresetErrorCode.AmplifierDuplicateLimitExceeded);
            }

            // Distinct (already mostly distinct, but guard).
            var distinct = new List<SpellPresetErrorCode>();
            var seen = new HashSet<SpellPresetErrorCode>();
            foreach (var e in errors)
            {
                if (seen.Add(e)) distinct.Add(e);
            }

            if (distinct.Count == 0)
            {
                return SpellValidationResult.Valid();
            }
            return SpellValidationResult.Invalid(distinct);
        }
    }
}
