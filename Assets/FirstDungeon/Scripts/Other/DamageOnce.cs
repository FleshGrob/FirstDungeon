using System.Collections.Generic;
using FirstDungeon.Scripts.OtherScripts;
using UnityEngine;

public class DamageOnce : MonoBehaviour
{
    [SerializeField] float _stunTime;
    [SerializeField] int _damage;
    [SerializeField] Damage.Type _damageType;
        
    readonly List<IDamageable> _damageables = new();


    void OnDisable()
    {
        _damageables.Clear();
    }

    void OnTriggerEnter2D (Collider2D other)
    {
        IDamageable damageable = other.GetComponent<IDamageable>();
            
        if (damageable == null) return;
        if (_damageables.Contains(damageable)) return;
            
        _damageables.Add(damageable);

        Damage damage = new Damage
        {
            Amount = _damage,
            StunDuration = _stunTime,
            DamageType = _damageType
        };
        damageable.TakeDamage(damage);
    }
}
