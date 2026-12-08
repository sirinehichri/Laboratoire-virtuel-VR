
using UnityEngine;

public class RotationTourelle : MonoBehaviour
{
    public Transform tourelleObjectifs;
    public float vitesseRotation = 180f;

    private Quaternion rotationCible;
    private bool rotationEnCours;

    void Start()
    {
        if (tourelleObjectifs == null)
            tourelleObjectifs = transform;

        rotationCible = tourelleObjectifs.localRotation;
    }

    void Update()
    {
        if (!rotationEnCours || tourelleObjectifs == null)
            return;

        tourelleObjectifs.localRotation = Quaternion.RotateTowards(
            tourelleObjectifs.localRotation,
            rotationCible,
            vitesseRotation * Time.deltaTime
        );

        if (Quaternion.Angle(
            tourelleObjectifs.localRotation, rotationCible) < 0.1f)
        {
            tourelleObjectifs.localRotation = rotationCible;
            rotationEnCours = false;
        }
    }

    public void TournerDe90Degres()
    {
        rotationCible *= Quaternion.Euler(0f, 90f, 0f);
        rotationEnCours = true;
    }

    public void TournerDe180Degres()
    {
        rotationCible *= Quaternion.Euler(0f, 180f, 0f);
        rotationEnCours = true;
    }
}
