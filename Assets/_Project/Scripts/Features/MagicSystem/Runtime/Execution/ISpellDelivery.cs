using Game.Features.MagicSystem.Graph;

namespace Game.Features.MagicSystem.Execution
{
    public interface ISpellDelivery
    {
        void Launch(EffectGraph graph, in CastContext context);
    }
}
