
using UnityEngine;

public class ReceptionLame : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Un objet entre dans la zone : " + other.name);

        if (other.CompareTag("Lame"))
        {
            Debug.Log("Lame déposée sur la platine !");
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Lame"))
        {
            Debug.Log("La lame est dans la zone !");
        }
    }
}
