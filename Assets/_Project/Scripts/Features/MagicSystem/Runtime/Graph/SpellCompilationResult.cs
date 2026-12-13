using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Game.Features.MagicSystem.Presets;

namespace Game.Features.MagicSystem.Graph
{
    public sealed class SpellCompilationResult
    {
        public bool IsSuccess { get; }
        public EffectGraph Graph { get; }
        public SpellValidationResult Validation { get; }
        public IReadOnlyList<SpellCompilationErrorCode> UnsupportedErrors { get; }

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
            if (graph == null)
            {
                throw new ArgumentNullException(nameof(graph));
            }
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
    }
}