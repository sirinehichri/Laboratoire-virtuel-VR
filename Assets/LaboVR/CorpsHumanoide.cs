using UnityEngine;

// Représentation simple : torse sous le casque, bras vers les manettes.
public class CorpsHumanoide : MonoBehaviour
{
    public Transform tete, mainGauche, mainDroite;
    public Transform torse, brasGauche, brasDroit;

    void LateUpdate()
    {
        if (tete == null) return;
        var avant = Vector3.ProjectOnPlane(tete.forward, Vector3.up);
        if (avant.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(avant);
        transform.position = tete.position;
        torse.localPosition = new Vector3(0f, -0.55f, -0.12f);
        Placer(brasGauche, -0.2f, mainGauche);
        Placer(brasDroit, 0.2f, mainDroite);
    }

    void Placer(Transform bras, float cote, Transform main)
    {
        if (main == null) return;
        var epaule = transform.TransformPoint(new Vector3(cote, -0.3f, -0.08f));
        var direction = main.position - epaule;
        bras.position = epaule + direction * 0.5f;
        bras.up = direction;
        bras.localScale = new Vector3(0.07f, direction.magnitude * 0.5f, 0.07f);
    }
}
