using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Affiche les infos de la lame posée dans le socket du microscope.
/// CORRECTION : n'utilise plus TextMeshPro/Canvas (le projet est en UI Toolkit) et ne dépend plus
/// de champs inexistants. Le texte s'affiche dans le Label « DescriptionEchantillon » de l'UIDocument.
/// </summary>
public class GestionnaireMicroscope : MonoBehaviour
{
    [Header("Références")]
    [Tooltip("Le Socket Interactor du microscope où on pose la lame")]
    public XRSocketInteractor socketInteractor;

    [Tooltip("UIDocument qui contient le Label d'information (ex : InterfaceUI)")]
    public UIDocument documentInfo;

    [Tooltip("Nom (name) du Label dans l'UXML")]
    public string nomLabel = "DescriptionEchantillon";

    private void OnEnable()
    {
        if (socketInteractor == null) return;

        socketInteractor.selectEntered.AddListener(OnLamePosee);
        socketInteractor.selectExited.AddListener(OnLameRetiree);
    }

    private void OnDisable()
    {
        if (socketInteractor == null) return;

        socketInteractor.selectEntered.RemoveListener(OnLamePosee);
        socketInteractor.selectExited.RemoveListener(OnLameRetiree);
    }

    private void OnLamePosee(SelectEnterEventArgs args)
    {
        GameObject lameObject = args.interactableObject.transform.gameObject;
        FicheEchantillon echantillon = lameObject.GetComponentInChildren<FicheEchantillon>();

        if (echantillon != null)
        {
            AfficherTexte("Nom : " + echantillon.nomEchantillon +
                          "\nDescription : " + echantillon.description +
                          "\nType : " + echantillon.typeEchantillon);
        }
        else
        {
            AfficherTexte("Échantillon inconnu sous le microscope.");
        }
    }

    private void OnLameRetiree(SelectExitEventArgs args)
    {
        AfficherTexte("Veuillez placer une lame sur le microscope.");
    }

    private void AfficherTexte(string texte)
    {
        if (documentInfo == null) return;

        VisualElement racine = documentInfo.rootVisualElement;
        if (racine == null) return;

        Label label = racine.Q<Label>(nomLabel);
        if (label != null)
            label.text = texte;
    }
}
