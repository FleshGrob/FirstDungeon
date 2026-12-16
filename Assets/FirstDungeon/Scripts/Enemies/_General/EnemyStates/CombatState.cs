using UnityEngine;

namespace FirstDungeon.Scripts.Enemies.General.EnemyStates
{
    public class CombatState : IEnemyState
    {
        Enemy _enemy;
        
    
        public CombatState(Enemy enemy)
        {
            _enemy = enemy;
        }

        public void Enter() { }

        public void Tick()
        {
            if (_enemy.CanDoBasicAttack())
            {
                _enemy.BasicAttack();
                _enemy.ResetBasicTimer();
            }
            else if (_enemy.CanDoSpecialAttack())
            {
                _enemy.SpecialAttack();
                _enemy.ResetSpecialTimer();
            }
            
            if (_enemy.DistanceToPlayer > Mathf.Min(_enemy.Config.BasicAttackRange, _enemy.Config.SpecialAttackRange))
            {
                _enemy.StateMachine.ChangeState(new ChaseState(_enemy));
            }
        }

        public void Exit() { }
    }
}
