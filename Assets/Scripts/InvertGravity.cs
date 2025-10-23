using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InvertGravity : MonoBehaviour
{
    [SerializeField] PlayerCharacter Playercharacter;
    private void OnTriggerEnter2D(Collider2D other)
    {
        Playercharacter.ActionTwo();
    }
}
