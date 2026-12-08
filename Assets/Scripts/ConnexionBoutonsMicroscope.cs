using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// CORRECTION : si MicroscopeControlPanelController existe dans la scène, il branche déjà les mêmes
/// boutons (X4, X10, X40, créer, supprimer). Les brancher deux fois exécutait chaque action en double.
/// Ce script ne fait donc rien tant que MicroscopeControlPanelController est présent.
/// </summary>
public class ConnexionBoutonsMicroscope : MonoBehaviour
{
    public GestionGrossissement gestionGrossissement;
    public GestionEchantillons gestionEchantillons;

    private void Start()
    {
        if (FindAnyObjectByType<MicroscopeControlPanelController>() != null)
        {
            Debug.Log("[ConnexionBoutons] MicroscopeControlPanelController présent : ce script est ignoré.");
            return;
        }

        UIDocument document = GetComponent<UIDocument>();
        if (document == null)
        {
            Debug.LogWarning("[ConnexionBoutons] UIDocument introuvable sur " + gameObject.name);
            return;
        }

        VisualElement root = document.rootVisualElement;

        Button bouton4x = root.Q<Button>("Bouton4x");
        Button bouton10x = root.Q<Button>("Bouton10x");
        Button bouton40x = root.Q<Button>("Bouton40x");

        if (gestionGrossissement != null)
        {
            if (bouton4x != null) bouton4x.clicked += gestionGrossissement.Choisir4x;
            if (bouton10x != null) bouton10x.clicked += gestionGrossissement.Choisir10x;
            if (bouton40x != null) bouton40x.clicked += gestionGrossissement.Choisir40x;
        }

        Button creer = root.Q<Button>("BoutonCreerEchantillon");
        Button supprimer = root.Q<Button>("BoutonSupprimerEchantillon");

        if (gestionEchantillons != null)
        {
            if (creer != null) creer.clicked += gestionEchantillons.CreerEchantillon;
            if (supprimer != null) supprimer.clicked += gestionEchantillons.SupprimerEchantillon;
        }
    }
}
