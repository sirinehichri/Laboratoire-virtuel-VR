using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// CORRECTION : ce fichier contenait une COPIE de DeplacerLame (glisser la lame à la souris),
/// donc aucune mise au point. Il pilote maintenant la mise au point de MicroscopeObservationController.
/// PC : touche R = avancer le focus, touche F = reculer (pendant l'observation).
/// La molette de la souris reste gérée par PCMicroscopeController.
/// </summary>
public class GestionnaireMiseAuPoint : MonoBehaviour
{
    [SerializeField] private MicroscopeObservationController observation;
    [SerializeField] private float vitesse = 1f;

    private void Awake()
    {
        if (observation == null)
            observation = FindAnyObjectByType<MicroscopeObservationController>();
    }

    private void Update()
    {
        if (observation == null || !observation.ObservationActive) return;
        if (Keyboard.current == null) return;

        float direction = 0f;
        if (Keyboard.current.rKey.isPressed) direction += 1f;
        if (Keyboard.current.fKey.isPressed) direction -= 1f;

        if (direction != 0f)
            observation.AdjustFocus(direction * vitesse);
    }
}
