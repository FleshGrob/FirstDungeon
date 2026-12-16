using FirstDungeon.Scripts.PlayerScripts;
using UnityEngine;

namespace FirstDungeon.Scripts.Enemies.General.EnemyStates
{
    public class ChaseState : IEnemyState
    {
        Enemy _enemy;
    
        public ChaseState(Enemy enemy)
        {
            _enemy = enemy;
        }

        public void Enter()
        {
            _enemy.Move(Player.Instance.Transform.position, _enemy.Config.ChaseMoveSpeed);
        }

        public void Tick()
        {
            if (_enemy.CanDoBasicAttack() ||
                _enemy.CanDoSpecialAttack() ||
                _enemy.DistanceToPlayer < Mathf.Min(_enemy.Config.BasicAttackRange, _enemy.Config.SpecialAttackRange)) // эта строчка нужна для ренжевиков, чтобы не чейзили зазря
            {
                _enemy.StateMachine.ChangeState(new CombatState(_enemy)); 
                return;
            }
            
            _enemy.Move(Player.Instance.Transform.position, _enemy.Config.ChaseMoveSpeed);
        }

        public void Exit()
        {
            _enemy.Agent.ResetPath();
            _enemy.Agent.velocity = Vector3.zero;
        }
    }
}