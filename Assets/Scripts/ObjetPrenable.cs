using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Marque un objet du laboratoire comme « prenable » par le Doctor (DeplacementDoctor).
/// À mettre sur n'importe quel objet : fioles, lames, boîtes, etc.
/// </summary>
public class ObjetPrenable : MonoBehaviour
{
    public static readonly List<ObjetPrenable> Tous = new List<ObjetPrenable>();

    public bool EstPris { get; private set; }

    private Rigidbody rb;
    private bool etaitKinematic;
    private bool utilisaitGravite;
    private Transform ancienParent;
    private Collider[] colliders;
    private bool[] etatColliders;

    private void OnEnable()
    {
        if (!Tous.Contains(this))
            Tous.Add(this);
    }

    private void OnDisable()
    {
        Tous.Remove(this);
    }

    public void Prendre(Transform main)
    {
        if (EstPris || main == null) return;

        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            etaitKinematic = rb.isKinematic;
            utilisaitGravite = rb.useGravity;
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        // Les colliders sont coupés pendant le transport pour ne pas pousser le Doctor.
        colliders = GetComponentsInChildren<Collider>();
        etatColliders = new bool[colliders.Length];
        for (int i = 0; i < colliders.Length; i++)
        {
            etatColliders[i] = colliders[i].enabled;
            colliders[i].enabled = false;
        }

        ancienParent = transform.parent;
        transform.SetParent(main, true);
        transform.position = main.position;
        EstPris = true;
    }

    public void Poser(Vector3 position)
    {
        if (!EstPris) return;

        transform.SetParent(ancienParent, true);
        transform.position = position;

        if (colliders != null)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                    colliders[i].enabled = etatColliders[i];
            }
        }

        if (rb != null)
        {
            rb.isKinematic = etaitKinematic;
            rb.useGravity = utilisaitGravite;
        }

        EstPris = false;
    }
}
