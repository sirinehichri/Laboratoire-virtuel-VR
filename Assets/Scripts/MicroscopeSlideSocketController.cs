using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class MicroscopeSlideSocketController : MonoBehaviour
{
    [SerializeField] private XRSocketInteractor slideSocket;
    [SerializeField] private MicroscopeObservationController observation;

    [Header("Événements VR")]
    [SerializeField] private UnityEvent<GameObject> onSlidePlaced;
    [SerializeField] private UnityEvent<GameObject> onSlideRemoved;

    private GameObject currentSlide;

    private void Reset()
    {
        slideSocket = GetComponent<XRSocketInteractor>();
        observation = GetComponentInParent<MicroscopeObservationController>();
    }

    private void OnEnable()
    {
        if (slideSocket == null) return;

        slideSocket.selectEntered.AddListener(OnSlidePlaced);
        slideSocket.selectExited.AddListener(OnSlideRemoved);
    }

    private void OnDisable()
    {
        if (slideSocket == null) return;

        slideSocket.selectEntered.RemoveListener(OnSlidePlaced);
        slideSocket.selectExited.RemoveListener(OnSlideRemoved);
    }

    private void Start()
    {
        UpdateObservation();
    }

    private void OnSlidePlaced(SelectEnterEventArgs args)
    {
        currentSlide = args.interactableObject != null ? args.interactableObject.transform.gameObject : null;
        onSlidePlaced?.Invoke(currentSlide);
        UpdateObservation();
    }

    private void OnSlideRemoved(SelectExitEventArgs args)
    {
        var removed = args.interactableObject != null ? args.interactableObject.transform.gameObject : null;
        currentSlide = null;
        onSlideRemoved?.Invoke(removed);
        UpdateObservation();
    }

    public void UpdateObservation()
    {
        if (observation != null)
            observation.SetObservationActive(slideSocket != null && slideSocket.hasSelection);
    }

    public GameObject CurrentSlide => currentSlide;
}
