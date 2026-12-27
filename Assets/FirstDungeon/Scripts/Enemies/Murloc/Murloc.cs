using System;
using System.Collections;
using FirstDungeon.Scripts.PlayerScripts;
using UnityEngine;

public class Murloc : Enemy
{
    [SerializeField] MurlocConfig _config;
    [SerializeField] GameObject _acidSpit;
    [SerializeField] HomingProjectile _acidBall;
    [SerializeField] float _spawnProjectileOffset;
    
    float _stunTimer;
    
    public override EnemyConfig Config => _config;
    Vector2 DirectionToPlayer => ((Vector2)Player.Instance.Transform.position - (Vector2)transform.position).normalized;
    
    
    protected override void Update()
    {
        _stunTimer -= Time.deltaTime;
        if (IsStunned && _stunTimer <= 0) SetStunned(false);
        
        base.Update();
    }
    
    
    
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
            float attackDurationLeft = _config.BasicAttackDuration;
            
            while (CastTimeLeft > 0)
            {
                CastTimeLeft -= Time.deltaTime;
                SetFacing(DirectionToPlayer);
                yield return null;
            }
            
            _acidSpit.transform.right = Facing;
            _acidSpit.SetActive(true);

            float currentSize = 0;
            float sizePerFrame;
            
            while (attackDurationLeft > 0)
            {
                attackDurationLeft -= Time.deltaTime;

                sizePerFrame = Time.deltaTime / _config.BasicAttackDuration * _config.FirstSpitSize;
                currentSize += sizePerFrame;
                
                _acidSpit.transform.localScale = new Vector3(currentSize, currentSize, 1);
                
                yield return null;
            }
            yield return new WaitForSeconds(_config.SpitHoldTime);
            
            _acidSpit.transform.localScale = new Vector3(0, 0, 1);
            currentSize = 0;
            yield return new WaitForSeconds(_config.DelayBetweenSpits);
            
            attackDurationLeft = _config.SecondSpitDuration;
            
            while (attackDurationLeft > 0)
            {
                attackDurationLeft -= Time.deltaTime;

                sizePerFrame = Time.deltaTime / _config.SecondSpitDuration * _config.SecondSpitSize;
                currentSize += sizePerFrame;
                
                _acidSpit.transform.localScale = new Vector3(currentSize, currentSize, 1);
                
                yield return null;
            }
            yield return new WaitForSeconds(_config.SpitHoldTime);
            
        }
        
        finally 
        {
            _acidSpit.transform.localScale = new Vector3(0, 0, 1);
            _acidSpit.SetActive(false);
            IsActing = false;
            UnRoot();
        }
    }

    public override void SpecialAttack()
    {
        StartActing(SpecialAttackRoutine());
    }

    IEnumerator SpecialAttackRoutine()
    {
        try
        {
            IsActing = true;
            Root();
            
            CastTimeLeft = _config.SpecialAttackCastTime;
            
            while (CastTimeLeft > 0)
            {
                CastTimeLeft -= Time.deltaTime;
                SetFacing(DirectionToPlayer);
                yield return null;
            }
            
            HomingProjectile acidBall = Instantiate(_acidBall, (Vector2)transform.position + DirectionToPlayer * _spawnProjectileOffset, Quaternion.identity);
            acidBall.Launch(Player.Instance.Transform.transform, DirectionToPlayer, _config.SpecialAttackSpeed, _config.SpecialAttackDamage);
            Destroy(acidBall.gameObject, _config.SpecialAttackDuration);
        }

        finally
        {
            IsActing = false;
            UnRoot();
        }
    }

    public override void Defense()
    {
        
    }
    
    protected override bool ShouldDefend() => false;

    public void StunFromRam()
    {
        if (IsStunned) return;
        
        SetStunned(true);
        _stunTimer = _config.StunFromRamDuration;
    }
}
