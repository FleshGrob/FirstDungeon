using System.Collections;
using FirstDungeon.Scripts.PlayerScripts;
using UnityEngine;

public class Mushroom : Enemy
{
    [SerializeField] MushroomConfig _config;
    [SerializeField] GameObject _basicAttackPrefab;

    public bool IsUnderground { get; private set; }
    
    public override EnemyConfig Config => _config;
    Vector2 AttackPosition => (Vector2)transform.position + Facing * _config.BasicAttackRange;
    

    public override void BasicAttack()
    {
        StartActing(BasicAttackRoutine());
    }

    IEnumerator BasicAttackRoutine()
    {
        try
        {
            IsActing = true;
            Root();
            CastTimeLeft = _config.BasicAttackCastTime;

            while (CastTimeLeft > 0)
            {
                CastTimeLeft -= Time.deltaTime;
                SetFacing((Vector2)Player.Instance.Transform.position - (Vector2)transform.position);
                yield return null;
            }
            Instantiate(_basicAttackPrefab, AttackPosition, Quaternion.identity);
        }
        finally
        {
            IsActing = false;
            UnRoot();
        }
    }

    public override void SpecialAttack()
    {
        
    }

    public override void Defense()
    {
        StartActing(DefenseRoutine());
    }

    IEnumerator DefenseRoutine()
    {
        try
        {
            _col.enabled = false;
            IsActing = true;
            Root();
            IsUnderground = true;

            yield return new WaitForSeconds(_config.DefenseDuration);
        }

        finally
        {
            _col.enabled = true;
            IsActing = false;
            UnRoot();
            IsUnderground = false;
        }
    }
}
