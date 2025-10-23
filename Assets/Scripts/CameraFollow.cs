using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Tilemaps;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Rigidbody2D _objectToFollow = null;

    [SerializeField] private Vector2 _maxOffset = Vector2.zero;
    [SerializeField] private float _followSpeed = 1.0f;
    [SerializeField] private AnimationCurve _speedFactorFromOffset = null;

    // Update is called once per frame
    private void Update()
    {
        // On calcule l'offset entre la caméra et l'objet à suivre
        float xOffset = transform.position.x - _objectToFollow.transform.position.x;

        // On garde en mémoie le signe de l'offset
        float offsetSign = Mathf.Sign(xOffset);

        // On remap la vitesse en fonction de l'éloignement de l'objet par rapport à la caméra
        float speed = _followSpeed * _speedFactorFromOffset.Evaluate(xOffset * offsetSign) * Time.deltaTime;

        // On calcule l'offset et on le clamp
        float newOffset = xOffset + speed * offsetSign;
        newOffset =  Mathf.Clamp(newOffset, -_maxOffset.x, _maxOffset.y);

        // On calcule la nouvelle position
        float newXPosition = _objectToFollow.transform.position.x + newOffset;

        // On applique la nouvelle position
        Vector3 newPosition = transform.position;
        newPosition.x = newXPosition;
        transform.position = newPosition;

    }
}
