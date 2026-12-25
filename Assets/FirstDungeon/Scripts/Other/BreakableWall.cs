using UnityEngine;

public class BreakableWall : MonoBehaviour
{

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<WallBreaker>() != null)
            Destroy(gameObject);
    }
}
