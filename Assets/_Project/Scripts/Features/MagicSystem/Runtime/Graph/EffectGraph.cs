using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Presets;

namespace Game.Features.MagicSystem.Graph
{
    public sealed class EffectGraph
    {
        private readonly ReadOnlyCollection<DamageNode> _damages;
        private readonly ReadOnlyCollection<StatusNode> _statuses;
        private readonly ReadOnlyCollection<ModifierNode> _modifiers;

        public DeliveryNode Delivery { get; }

        public IReadOnlyList<DamageNode> Damages => _damages;

        public IReadOnlyList<StatusNode> Statuses => _statuses;

        public IReadOnlyList<ModifierNode> Modifiers => _modifiers;

        public MagicTag AggregateTags { get; }

        // Cross-compatibility members for cache/result interop.
        public bool IsSuccess => true;
        public SpellValidationResult Validation => SpellValidationResult.Valid();
        public IReadOnlyList<SpellCompilationErrorCode> UnsupportedErrors => Array.Empty<SpellCompilationErrorCode>();
        public EffectGraph Graph => this;

        public EffectGraph(
            DeliveryNode delivery,
            IEnumerable<DamageNode> damages,
            IEnumerable<StatusNode> statuses,
            IEnumerable<ModifierNode> modifiers,
            MagicTag aggregateTags)
        {
            Delivery = delivery;
            _damages = new ReadOnlyCollection<DamageNode>(damages != null ? new List<DamageNode>(damages) : new List<DamageNode>());
            _statuses = new ReadOnlyCollection<StatusNode>(statuses != null ? new List<StatusNode>(statuses) : new List<StatusNode>());
            _modifiers = new ReadOnlyCollection<ModifierNode>(modifiers != null ? new List<ModifierNode>(modifiers) : new List<ModifierNode>());
            AggregateTags = aggregateTags;
        }

        public static implicit operator SpellCompilationResult(EffectGraph graph)
        {
            return graph == null
                ? SpellCompilationResult.Failure(SpellValidationResult.Invalid())
                : SpellCompilationResult.Success(graph);
        }
    }
}