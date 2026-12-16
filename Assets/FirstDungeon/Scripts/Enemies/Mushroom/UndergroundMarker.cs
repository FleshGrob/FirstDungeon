using System;
using UnityEngine;

public class NewMonoBehaviourScript : MonoBehaviour
{
    SpriteRenderer _sr;
    Mushroom _mushroom;

    void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
        _mushroom = GetComponentInParent<Mushroom>();
    }

    void Update()
    {
        _sr.enabled = _mushroom.IsUnderground;
    }
}
