using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Permet d'interagir avec le Doctor : clic gauche en mode PC (raycast depuis la caméra principale),
/// ou sélection avec un XR Ray Interactor si un XRSimpleInteractable est présent sur le Doctor.
/// Le Doctor se tourne vers le joueur et affiche une réplique selon l'étape du scénario.
/// Le Doctor doit avoir un Collider (le menu Laboratoire > 4 en ajoute un si besoin).
/// </summary>
public class InteractionDoctor : MonoBehaviour
{
    [SerializeField] private LaboratoryScenarioManager scenario;
    [SerializeField] private float distanceMax = 8f;

    private DeplacementDoctor deplacement;
    private DoctorReactionController reaction;
    private XRSimpleInteractable interactableXR;

    private void Awake()
    {
        deplacement = GetComponent<DeplacementDoctor>();
        reaction = GetComponent<DoctorReactionController>();
        interactableXR = GetComponent<XRSimpleInteractable>();
        if (scenario == null) scenario = FindAnyObjectByType<LaboratoryScenarioManager>();
    }

    private void OnEnable()
    {
        if (interactableXR != null)
            interactableXR.selectEntered.AddListener(OnSelectXR);
    }

    private void OnDisable()
    {
        if (interactableXR != null)
            interactableXR.selectEntered.RemoveListener(OnSelectXR);
    }

    private void OnSelectXR(SelectEnterEventArgs args)
    {
        Camera camera = Camera.main;
        Interagir(camera != null ? camera.transform.position : transform.position + transform.forward);
    }

    private void Update()
    {
        Mouse souris = Mouse.current;
        if (souris == null || !souris.leftButton.wasPressedThisFrame) return;

        Camera camera = Camera.main;
        if (camera == null) return;

        Ray rayon = camera.ScreenPointToRay(souris.position.ReadValue());
        if (Physics.Raycast(rayon, out RaycastHit hit, distanceMax) && hit.transform.IsChildOf(transform))
            Interagir(camera.transform.position);
    }

    public void Interagir(Vector3 positionJoueur)
    {
        if (reaction != null && reaction.EtatActuel != DoctorReactionController.Etat.Normal)
        {
            if (scenario != null) scenario.AfficherMessage("Le docteur est inconscient.");
            return;
        }

        if (deplacement != null)
            deplacement.RegarderVers(positionJoueur);

        if (scenario != null)
            scenario.AfficherMessage(scenario.RepliqueDocteur());
    }
}
