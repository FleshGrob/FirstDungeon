using UnityEngine;

public class Murloc : Enemy
{
    [SerializeField] MurlocConfig _config;
    
    float _stunTimer;
    
    public override EnemyConfig Config => _config;
    
    
    protected override void Update()
    {
        _stunTimer -= Time.deltaTime;
        if (IsStunned && _stunTimer <= 0) SetStunned(false);
        
        base.Update();
    }
    
    
    
    public override void BasicAttack()
    {
        
    }

    public override void SpecialAttack()
    {
        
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
