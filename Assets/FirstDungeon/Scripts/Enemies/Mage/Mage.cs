using System;
using System.Collections;
using FirstDungeon.Scripts.OtherScripts;
using FirstDungeon.Scripts.PlayerScripts;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

public class Mage : Enemy
{
    [SerializeField] MageConfig _config;
    [SerializeField] Projectile _projectilePrefab;
    [SerializeField] GameObject _explosionPrefab;
    [SerializeField] GameObject _explosionTelegraph;
    
    
    const float ProjectileOffset = 1f;
    float _proximityTimer;
    
    public override EnemyConfig Config => _config;
    
    
    protected override void Update()
    {
        _proximityTimer -= Time.deltaTime;
        
        base.Update();
        
        if (_isStunned) return;
        
        if (ShouldEscape())
        {
            Defense();
            _proximityTimer = _config.PlayerProximityCooldown;
        }
        
    }
    
    public override void BasicAttack()
    {
        StartActing(CastingProjectileRoutine());
    }

    public override void SpecialAttack()
    {
        StartActing(CastingExplosionRoutine());
    }

    public override void Defense()
    {
        if (IsActing) return;
        StartActing(TeleportRoutine());
    }

    IEnumerator CastingProjectileRoutine()
    {
        try
        {
            IsActing = true;
            _canWalk = false;
            CastTimeLeft = Config.BasicAttackCastTime;
            
            while (CastTimeLeft > 0)
            {
                CastTimeLeft -= Time.deltaTime;
                SetFacing((Vector2)Player.Instance.Transform.position - (Vector2)transform.position);
                yield return null;
            }

            LaunchProjectile();
        }
        finally
        {
            IsActing = false;
            _canWalk = true;
        }
    }
    
    void LaunchProjectile()
    {
        Vector2 direction = ((Vector2)Player.Instance.Transform.position - (Vector2)transform.position).normalized;
        Vector2 spawnPosition = (Vector2)transform.position + direction * ProjectileOffset;
        
        Projectile projectile =  Instantiate(_projectilePrefab, spawnPosition, Quaternion.identity);
        projectile.Launch(direction, _config.ProjectileSpeed, _config.BasicAttackDamage);
    }
    
    IEnumerator CastingExplosionRoutine()
    {
        GameObject explosionTelegraph = null;
        
        try
        {
            IsActing  = true;
            Root();
            Vector2 targetPosition = Player.Instance.Transform.position;
            explosionTelegraph = Instantiate(_explosionTelegraph, targetPosition, Quaternion.identity);
            CastTimeLeft = _config.SpecialAttackCastTime;
            SetFacing(targetPosition - (Vector2)transform.position);
            
            while (CastTimeLeft > 0)
            {
                CastTimeLeft -= Time.deltaTime;
                yield return null;
            }

            GameObject explosion = Instantiate(_explosionPrefab, targetPosition, Quaternion.identity);
            Destroy(explosion, _config.SpecialAttackDuration);
        }
        finally
        {
            Destroy(explosionTelegraph);
            IsActing = false;
            UnRoot();
        }
    }

    IEnumerator TeleportRoutine()
    {
        IsActing = true;
        _canWalk = false;
        _sr.enabled = false;
        _col.enabled = false;

        try
        {
            yield return new WaitForSeconds(_config.TeleportCastTime);

            for (int i = 0; i < _config.TeleportMaxAttempts; i++)
            {
                Vector2 candidate = (Vector2)transform.position + Random.insideUnitCircle * _config.TeleportRadius;

                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 0.5f, NavMesh.AllAreas)) continue;
                if (Vector2.Distance(hit.position, Player.Instance.Transform.position) <=
                    _config.PlayerProximityRadius) continue;
                if (!RoomCol.OverlapPoint(hit.position)) continue;
                Agent.Warp(hit.position);
                break;
            }
        }

        finally
        {
            _sr.enabled = true;
            _col.enabled = true;
            IsActing = false;
            _canWalk = true;
        }
    }

    bool ShouldEscape()
    {
        if (_proximityTimer > 0f) return false;
        
        if (IsActing) return false;
        
        float dist = Vector2.Distance(transform.position, Player.Instance.Transform.position);
        if (dist < Config.PlayerProximityRadius) return true;
        
        return false;
    }
    
    
    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        if (_config == null) return;
    
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, _config.TeleportRadius);
    }
}
