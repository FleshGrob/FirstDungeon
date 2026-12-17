using UnityEngine;

[CreateAssetMenu(fileName = "MushroomConfig", menuName = "Enemies/Mushroom Config")]
public class MushroomConfig : EnemyConfig
{
    [Header("Defense")]
    public float DefenseDuration;

    [Header("Special Attack")]
    public float SpecialAttackSpeed;
}
