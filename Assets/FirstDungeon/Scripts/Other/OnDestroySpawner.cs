using UnityEngine;

public class OnDestroySpawner : MonoBehaviour
{
    [SerializeField] GameObject _gameObject;


    void OnDestroy()
    {
        if (!gameObject.scene.isLoaded) return;
        Instantiate(_gameObject, transform.position, transform.rotation);
    }
}
