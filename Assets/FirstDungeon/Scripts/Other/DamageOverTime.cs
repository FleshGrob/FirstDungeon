using FirstDungeon.Scripts.OtherScripts;
using UnityEngine;

public class DamageOverTime : MonoBehaviour
{
    [SerializeField] int _damageAmount;
    [SerializeField] float _stunDuration;
    [SerializeField] Damage.Type _damageType;
    [SerializeField] float _damageCooldown;
    
    // Single target: every prefab with this component must limit Contact Capture Layers to Player
    IDamageable _damageableTarget;
    float _damageTimer;


    void OnDisable()
    {
        _damageableTarget = null;
        _damageTimer = 0f;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        IDamageable damageable = other.GetComponent<IDamageable>();
        if (damageable == null) return;
            
        _damageableTarget = damageable;
    }

    void FixedUpdate()
    {
        _damageTimer -= Time.fixedDeltaTime;
        if (_damageTimer > 0f || _damageableTarget == null) return;
        
        Damage damage = new Damage
        {
            Amount = _damageAmount,
            StunDuration = _stunDuration,
            DamageType = _damageType
        };
        
        _damageableTarget.TakeDamage(damage);
        _damageTimer = _damageCooldown;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        IDamageable damageable = other.GetComponent<IDamageable>();
        
        if (damageable != _damageableTarget) return;
        if (damageable == null) return;
        _damageableTarget = null;
    }
}
