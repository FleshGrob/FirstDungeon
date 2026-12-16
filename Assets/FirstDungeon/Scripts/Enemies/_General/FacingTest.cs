using System;
using UnityEngine;

public class FacingTest : MonoBehaviour
{
    Enemy _enemy;
    

    void Awake()
    {
        _enemy = GetComponentInParent<Enemy>();
    }

    void LateUpdate()
    {
        transform.up = _enemy.Facing;
    }
}
