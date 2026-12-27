using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "MurlocConfig", menuName = "Enemies/Murloc Config")]
public class MurlocConfig : EnemyConfig
{
    [Header("Ram")]
    public float StunFromRamDuration;

    [Header("Basic Attack: Acid Spit")]
    [FormerlySerializedAs("FirstAcidSpitSize")] public float FirstSpitSize;
    [FormerlySerializedAs("EndOfSpitDelay")] public float SpitHoldTime;
    public float DelayBetweenSpits;
    [FormerlySerializedAs("SecondAcidSpitSize")] public float SecondSpitSize;
    public float SecondSpitDuration;

    [Header("Special Attack: Acid Ball")]
    public float SpecialAttackSpeed;
}
