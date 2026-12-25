using System;
using UnityEngine;

public class MurlocHealth : EnemyHealth
{
    Murloc _murloc;


    protected override void Awake()
    {
        base.Awake();
        _murloc = _enemy as Murloc;
    }

    public override int TakeDamage(Damage damage)
    {
        if (damage.DamageType == Damage.Type.Melee) return 0;
        if (damage.DamageType == Damage.Type.Ram) _murloc.StunFromRam();
        
        
        return base.TakeDamage(damage);
    }
}
