using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// <summary>
/// Zoom progressif du microscope (objectifs X4, X10, X40, X100) et interface d'observation :
/// niveau de grossissement, Zoom +, Zoom -, Recentrer, Quitter, informations sur les bactéries.
/// Le zoom change réellement le FOV de la caméra du microscope via MicroscopeObservationController.
/// PC : touches + / - (ou pavé numérique) pour zoomer, C pour recentrer.
/// </summary>
public class MicroscopeZoomController : MonoBehaviour
{
    [SerializeField] private MicroscopeObservationController observation;
    [SerializeField] private UIDocument document;
    [SerializeField] private BacteriaVisualizationController bacteries;

    private VisualElement racineLiee;
    private Label labelNiveau;
    private Label labelInfo;
    private string dernierTexte = "";
    private string derniereInfo = "";

    private void Awake()
    {
        if (document == null) document = GetComponent<UIDocument>();
        if (observation == null) observation = FindAnyObjectByType<MicroscopeObservationController>();
        if (bacteries == null) bacteries = FindAnyObjectByType<BacteriaVisualizationController>();
    }

    private void Update()
    {
        Lier();
        GererClavier();
        MettreAJourTextes();
    }

    private void Lier()
    {
        if (document == null) return;

        VisualElement racine = document.rootVisualElement;
        if (racine == null || racine == racineLiee) return;

        racineLiee = racine;
        labelNiveau = racine.Q<Label>("NiveauGrossissement");
        labelInfo = racine.Q<Label>("InfoBacteries");

        Brancher(racine, "BoutonZoomPlus", ZoomPlus);
        Brancher(racine, "BoutonZoomMoins", ZoomMoins);
        Brancher(racine, "BoutonRecentrer", Recentrer);
        Brancher(racine, "BoutonQuitter", Quitter);
        dernierTexte = "";
        derniereInfo = "";
    }

    private static void Brancher(VisualElement racine, string nom, System.Action action)
    {
        Button bouton = racine.Q<Button>(nom);
        if (bouton != null)
            bouton.clicked += action;
    }

    private void GererClavier()
    {
        Keyboard clavier = Keyboard.current;
        if (clavier == null || observation == null || !observation.ObservationActive) return;

        if (clavier.numpadPlusKey.wasPressedThisFrame || clavier.equalsKey.wasPressedThisFrame)
            ZoomPlus();

        if (clavier.numpadMinusKey.wasPressedThisFrame || clavier.minusKey.wasPressedThisFrame)
            ZoomMoins();

        if (clavier.cKey.wasPressedThisFrame)
            Recentrer();
    }

    public void ZoomPlus()
    {
        if (observation == null) return;
        observation.SetObjectiveIndex(Mathf.Min(observation.ObjectiveIndex + 1, observation.ObjectiveCount - 1));
    }

    public void ZoomMoins()
    {
        if (observation == null) return;
        observation.SetObjectiveIndex(Mathf.Max(observation.ObjectiveIndex - 1, 0));
    }

    public void Recentrer()
    {
        if (observation == null) return;
        observation.SetFocus(0.5f);
        observation.SetObjectiveIndex(Mathf.Min(1, observation.ObjectiveCount - 1));
    }

    public void Quitter()
    {
        if (observation != null)
            observation.SetObservationActive(false);
    }

    private void MettreAJourTextes()
    {
        if (observation == null) return;

        if (labelNiveau != null)
        {
            string texte = "Grossissement : " + observation.ObjectiveLabel + " (" + observation.Magnification + "x)";
            if (texte != dernierTexte)
            {
                labelNiveau.text = texte;
                dernierTexte = texte;
            }
        }

        if (labelInfo != null)
        {
            string info = (bacteries != null && bacteries.Contamine)
                ? bacteries.Description + " Visibles : " + bacteries.NombreActif
                : "Aucune bactérie observée.";

            if (info != derniereInfo)
            {
                labelInfo.text = info;
                derniereInfo = info;
            }
        }
    }
}
