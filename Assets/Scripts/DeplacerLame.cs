
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(Collider))]
public class DeplacerLame : MonoBehaviour
{
    private Rigidbody rb;
    private Camera cam;

    private bool enDeplacement = false;
    private float hauteur;
    private Vector3 decalage;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        cam = Camera.main;
    }

    void Update()
    {
        if (cam == null || Mouse.current == null)
            return;

        // Prendre la lame avec le clic gauche
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Ray rayon = cam.ScreenPointToRay(
                Mouse.current.position.ReadValue()
            );

            if (Physics.Raycast(rayon, out RaycastHit hit))
            {
                if (hit.transform == transform)
                {
                    enDeplacement = true;

                    hauteur = transform.position.y;
                    decalage = transform.position - hit.point;

                    rb.isKinematic = true;
                    rb.useGravity = false;
                }
            }
        }

        // Déplacer la lame
        if (enDeplacement)
        {
            Ray rayon = cam.ScreenPointToRay(
                Mouse.current.position.ReadValue()
            );

            Plane plan = new Plane(
                Vector3.up,
                new Vector3(0, hauteur, 0)
            );

            if (plan.Raycast(rayon, out float distance))
            {
                Vector3 position = rayon.GetPoint(distance);

                transform.position = new Vector3(
                    position.x + decalage.x,
                    hauteur,
                    position.z + decalage.z
                );
            }
        }

        // Relâcher la lame
        if (Mouse.current.leftButton.wasReleasedThisFrame
            && enDeplacement)
        {
            enDeplacement = false;
            rb.isKinematic = false;
            rb.useGravity = true;
        }
    }
}
