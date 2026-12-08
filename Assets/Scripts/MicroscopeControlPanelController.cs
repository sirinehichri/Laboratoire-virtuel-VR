using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Panneau de commandes du microscope en UI Toolkit (UIDocument / UXML / USS).
/// Le contrôleur reste TOUJOURS actif : on masque seulement le rootVisualElement
/// (display:none), on ne désactive jamais un GameObject.
/// </summary>
public class MicroscopeControlPanelController : MonoBehaviour
{
    [SerializeField] private UIDocument panelDocument;
    [SerializeField] private MicroscopeObservationController observation;
    [SerializeField] private GestionEchantillons gestionEchantillons;

    [Tooltip("Faux (défaut) : le panneau reste visible, ce qui permet de créer un échantillon AVANT d'observer. Vrai : visible seulement pendant l'observation.")]
    [SerializeField] private bool visibleSeulementEnObservation = false;

    [Header("Noms (name) des éléments dans l'UXML")]
    [SerializeField] private string nomBoutonX4 = "Bouton4x";
    [SerializeField] private string nomBoutonX10 = "Bouton10x";
    [SerializeField] private string nomBoutonX40 = "Bouton40x";
    [SerializeField] private string nomBoutonCreer = "BoutonCreerEchantillon";
    [SerializeField] private string nomBoutonSupprimer = "BoutonSupprimerEchantillon";

    private VisualElement boundRoot;
    private Button boutonX4;
    private Button boutonX10;
    private Button boutonX40;
    private Button boutonCreer;
    private Button boutonSupprimer;
    private bool lastVisible;

    private void Reset()
    {
        panelDocument = GetComponent<UIDocument>();
        observation = FindAnyObjectByType<MicroscopeObservationController>();
    }

    private void OnDisable()
    {
        Unbind();
    }

    private void Update()
    {
        EnsureBound();
        if (boundRoot == null) return;

        bool visible = !visibleSeulementEnObservation || (observation != null && observation.ObservationActive);
        if (visible == lastVisible) return;

        lastVisible = visible;
        boundRoot.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void EnsureBound()
    {
        if (panelDocument == null) return;

        VisualElement root = panelDocument.rootVisualElement;
        if (root == null || root == boundRoot) return;

        Unbind();
        boundRoot = root;

        boutonX4 = Bind(root, nomBoutonX4, SetX4);
        boutonX10 = Bind(root, nomBoutonX10, SetX10);
        boutonX40 = Bind(root, nomBoutonX40, SetX40);
        boutonCreer = Bind(root, nomBoutonCreer, CreateSample);
        boutonSupprimer = Bind(root, nomBoutonSupprimer, RemoveSample);

        boundRoot.style.display = visibleSeulementEnObservation ? DisplayStyle.None : DisplayStyle.Flex;
        lastVisible = !visibleSeulementEnObservation;
    }

    private Button Bind(VisualElement root, string elementName, System.Action action)
    {
        Button button = root.Q<Button>(elementName);
        if (button == null)
        {
            Debug.LogWarning($"[PanneauMicroscope] Bouton '{elementName}' introuvable dans l'UXML.");
            return null;
        }

        button.clicked += action;
        return button;
    }

    private void Unbind()
    {
        if (boutonX4 != null) boutonX4.clicked -= SetX4;
        if (boutonX10 != null) boutonX10.clicked -= SetX10;
        if (boutonX40 != null) boutonX40.clicked -= SetX40;
        if (boutonCreer != null) boutonCreer.clicked -= CreateSample;
        if (boutonSupprimer != null) boutonSupprimer.clicked -= RemoveSample;

        boutonX4 = boutonX10 = boutonX40 = boutonCreer = boutonSupprimer = null;
        boundRoot = null;
    }

    private void SetX4()
    {
        if (observation != null) observation.SetObjectiveX4();
    }

    private void SetX10()
    {
        if (observation != null) observation.SetObjectiveX10();
    }

    private void SetX40()
    {
        if (observation != null) observation.SetObjectiveX40();
    }

    private void CreateSample()
    {
        if (gestionEchantillons != null) gestionEchantillons.CreerEchantillon();
    }

    private void RemoveSample()
    {
        if (gestionEchantillons != null) gestionEchantillons.SupprimerEchantillon();
    }

#if UNITY_EDITOR
    public void ConfigureFromEditor(UIDocument document, MicroscopeObservationController observationController,
        GestionEchantillons echantillons)
    {
        panelDocument = document;
        observation = observationController;
        gestionEchantillons = echantillons;
    }
#endif
}