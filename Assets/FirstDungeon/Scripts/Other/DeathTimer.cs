using UnityEngine;

public class DeathTimer : MonoBehaviour
{
    [SerializeField] float _lifeTime;


    void Awake()
    {
        Destroy(gameObject, _lifeTime);
    }
}
