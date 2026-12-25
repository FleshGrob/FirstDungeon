using FirstDungeon.Scripts.OtherScripts;
using UnityEngine;

namespace FirstDungeon.Scripts.ObjectsScripts
{
    public class ExpBarrel : MonoBehaviour, IDamageable
    {
        [SerializeField] GameObject _explosion;
        [SerializeField] float _explosionTime;
        Pullable _pullable;


        void Awake()
        {
            _pullable = GetComponent<Pullable>();
        }

        public int TakeDamage(Damage damage)
        {
            if ((damage.DamageType == Damage.Type.Bog || damage.DamageType == Damage.Type.GroundHazard) && _pullable.IsInAir) return 0;
            
            GameObject explosion = Instantiate(_explosion, transform.position, transform.rotation);
            Destroy(explosion, _explosionTime);
            Destroy(gameObject);
            return damage.Amount;
        }
    }
}