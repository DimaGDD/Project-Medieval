using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Presets;

namespace Game.Features.MagicSystem.Graph
{
    public sealed class SpellCompilationResult
    {
        public bool IsSuccess { get; }
        public EffectGraph Graph { get; }
        public SpellValidationResult Validation { get; }
        public IReadOnlyList<SpellCompilationErrorCode> UnsupportedErrors { get; }

        // Cross-compatibility members for cache/result interop.
        public DeliveryNode Delivery => Graph != null ? Graph.Delivery : null;
        public IReadOnlyList<DamageNode> Damages => Graph != null ? Graph.Damages : Array.Empty<DamageNode>();
        public IReadOnlyList<StatusNode> Statuses => Graph != null ? Graph.Statuses : Array.Empty<StatusNode>();
        public IReadOnlyList<ModifierNode> Modifiers => Graph != null ? Graph.Modifiers : Array.Empty<ModifierNode>();
        public MagicTag AggregateTags => Graph != null ? Graph.AggregateTags : default;

        private SpellCompilationResult(
            bool isSuccess,
            EffectGraph graph,
            SpellValidationResult validation,
            IReadOnlyList<SpellCompilationErrorCode> unsupportedErrors)
        {
            IsSuccess = isSuccess;
            Graph = graph;
            Validation = validation;
            UnsupportedErrors = unsupportedErrors ?? new List<SpellCompilationErrorCode>().AsReadOnly();
        }

        public static SpellCompilationResult Success(EffectGraph graph)
        {
            return new SpellCompilationResult(true, graph, SpellValidationResult.Valid(), new List<SpellCompilationErrorCode>().AsReadOnly());
        }

        public static SpellCompilationResult Failure(SpellValidationResult validation)
        {
            return Failure(validation, (IReadOnlyList<SpellCompilationErrorCode>)null);
        }

        public static SpellCompilationResult Failure(SpellValidationResult validation, IReadOnlyList<SpellCompilationErrorCode> unsupportedErrors)
        {
            var errors = unsupportedErrors != null
                ? new List<SpellCompilationErrorCode>(unsupportedErrors)
                : new List<SpellCompilationErrorCode>();
            return new SpellCompilationResult(false, null, validation, errors.AsReadOnly());
        }

        public static SpellCompilationResult Failure(SpellValidationResult validation, params SpellCompilationErrorCode[] unsupportedErrors)
        {
            return Failure(validation, (IReadOnlyList<SpellCompilationErrorCode>)(unsupportedErrors ?? Array.Empty<SpellCompilationErrorCode>()));
        }

        public static implicit operator EffectGraph(SpellCompilationResult result)
        {
            return result != null ? result.Graph : null;
        }
    }
}