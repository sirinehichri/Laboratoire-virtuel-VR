using UnityEngine;
using UnityEngine.InputSystem;

public class MicroscopeVRObjectiveInput : MonoBehaviour
{
    [SerializeField] private MicroscopeObservationController observation;
    [SerializeField] private bool activeOnlyDuringObservation = true;
    [SerializeField] private InputActionReference cycleActionReference;

    private InputAction cycleAction;
    private int objectiveIndex = -1;

    private void Reset()
    {
        observation = GetComponentInParent<MicroscopeObservationController>();
    }

    private void OnEnable()
    {
        cycleAction = cycleActionReference != null ? cycleActionReference.action : null;
        if (cycleAction == null) return;

        cycleAction.Enable();
        cycleAction.performed -= OnCyclePerformed;
        cycleAction.performed += OnCyclePerformed;
    }

    private void OnDisable()
    {
        if (cycleAction != null)
        {
            cycleAction.performed -= OnCyclePerformed;
            cycleAction.Disable();
        }

        cycleAction = null;
    }

    private void OnCyclePerformed(InputAction.CallbackContext context)
    {
        if (observation == null) return;
        if (activeOnlyDuringObservation && !observation.ObservationActive) return;

        objectiveIndex = (objectiveIndex + 1) % 3;
        if (objectiveIndex == 0) observation.SetObjectiveX4();
        else if (objectiveIndex == 1) observation.SetObjectiveX10();
        else observation.SetObjectiveX40();
    }

#if UNITY_EDITOR
    public void ConfigureFromEditor(MicroscopeObservationController controller, InputActionReference action)
    {
        observation = controller;
        cycleActionReference = action;
        cycleAction = action != null ? action.action : null;
    }
#endif
}
