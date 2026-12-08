
using UnityEngine;

public class GestionEchantillons : MonoBehaviour
{
    public GameObject prefabEchantillon;
    public Transform positionCreation;

    private GameObject echantillonActuel;



public void CreerEchantillon()
{
    if (prefabEchantillon == null || positionCreation == null)
    {
        Debug.LogError("Prefab ou PositionCreation non assigné !");
        return;
    }

    if (echantillonActuel != null)
        Destroy(echantillonActuel);

    echantillonActuel = Instantiate(prefabEchantillon, positionCreation);

    echantillonActuel.transform.localPosition = Vector3.zero;
    echantillonActuel.transform.localRotation = Quaternion.identity;
    echantillonActuel.transform.localScale = Vector3.one;

    Debug.Log("Nouvel echantillon cree a la position de PositionCreation !");
}


    public void SupprimerEchantillon()
    {
        if (echantillonActuel != null)
        {
            Destroy(echantillonActuel);
            echantillonActuel = null;
            Debug.Log("Echantillon supprime !");
        }
    }
}
