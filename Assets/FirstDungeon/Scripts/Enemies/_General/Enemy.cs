using System;
using System.Collections;
using FirstDungeon.Scripts.Enemies.General;
using FirstDungeon.Scripts.Enemies.General.EnemyStates;
using FirstDungeon.Scripts.OtherScripts;
using FirstDungeon.Scripts.PlayerScripts;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;


public abstract class Enemy : MonoBehaviour, IPullable
{
    [Header("Layers")]
    [SerializeField] LayerMask _aggroObstacle;
    [SerializeField] LayerMask _projectileLayer;

    [Header("Prefabs")]
    [SerializeField] GameObject _corpsePrefab;
    [SerializeField] GameObject _energyDropPrefab;

    [Header("Debug")]
    [SerializeField] protected bool _isStunned;
    
    const float HurtTime = 0.5f;
    const float MinSpeedForFacingSqr = 0.02f;
    const float FacingConfirmTime = 0.05f;
    float _defenseTimer;
    float _facingChangeTimer;
    Vector2 _candidateFacing;
    protected bool _canWalk = true;
    
    
    protected Rigidbody2D _rb;
    protected CircleCollider2D _col;
    protected SpriteRenderer _sr;
    protected Coroutine _pullRoutine;
    protected IEnumerator _actingEnumerator;
    protected EnemyHealth _health;
    Color _originalColor;

    
    public float BasicAttackTimer { get; private set; }
    public float SpecialAttackTimer { get; private set; }
    public EnemyStateMachine StateMachine { get; private set; }
    public Vector2 HomePosition { get; private set; }
    public NavMeshAgent Agent { get; private set; }
    public Vector2 Facing { get; private set; } = Vector2.down;
    public GameObject Room { get; private set; }
    public bool IsInAir { get; private set; }
    public bool IsActing { get; protected set; }
    public float CastTimeLeft  { get; protected set; }
    public Collider2D RoomCol { get; protected set; }
    public Transform PullTransform { get; private set; }
    public bool IsShielded { get; private set; }
    public abstract EnemyConfig Config { get; }
    public LayerMask AggroObstacle => _aggroObstacle;
    public float DistanceToPlayer => Vector2.Distance(transform.position, Player.Instance.Transform.position);
    
    
    protected virtual void Awake()
    {
        PullTransform = transform;
        
        _rb = GetComponent<Rigidbody2D>();
        _col = GetComponent<CircleCollider2D>();
        _sr  = GetComponent<SpriteRenderer>();
        _health = GetComponent<EnemyHealth>();
        Agent = GetComponent<NavMeshAgent>();
        StateMachine = new EnemyStateMachine();
        Agent.updateRotation = false;  
        Agent.updateUpAxis = false;  
        _originalColor = _sr.color;
        HomePosition = transform.position;
    }

    protected virtual void Start()
    {
        StateMachine.ChangeState(new PatrolState(this));
        RoomCol = GetComponentInParent<CompositeCollider2D>();

        _health.OnHurt += Hurt;
        _health.OnDeath += Die;
    }

    protected virtual void Update()
    {
        BasicAttackTimer -= Time.deltaTime;
        SpecialAttackTimer -= Time.deltaTime;
        _defenseTimer -= Time.deltaTime;
        
        if (_isStunned) return;
        
        if (!IsPlayerInRoom() && !(StateMachine.CurrentState is PatrolState))
        {
            StateMachine.ChangeState(new PatrolState(this));
            return;
        }
        
        StateMachine.Tick();
        
        if (ShouldDefend())
        {
            Defense(); 
            _defenseTimer = Config.DefenseCooldown; 
        }

        UpdateFacingFromVelocity();
    }

    void OnDestroy()
    {
        _health.OnHurt -= Hurt;
        _health.OnDeath -= Die;
    }

    public void Move(Vector2 destination, float speed)
    {
        if (!_canWalk) return;
        
        Agent.isStopped = false;
        Agent.speed = speed;
        Agent.SetDestination(destination);
    }

    protected void Root()
    {
        _canWalk = false;
        Agent.ResetPath();
        Agent.velocity = Vector3.zero;
    }

    protected void UnRoot()
    {
        _canWalk = true;
    }

    protected void SetFacing(Vector2 direction)
    {
        if (direction != Vector2.zero) Facing = DirectionUtility.SnapToEight(direction);
    }

    void UpdateFacingFromVelocity()
    {
        if (IsActing || Agent.velocity.sqrMagnitude < MinSpeedForFacingSqr)
        {
            _candidateFacing = Facing;
            return;
        }
        
        Vector2 snappedDirection = DirectionUtility.SnapToEight(Agent.velocity);

        // A new direction must hold for FacingConfirmTime before it's applied, so directions the agent passes through while turning don't flicker
        if (_candidateFacing != snappedDirection)
        {
            _facingChangeTimer = FacingConfirmTime;
            _candidateFacing = snappedDirection;
        }
        else _facingChangeTimer -= Time.deltaTime;
        
        if (_facingChangeTimer <= 0) SetFacing(_candidateFacing);
    }
    
    protected virtual bool ShouldDefend()
    {
        if (_defenseTimer > 0) return false;
        
        if (IsActing) return false;
        
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, Config.ProjectileDetectRadius, _projectileLayer);
        foreach (Collider2D hit in hits)
        {
            Projectile projectile = hit.GetComponent<Projectile>();
            if (projectile == null) continue;
            
            Vector2 toEnemy = (Vector2)transform.position - (Vector2)projectile.transform.position;
            float dot = Vector2.Dot(projectile.Rb.linearVelocity, toEnemy);
            if (dot > 0)
                return true;
        }
        return false;
    }

    void Hurt()
    {
        StartCoroutine(HurtRoutine());
        if (StateMachine.CurrentState is PatrolState)
            StateMachine.ChangeState(new CombatState(this));
    }

    IEnumerator HurtRoutine()
    {
        _sr.color = Color.red;
        yield return new WaitForSeconds(HurtTime);
        _sr.color = _originalColor;
    }
    
    public void SetShielded(bool value) => IsShielded = value;

    void SetStunned(bool value)
    {
        if (value)
        {
            _isStunned = true;
            Agent.enabled = false;
            StopActing();
        }
        else
        {
            _isStunned = false;
            Agent.enabled = true;
        }
    }
    
    protected void StartActing(IEnumerator routine)
    {
        StopActing();
        _actingEnumerator = routine;
        StartCoroutine(routine);
    }

    protected void StopActing()
    {
        if (_actingEnumerator == null) return;
        StopCoroutine(_actingEnumerator);
        (_actingEnumerator as IDisposable)?.Dispose();
        _actingEnumerator = null;
    }
    
    public void Pull(Vector2 frogPosition, float speed, float offset)
    {
        _pullRoutine = StartCoroutine(PullingRoutine(frogPosition, speed, offset));
    }

    IEnumerator PullingRoutine(Vector2 frogPosition, float speed, float offset)
    {
        SetStunned(true);
        IsInAir = true;
        _rb.bodyType = RigidbodyType2D.Dynamic;
            
        float distance = Vector2.Distance(_rb.position, frogPosition);
            
        while (distance > offset)
        {
            distance = Vector2.Distance(_rb.position, frogPosition);
            
            Vector2 newPosition = Vector2.MoveTowards(_rb.position, frogPosition, speed * Time.fixedDeltaTime);
        
            _rb.MovePosition(newPosition);
            
            yield return new WaitForFixedUpdate();
        }

        _rb.linearVelocity = Vector2.zero;
        _rb.bodyType = RigidbodyType2D.Kinematic;
        IsInAir = false;
        SetStunned(false);
    }

    public void CancelPulling()
    {
        if (_pullRoutine != null)
        { 
            StopCoroutine(_pullRoutine);
            _rb.linearVelocity = Vector2.zero;
            _rb.bodyType = RigidbodyType2D.Kinematic;
            IsInAir = false;
            SetStunned(false);
            _pullRoutine = null;
        }
    }
    
    void Die()
    {
        StopActing();
        Instantiate(_corpsePrefab, transform.position, _corpsePrefab.transform.rotation);
        Instantiate(_energyDropPrefab, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
    
    public bool IsPlayerInRoom() => RoomCol.OverlapPoint(Player.Instance.Transform.position);
    public void ResetBasicTimer() => BasicAttackTimer = Config.BasicAttackCooldown;
    public void ResetSpecialTimer() => SpecialAttackTimer = Random.Range(Config.SpecialAttackCooldownMin, Config.SpecialAttackCooldownMax);

    public abstract void BasicAttack();
    public abstract void SpecialAttack();
    public abstract void Defense();
    
    public virtual bool CanDoBasicAttack() => !IsActing && BasicAttackTimer <= 0 && DistanceToPlayer <= Config.BasicAttackRange;
    
    public virtual bool CanDoSpecialAttack() => !IsActing && SpecialAttackTimer <= 0 && DistanceToPlayer <= Config.SpecialAttackRange;
    
    
    
    protected virtual void OnDrawGizmosSelected()
    {
        if (Config == null) return;
    
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, Config.PatrolRadius);
    
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, Config.AggroRadius);
    
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, Config.BasicAttackRange);
        Gizmos.DrawWireSphere(transform.position, Config.SpecialAttackRange);
    
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, Config.ProjectileDetectRadius);
        Gizmos.DrawWireSphere(transform.position, Config.PlayerProximityRadius);
    }
}
