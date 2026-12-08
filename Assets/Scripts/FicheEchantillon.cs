using UnityEngine;

/// <summary>
/// Données d'un échantillon biologique (à mettre sur la lame ou sur le prefab de cellule).
/// Nommée FicheEchantillon pour ne pas entrer en conflit avec la classe
/// EchantillonBiologique déjà présente ailleurs dans le projet.
/// </summary>
public class FicheEchantillon : MonoBehaviour
{
    public string nomEchantillon = "Cellule animale";

    [TextArea(2, 6)]
    public string description = "Membrane, noyau et mitochondries.";

    public string typeEchantillon = "Cellule animale";

    public float grossissementParDefaut = 4f;
}
