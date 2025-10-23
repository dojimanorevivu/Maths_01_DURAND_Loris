using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class TriggerJump : MonoBehaviour
{
    [SerializeField] PlayerCharacter Playercharacter;

    private void OnTriggerEnter2D(Collider2D other)
    {
        Playercharacter.StartJump();
        Playercharacter.JumpForce();
    }
}
