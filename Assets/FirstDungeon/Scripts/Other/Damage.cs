public struct Damage
{
    public enum Type
    {
        Normal,
        Trap,
        GroundHazard,
        Bog,
        Ground,
        Melee,
        Ram
    }

    public int Amount;
    public float StunDuration;
    public Type DamageType;
}
