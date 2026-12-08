using UnityEngine;
using UnityEngine.InputSystem;

public class MicroscopeVRFocusInput : MonoBehaviour
{
    [SerializeField] private MicroscopeObservationController observation;
    [SerializeField] private float directionMultiplier = 1f;
    [SerializeField] private bool activeOnlyDuringObservation = true;

    [Header("Input Action VR")]
    [SerializeField] private InputActionReference thumbstickYReference;
    [SerializeField, Range(0f, 0.5f)] private float deadzone = 0.05f;

    private InputAction thumbstickY;

    private void Reset()
    {
        observation = GetComponentInParent<MicroscopeObservationController>();
    }

    private void OnEnable()
    {
        if (thumbstickYReference != null)
        {
            thumbstickY = thumbstickYReference.action;
            thumbstickY.Enable();
        }
    }

    private void OnDisable()
    {
        if (thumbstickY != null)
            thumbstickY.Disable();
    }

    private void Update()
    {
        if (observation == null || thumbstickY == null) return;
        if (activeOnlyDuringObservation && !observation.ObservationActive) return;

        float axis = thumbstickY.ReadValue<Vector2>().y;
        if (Mathf.Abs(axis) > deadzone)
            observation.AdjustFocus(axis * directionMultiplier);
    }

    public void AdjustFocus(float direction)
    {
        if (observation == null) return;
        if (activeOnlyDuringObservation && !observation.ObservationActive) return;

        observation.AdjustFocus(direction * directionMultiplier);
    }

#if UNITY_EDITOR
    public void ConfigureFromEditor(MicroscopeObservationController controller, InputActionReference action)
    {
        observation = controller;
        thumbstickYReference = action;
        thumbstickY = action != null ? action.action : null;
    }
#endif
}
