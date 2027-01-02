namespace Game.Features.Core.Combat
{
    public interface IDamageAbsorber
    {
        // Returns the portion that still reaches health.
        float Absorb(float incoming);
    }
}
