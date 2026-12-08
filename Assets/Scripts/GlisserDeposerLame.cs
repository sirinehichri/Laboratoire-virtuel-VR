
using UnityEngine;
using UnityEngine.InputSystem;

public class GlisserDeposerLame : MonoBehaviour
{
    [Header("Configuration")]
    public Transform platineMicroscope;
    public Camera cameraPrincipale;

    private Collider colliderLame;
    private Collider colliderPlatine;
    private bool enDeplacement = false;
    private Plane planDeplacement;
    private Vector3 decalage;

    void Start()
    {
        colliderLame = GetComponent<Collider>();

        if (platineMicroscope != null)
        {
            colliderPlatine = platineMicroscope.GetComponent<Collider>();
        }

        if (cameraPrincipale == null)
        {
            cameraPrincipale = Camera.main;
        }

        if (colliderLame == null)
        {
            Debug.LogError("La lame doit posseder un Collider.");
        }

        if (colliderPlatine == null)
        {
            Debug.LogError("La platine doit posseder un Collider et etre assignee dans l'Inspector.");
        }

        if (cameraPrincipale == null)
        {
            Debug.LogError("Aucune camera principale trouvee.");
        }
    }

    void Update()
    {
        if (Mouse.current == null || cameraPrincipale == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            CommencerDeplacement();
        }

        if (enDeplacement && Mouse.current.leftButton.isPressed)
        {
            DeplacerLame();
        }

        if (enDeplacement && Mouse.current.leftButton.wasReleasedThisFrame)
        {
            DeposerLame();
        }
    }

    void CommencerDeplacement()
    {
        Ray rayon = cameraPrincipale.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        if (!Physics.Raycast(rayon, out RaycastHit hit))
            return;

        if (hit.transform != transform &&
            !hit.transform.IsChildOf(transform))
            return;

        if (colliderPlatine == null)
            return;

        planDeplacement = new Plane(
            Vector3.up,
            new Vector3(0f, colliderPlatine.bounds.max.y, 0f)
        );

        if (planDeplacement.Raycast(rayon, out float distance))
        {
            Vector3 point = rayon.GetPoint(distance);
            decalage = transform.position - point;
            enDeplacement = true;

            Debug.Log("Deplacement de la lame commence.");
        }
    }

    void DeplacerLame()
    {
        Ray rayon = cameraPrincipale.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        if (planDeplacement.Raycast(rayon, out float distance))
        {
            Vector3 point = rayon.GetPoint(distance);
            Vector3 nouvellePosition = point + decalage;

            transform.position = nouvellePosition;
        }
    }

    void DeposerLame()
    {
        enDeplacement = false;

        if (colliderPlatine == null || colliderLame == null)
            return;

        Bounds platine = colliderPlatine.bounds;
        Bounds lame = colliderLame.bounds;

        bool surPlatine =
            lame.center.x >= platine.min.x &&
            lame.center.x <= platine.max.x &&
            lame.center.z >= platine.min.z &&
            lame.center.z <= platine.max.z;

        if (surPlatine)
        {
            float hauteur = platine.max.y + lame.extents.y;

            transform.position = new Vector3(
                transform.position.x,
                transform.position.y + (hauteur - lame.center.y),
                transform.position.z
            );

            Debug.Log("Succes : lame deposee sur la platine !");
        }
        else
        {
            Debug.Log("Lame en dehors de la platine.");
        }
    }
}
