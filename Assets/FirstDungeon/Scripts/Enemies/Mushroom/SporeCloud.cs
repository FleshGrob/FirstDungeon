using System;
using FirstDungeon.Scripts.OtherScripts;
using UnityEngine;

public class SporeCloud : MonoBehaviour
{
    [SerializeField] MushroomConfig _config;
    [SerializeField] float _damageCooldown;
    
    // Single target: Contact Capture Layers are limited to Player
    IDamageable _damageableTarget;
    float _damageTimer;


    void Awake()
    {
        Destroy(gameObject, _config.BasicAttackDuration);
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
            Amount = _config.BasicAttackDamage,
            StunDuration = 0,
            DamageType = Damage.Type.Normal
        };
        
        _damageableTarget.TakeDamage(damage);
        _damageTimer = _damageCooldown;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        IDamageable damageable = other.GetComponent<IDamageable>();
            
        if (damageable == null) return;
        _damageableTarget = null;
    }
}
