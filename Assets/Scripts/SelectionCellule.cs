
using UnityEngine;
using UnityEngine.UIElements;

public class SelectionCellule : MonoBehaviour
{
    public string nomEchantillon = "Cellule animale";

    public string description =
        "La cellule animale possède une membrane, un noyau et des mitochondries.";

    private void OnMouseDown()
    {
        Debug.Log("CLIQUE SUR LA CELLULE !");
    }
}
