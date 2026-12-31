using System;
using System.Collections.Generic;
using System.Linq;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Presets;
using Game.Features.MagicSystem.Statuses;

namespace Game.Features.MagicSystem.Graph
{
    public static class SpellCompiler
    {
        public static SpellCompilationResult Compile(SpellPreset preset)
        {
            if (preset == null)
            {
                throw new ArgumentNullException(nameof(preset));
            }
            var assembly = new SpellAssembly(preset);
            return Compile(assembly);
        }

        public static SpellCompilationResult Compile(SpellAssembly assembly)
        {
            if (assembly == null)
            {
                throw new ArgumentNullException(nameof(assembly));
            }

            var validation = assembly.Validate();
            if (!validation.IsValid)
            {
                return SpellCompilationResult.Failure(validation);
            }

            var runes = assembly.Runes;
            FormRune form = null;
            ElementRune element = null;
            var modifiers = new List<ModifierRune>();
            var amplifiers = new List<AmplifierRune>();

            for (int i = 0; i < runes.Count; i++)
            {
                var rune = runes[i];
                if (rune is FormRune f) form = f;
                else if (rune is ElementRune e) element = e;
                else if (rune is ModifierRune m) modifiers.Add(m);
                else if (rune is AmplifierRune a) amplifiers.Add(a);
            }

            var errors = new List<SpellCompilationErrorCode>();

            // Form support + validity.
            if (form == null)
            {
                // Should not happen after validation, but guard.
                errors.Add(SpellCompilationErrorCode.InvalidForm);
            }
            else
            {
                if (form.DeliveryType != DeliveryType.Projectile)
                {
                    errors.Add(SpellCompilationErrorCode.UnsupportedForm);
                }
                if (form.BaseProjectileCount < 1)
                {
                    errors.Add(SpellCompilationErrorCode.InvalidForm);
                }
                if (!IsFinite(form.BaseSpeed) || form.BaseSpeed <= 0f)
                {
                    errors.Add(SpellCompilationErrorCode.InvalidForm);
                }
                if (!IsFinite(form.BaseRange) || form.BaseRange <= 0f)
                {
                    errors.Add(SpellCompilationErrorCode.InvalidForm);
                }
                if (!IsFinite(form.BaseRadius) || form.BaseRadius < 0f)
                {
                    errors.Add(SpellCompilationErrorCode.InvalidForm);
                }
                if (!IsFinite(form.BaseDuration) || form.BaseDuration < 0f)
                {
                    errors.Add(SpellCompilationErrorCode.InvalidForm);
                }
            }

            // Element validity.
            if (element == null)
            {
                errors.Add(SpellCompilationErrorCode.InvalidElement);
            }
            else
            {
                if (!IsFinite(element.BaseDamage) || element.BaseDamage < 0f)
                {
                    errors.Add(SpellCompilationErrorCode.InvalidElement);
                }
                if (element.OnHitStatus != null && element.StatusStacks < 1)
                {
                    errors.Add(SpellCompilationErrorCode.InvalidElement);
                }
            }

            // Modifiers.
            for (int i = 0; i < modifiers.Count; i++)
            {
                var mod = modifiers[i];
                if (mod.ModifierType != ModifierType.Split && mod.ModifierType != ModifierType.Homing)
                {
                    errors.Add(SpellCompilationErrorCode.UnsupportedModifier);
                    continue;
                }
                if (mod.ModifierType == ModifierType.Split)
                {
                    if (!IsFinite(mod.Value))
                    {
                        errors.Add(SpellCompilationErrorCode.InvalidModifier);
                        continue;
                    }
                    if (mod.Value < 2f || mod.Value > 10f || mod.Value != MathF.Truncate(mod.Value))
                    {
                        errors.Add(SpellCompilationErrorCode.InvalidModifier);
                    }
                }
                if (mod.ModifierType == ModifierType.Homing)
                {
                    if (!IsFinite(mod.Value) || mod.Value <= 0f)
                    {
                        errors.Add(SpellCompilationErrorCode.InvalidModifier);
                    }
                }
            }

            // Amplifiers.
            for (int i = 0; i < amplifiers.Count; i++)
            {
                var amp = amplifiers[i];
                if (amp.AmplifierType != AmplifierType.Damage)
                {
                    errors.Add(SpellCompilationErrorCode.UnsupportedAmplifier);
                    continue;
                }
                if (!IsFinite(amp.Multiplier))
                {
                    errors.Add(SpellCompilationErrorCode.InvalidAmplifier);
                }
            }

            var distinctErrors = errors.Distinct().ToList();
            if (distinctErrors.Count > 0)
            {
                return SpellCompilationResult.Failure(validation, distinctErrors);
            }

            // Build delivery.
            int projectileCount = form.BaseProjectileCount;
            var modifierNodes = new List<ModifierNode>();
            // Need modifiers in rune order, not separated list? modifiers list built in rune order already.
            for (int i = 0; i < modifiers.Count; i++)
            {
                var mod = modifiers[i];
                if (mod.ModifierType == ModifierType.Split)
                {
                    projectileCount = (int)mod.Value;
                    modifierNodes.Add(new ModifierNode(ModifierType.Split, mod.Value));
                }
                else if (mod.ModifierType == ModifierType.Homing)
                {
                    modifierNodes.Add(new ModifierNode(ModifierType.Homing, mod.Value));
                }
            }

            // Compute damage amount.
            float damageAmount = element.BaseDamage;
            for (int i = 0; i < amplifiers.Count; i++)
            {
                var amp = amplifiers[i];
                float sum = damageAmount + amp.FlatBonus;
                if (!IsFinite(sum))
                {
                    return SpellCompilationResult.Failure(validation, SpellCompilationErrorCode.InvalidAmplifier);
                }
                float factor = 1f + amp.Multiplier;
                if (!IsFinite(factor))
                {
                    return SpellCompilationResult.Failure(validation, SpellCompilationErrorCode.InvalidAmplifier);
                }
                float product = sum * factor;
                if (!IsFinite(product))
                {
                    return SpellCompilationResult.Failure(validation, SpellCompilationErrorCode.InvalidAmplifier);
                }
                damageAmount = MathF.Max(0f, product);
                if (!IsFinite(damageAmount))
                {
                    return SpellCompilationResult.Failure(validation, SpellCompilationErrorCode.InvalidAmplifier);
                }
            }

            var delivery = new DeliveryNode(
                DeliveryType.Projectile,
                form.BaseSpeed,
                form.BaseRange,
                form.BaseRadius,
                form.BaseDuration,
                projectileCount);

            var damages = new List<DamageNode>
            {
                new DamageNode(element.DamageType, damageAmount)
            };

            var statuses = new List<StatusNode>();
            if (element.OnHitStatus != null)
            {
                statuses.Add(new StatusNode(element.OnHitStatus, element.StatusStacks));
            }

            // Aggregate tags.
            MagicTag aggregate = MagicTag.None;
            for (int i = 0; i < runes.Count; i++)
            {
                aggregate |= runes[i].Tags;
            }
            if (element.OnHitStatus != null)
            {
                aggregate |= element.OnHitStatus.Tags;
            }

            var graph = new EffectGraph(delivery, damages, statuses, modifierNodes, aggregate);
            return SpellCompilationResult.Success(graph);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
