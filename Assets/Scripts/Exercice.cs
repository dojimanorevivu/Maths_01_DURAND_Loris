using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Exercice : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        int result = Exercice01(new Vector3(0.0f, 1.0f, 0.0f), new Vector3(1.0f, 0.0f, 0.0f));
        Debug.Log(result);        
    }

    private int Exercice01(Vector3 vectorOne, Vector3 vectorTwo)
    {
        //On normalise les vecteurs pour obtenir des résultats de dot entre -1 et 1
        Vector3 normalizedVectorOne = vectorOne.normalized;
        Vector3 normalizedVectorTwo = vectorOne.normalized;

        //Dot entre les deux vecteurs
        //Si dot = 1, ils sont alignés
        //Si dot = -1, ils sont opposés
        float dot = Vector3.Dot(normalizedVectorOne, normalizedVectorTwo);

        if (dot == 1.0f)
            return 1;

        if (dot == -1.0f) 
            return -1;

        //On effectue un cross avec un vecteur sur la 3eme dimension pour obtenir les vecteurs de droite et de gauche par rapport au vectorOne
        Vector3 rightVector = Vector3.Cross(normalizedVectorOne, new Vector3(0.0f, 0.0f, 1.0f)); //Vector3.forward
        Vector3 leftVector = Vector3.Cross(normalizedVectorOne, new Vector3(0.0f, 0.0f, -1.0f)); //Vector3.back

        //Puis on effectue un dot entre ces deux vecteurs et vectorTwo pour savoir duquel il est le plus proche
        float rightDot = Vector3.Dot(normalizedVectorTwo, rightVector);
        float leftDot = Vector3.Dot(normalizedVectorTwo, leftVector);

        //Si le dot de droite est plus petit que celui de gauche, alors le vectorTwo se trouve à droite
        if (rightDot <= leftDot)
            return 1;

        //Sinon il se trouve à gauche
        return -1;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
