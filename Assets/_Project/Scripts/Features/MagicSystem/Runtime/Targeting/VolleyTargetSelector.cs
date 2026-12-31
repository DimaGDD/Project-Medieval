using UnityEngine;

namespace Game.Features.MagicSystem.Targeting
{
    internal static class VolleyTargetSelector
    {
        // Lower load wins, then smaller angle, distance and a stable tie breaker.
        internal static bool Prefer(int load, float alignment, float distance, MagicTarget candidate,
            int bestLoad, float bestAlignment, float bestDistance, MagicTarget best)
        {
            if (!best || load != bestLoad) return load < bestLoad || !best;
            if (!Mathf.Approximately(alignment, bestAlignment)) return alignment > bestAlignment;
            if (!Mathf.Approximately(distance, bestDistance)) return distance < bestDistance;
            if (candidate.PriorityId != best.PriorityId) return candidate.PriorityId < best.PriorityId;
            return candidate.GetInstanceID() < best.GetInstanceID();
        }
    }
}
