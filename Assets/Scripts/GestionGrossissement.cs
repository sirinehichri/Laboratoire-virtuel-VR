using UnityEngine;

/// <summary>
/// CORRECTION : l'ancienne version changeait le FOV de Camera.main (la caméra du JOUEUR) quand
/// aucune caméra n'était assignée, et recalculait un FOV différent de MicroscopeObservationController.
/// Ce script délègue maintenant TOUT à MicroscopeObservationController (FOV de la caméra
/// microscopique uniquement : X4 = 60, X10 = 24, X40 = 6).
/// </summary>
public class GestionGrossissement : MonoBehaviour
{
    [Tooltip("Obsolète : conservé seulement pour ne pas perdre la référence sérialisée dans la scène.")]
    public Camera cameraObservation;

    [SerializeField] private MicroscopeObservationController observation;

    private void Awake()
    {
        if (observation == null)
            observation = FindAnyObjectByType<MicroscopeObservationController>();
    }

    public void Choisir4x()
    {
        if (observation != null) observation.SetObjectiveX4();
    }

    public void Choisir10x()
    {
        if (observation != null) observation.SetObjectiveX10();
    }

    public void Choisir40x()
    {
        if (observation != null) observation.SetObjectiveX40();
    }
}
