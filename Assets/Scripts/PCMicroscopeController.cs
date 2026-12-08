using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Interaction PC (sans casque) avec le microscope : prendre la lame à la souris,
/// la poser sur la platine (socket), régler X4/X10/X40 et la mise au point.
/// </summary>
public class PCMicroscopeController : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject slide;
    [SerializeField] private XRSocketInteractor slideSocket;
    [SerializeField] private MicroscopeObservationController observation;

    [Header("PC - déplacement de la lame")]
    [SerializeField] private float slideHeightOffset = 0.02f;
    [SerializeField] private float socketSnapDistance = 0.45f;
    [SerializeField] private float raycastDistance = 5f;

    [Header("PC - mise au point (molette)")]
    [Tooltip("Variation de la mise au point (0..1) à chaque cran de molette.")]
    [SerializeField] private float wheelFocusStep = 0.05f;

    private Rigidbody slideRigidbody;
    private bool dragging;
    private bool placedInSocket;
    private Vector3 originalSlidePosition;
    private Quaternion originalSlideRotation;
    private bool originalKinematic;
    private bool originalUseGravity;

    private void Reset()
    {
        observation = GetComponentInParent<MicroscopeObservationController>();
    }

    private void Awake()
    {
        // Unity appelle Awake même sur un composant DÉSACTIVÉ. En mode VR, ModeJeu désactive ce script : on ne doit alors rien faire
        // (sinon il coupait le suivi du casque, la locomotion, la navigation du Doctor...).
        if (!enabled) return;

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (observation == null)
            Debug.LogWarning("[PCMicroscope] 'observation' n'est pas assigné dans l'Inspector.");

        if (slide != null)
        {
            slideRigidbody = slide.GetComponent<Rigidbody>();
            originalSlidePosition = slide.transform.position;
            originalSlideRotation = slide.transform.rotation;

            if (slideRigidbody != null)
            {
                originalKinematic = slideRigidbody.isKinematic;
                originalUseGravity = slideRigidbody.useGravity;
            }
        }
        else
        {
            Debug.LogWarning("[PCMicroscope] 'slide' (Lame_Observation) n'est pas assigné dans l'Inspector.");
        }

        if (observation != null)
            observation.SetObservationActive(false);
    }

    private void Update()
    {
        if (Mouse.current == null || Keyboard.current == null || observation == null) return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame && (placedInSocket || dragging))
            ExitObservation();

        if (placedInSocket)
        {
            float wheel = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f)
                observation.SetFocus(observation.Focus + Mathf.Sign(wheel) * wheelFocusStep);

            if (Keyboard.current.digit1Key.wasPressedThisFrame) observation.SetObjectiveX4();
            if (Keyboard.current.digit2Key.wasPressedThisFrame) observation.SetObjectiveX10();
            if (Keyboard.current.digit3Key.wasPressedThisFrame) observation.SetObjectiveX40();
            if (Keyboard.current.digit4Key.wasPressedThisFrame) observation.SetObjectiveIndex(3); // X100

            if (Keyboard.current.enterKey.wasPressedThisFrame)
                observation.SetObservationActive(true);
        }

        if (Mouse.current.leftButton.wasPressedThisFrame)
            TryBeginDrag();

        if (dragging && Mouse.current.leftButton.isPressed)
            DragSlide();

        if (dragging && Mouse.current.leftButton.wasReleasedThisFrame)
            TryPlaceSlide();
    }

    private Camera GetPlayerCamera()
    {
        if (playerCamera != null && playerCamera.isActiveAndEnabled)
            return playerCamera;

        return Camera.main;
    }

    private void TryBeginDrag()
    {
        Camera cam = GetPlayerCamera();
        if (cam == null || slide == null) return;

        // Curseur libre -> on vise sous le curseur ; curseur verrouillé (clic droit) -> centre de l'écran.
        Ray ray = Cursor.lockState == CursorLockMode.Locked
            ? new Ray(cam.transform.position, cam.transform.forward)
            : cam.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (!Physics.Raycast(ray, out RaycastHit hit, raycastDistance, ~0, QueryTriggerInteraction.Ignore))
            return;

        bool hitSlide = hit.transform == slide.transform || hit.transform.IsChildOf(slide.transform);
        if (!hitSlide) return;

        dragging = true;
        placedInSocket = false;
        observation.SetObservationActive(false);

        if (slideRigidbody != null)
        {
            slideRigidbody.isKinematic = true;
            slideRigidbody.useGravity = false;
        }
    }

    private void DragSlide()
    {
        Camera cam = GetPlayerCamera();
        if (cam == null || slide == null) return;

        Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane plane = slideSocket != null
            ? new Plane(Vector3.up, slideSocket.transform.position + Vector3.up * slideHeightOffset)
            : new Plane(Vector3.up, slide.transform.position);

        if (plane.Raycast(ray, out float distance))
            slide.transform.position = ray.GetPoint(distance);
    }

    private void TryPlaceSlide()
    {
        dragging = false;

        if (slideSocket == null)
        {
            RestoreSlide();
            return;
        }

        Transform attach = slideSocket.attachTransform != null ? slideSocket.attachTransform : slideSocket.transform;
        float distance = Vector3.Distance(slide.transform.position, attach.position);

        if (distance <= socketSnapDistance)
        {
            slide.transform.SetPositionAndRotation(attach.position, attach.rotation);

            if (slideRigidbody != null)
            {
                slideRigidbody.isKinematic = true;
                slideRigidbody.useGravity = false;
            }

            placedInSocket = true;
            observation.SetObservationActive(true);
        }
        else
        {
            RestoreSlide();
        }
    }

    private void RestoreSlide()
    {
        if (slideRigidbody != null)
        {
            slideRigidbody.isKinematic = originalKinematic;
            slideRigidbody.useGravity = originalUseGravity;
        }

        if (!placedInSocket && slide != null)
            slide.transform.SetPositionAndRotation(originalSlidePosition, originalSlideRotation);

        placedInSocket = false;
        observation.SetObservationActive(false);
    }

    private void ExitObservation()
    {
        dragging = false;
        placedInSocket = false;
        observation.SetObservationActive(false);

        if (slideRigidbody != null)
        {
            slideRigidbody.isKinematic = originalKinematic;
            slideRigidbody.useGravity = originalUseGravity;
        }

        if (slide != null)
            slide.transform.SetPositionAndRotation(originalSlidePosition, originalSlideRotation);
    }

#if UNITY_EDITOR
    public void ConfigureFromEditor(Camera camera, GameObject slideObject, XRSocketInteractor socket, MicroscopeObservationController microscope)
    {
        playerCamera = camera;
        slide = slideObject;
        slideSocket = socket;
        observation = microscope;
    }
#endif
}
