using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// CORRECTION : ne dépend plus de TextMeshPro ni de la classe DonneesLame (introuvable dans le projet).
/// Les données viennent maintenant de FicheEchantillon, le texte s'affiche en UI Toolkit.
/// </summary>
public class LaboratoireBiologie : MonoBehaviour
{
    public XRSocketInteractor socketInteractor;
    public GameObject lameEchantillon;
    public string nomEchantillon = "Cellule Végétale";
    public float grossissementActuel = 100f;

    [Tooltip("Optionnel : objet affiché seulement quand une lame est posée")]
    public GameObject resultatSimulation;

    [Header("Texte (UI Toolkit)")]
    public UIDocument documentResultat;
    public string nomLabelResultat = "DescriptionEchantillon";

    private void Start()
    {
        if (socketInteractor == null) return;

        socketInteractor.selectEntered.AddListener(OnLamePlaced);
        socketInteractor.selectExited.AddListener(OnLameRemoved);

        if (socketInteractor.hasSelection)
            AfficherResultats();
        else
            MasquerResultats();
    }

    private void OnDestroy()
    {
        if (socketInteractor == null) return;

        socketInteractor.selectEntered.RemoveListener(OnLamePlaced);
        socketInteractor.selectExited.RemoveListener(OnLameRemoved);
    }

    private void OnLamePlaced(SelectEnterEventArgs args)
    {
        GameObject lamePosee = args.interactableObject.transform.gameObject;

        FicheEchantillon donnees = lamePosee.GetComponentInChildren<FicheEchantillon>();
        if (donnees != null)
        {
            nomEchantillon = donnees.nomEchantillon;
            grossissementActuel = donnees.grossissementParDefaut;
        }

        Debug.Log("Lame placée ! Observation de : " + nomEchantillon);
        AfficherResultats();
    }

    private void OnLameRemoved(SelectExitEventArgs args)
    {
        Debug.Log("Lame retirée du microscope.");
        MasquerResultats();
    }

    private void AfficherResultats()
    {
        if (resultatSimulation != null)
            resultatSimulation.SetActive(true);

        EcrireTexte("Échantillon : " + nomEchantillon + "\nGrossissement : " + grossissementActuel + "x");
    }

    private void MasquerResultats()
    {
        if (resultatSimulation != null)
            resultatSimulation.SetActive(false);
    }

    public void ChangerGrossissement(float nouveauGrossissement)
    {
        grossissementActuel = nouveauGrossissement;

        if (socketInteractor != null && socketInteractor.hasSelection)
            AfficherResultats();
    }

    private void EcrireTexte(string texte)
    {
        if (documentResultat == null) return;

        VisualElement racine = documentResultat.rootVisualElement;
        if (racine == null) return;

        Label label = racine.Q<Label>(nomLabelResultat);
        if (label != null)
            label.text = texte;
    }
}
