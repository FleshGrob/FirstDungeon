using System.Collections;
using System.Collections.Generic;
using FirstDungeon.Scripts.PlayerScripts;
using UnityEngine;
using UnityEngine.AI;

public class Mushroom : Enemy
{
    [SerializeField] MushroomConfig _config;
    [SerializeField] GameObject _basicAttackPrefab;
    [SerializeField] GameObject _specialAttackCollider;
    [SerializeField] LayerMask _obstacleLayer;

    const float FlyingOffset = 0.2f;
    const float ContactDistance = 0.65f;
    const float LandingSampleRadius = 1f;
    List<RaycastHit2D> _hits = new();
    ContactFilter2D _obstacleFilter;
    
    public bool IsUnderground { get; private set; }
    
    public override EnemyConfig Config => _config;
    Vector2 AttackPosition => (Vector2)transform.position + Facing * _config.BasicAttackRange;


    protected override void Awake()
    {
        base.Awake();
        _obstacleFilter.SetLayerMask(_obstacleLayer);
        _obstacleFilter.useTriggers = true;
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
            GameObject sporeCloud;

            while (CastTimeLeft > 0)
            {
                CastTimeLeft -= Time.deltaTime;
                SetFacing((Vector2)Player.Instance.Transform.position - (Vector2)transform.position);
                yield return null;
            }
            sporeCloud = Instantiate(_basicAttackPrefab, AttackPosition, Quaternion.identity);
            Destroy(sporeCloud, _config.BasicAttackDuration);
        }
        finally
        {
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
            // Transform is moved manually during the flight; the agent would overwrite it
            Agent.updatePosition = false;
            SetFacing((Vector2)Player.Instance.Transform.position - (Vector2)transform.position);
            Vector2 target = GetTargetPoint(Player.Instance.Transform.position - transform.position);
            
            CastTimeLeft = _config.SpecialAttackCastTime;

            while (CastTimeLeft > 0)
            {
                CastTimeLeft -= Time.deltaTime;
                yield return null;
            }
            
            float distance = Vector2.Distance(transform.position, target);
            _col.enabled = false;
            _specialAttackCollider.SetActive(true);
            
            // Not 0: float rounding when writing position through the parent transform never reaches the exact target
            while (distance > FlyingOffset) 
            {
                distance = Vector2.Distance(transform.position, target);
            
                Vector2 newPosition = Vector2.MoveTowards(transform.position, target, _config.SpecialAttackSpeed * Time.deltaTime);
        
                transform.position = newPosition;
            
                yield return null;
            }
            
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, LandingSampleRadius, NavMesh.AllAreas)) Agent.Warp(hit.position);
            else _health.BackToSafe();
            
        }
        finally
        {
            IsActing = false;
            UnRoot();
            Agent.updatePosition = true;
            _col.enabled = true;
            _specialAttackCollider.gameObject.SetActive(false);
        }
    }

    Vector2 GetTargetPoint(Vector2 direction)
    {
        int foundObstacles = _rb.Cast(direction.normalized, _obstacleFilter, _hits, _config.SpecialAttackRange);

        float flightDistance = _config.SpecialAttackRange;
        if (foundObstacles > 0) flightDistance = _hits[0].distance;
        
        return _rb.position + flightDistance * direction.normalized;
    }

    public override bool CanDoSpecialAttack()
    {
        if (!base.CanDoSpecialAttack()) return false;
        Vector2 targetPoint = GetTargetPoint(Player.Instance.Transform.position - transform.position);
        
        if (!RoomCol.OverlapPoint(targetPoint)) return false;
        
        float distanceToPlayer = Vector2.Distance(transform.position, Player.Instance.Transform.position);
        float distanceToTarget = Vector2.Distance(transform.position, targetPoint);
        // Sum of mushroom and player radii: the dash is worth it if the bodies at least touch
        bool isPlayerReachable = distanceToPlayer - distanceToTarget <= ContactDistance;
           
        return isPlayerReachable;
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
