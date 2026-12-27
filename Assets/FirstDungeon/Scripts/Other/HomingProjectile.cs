using FirstDungeon.Scripts.OtherScripts;
using UnityEngine;

public class HomingProjectile : MonoBehaviour
{
    [SerializeField] float _turnSpeed;
    float _speed;
    int _damage;
    Transform _target;
    Vector2 _targetDirection;
    Vector2 _currentDirection;
    Vector2 _newDirection;
    Rigidbody2D _rb;
    

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (_target != null) _targetDirection = _target.position - transform.position;
        _newDirection = Vector3.RotateTowards(_currentDirection, _targetDirection, _turnSpeed * Mathf.Deg2Rad * Time.fixedDeltaTime, 0.0f);
        _currentDirection = _newDirection;
        _rb.linearVelocity = _newDirection * _speed;
    }
    
    void OnTriggerEnter2D(Collider2D other)
    {
        IDamageable damageable = other.GetComponent<IDamageable>();
        
        if (damageable != null)
        {
            Damage damage = new Damage
            {
                Amount = _damage
            };
            damageable.TakeDamage(damage);
        }
        
        Destroy(gameObject);  
    }

    public void Launch(Transform target, Vector2 startingDirection, float speed, int damage)
    {
        _speed = speed;
        _damage = damage;
        _target = target;
        _currentDirection = startingDirection.normalized;
    }
}
