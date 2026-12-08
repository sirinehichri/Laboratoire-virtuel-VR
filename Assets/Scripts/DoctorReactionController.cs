using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

/// <summary>
/// Séquence scénarisée « malaise puis perte de conscience » du Doctor.
/// - Si l'Animator contient un trigger de chute (Fall, Faint, Collapse, Chute, Malaise...), il est utilisé.
/// - Sinon : chute procédurale sur le rig existant (le Doctor vacille puis tombe à la renverse).
/// Le NavMeshAgent et DeplacementDoctor sont coupés pendant la séquence pour éviter les conflits.
/// Reanimer() remet le Doctor debout (réinitialisation du scénario).
/// </summary>
public class DoctorReactionController : MonoBehaviour
{
    public enum Etat { Normal, Malaise, Chute, Inconscient }

    [SerializeField] private Animator animator;
    [SerializeField] private string[] declencheursChute = { "Fall", "Faint", "Collapse", "Chute", "Malaise" };
    [SerializeField] private float dureeMalaise = 3f;
    [SerializeField] private float dureeChute = 1.4f;
    [Tooltip("Hauteur ajoutée au sol quand le Doctor est allongé (épaisseur du corps).")]
    [SerializeField] private float hauteurAuSol = 0.15f;

    [Header("Lieu de la chute")]
    [Tooltip("Repère vide posé sur une zone dégagée du sol (menu Laboratoire > 10). Pendant le malaise, le Doctor titube jusqu'à ce point, " +
             "puis tombe DANS LA DIRECTION de la flèche bleue (Z) du repère. Vide = il tombe sur place.")]
    [SerializeField] private Transform zoneChute;

    public UnityEvent surMalaise;
    public UnityEvent surInconscient;

    public Etat EtatActuel { get; private set; }

    private NavMeshAgent agent;
    private DeplacementDoctor deplacement;
    private DoctorPlayerController joueur;
    private Vector3 positionInitiale;
    private Quaternion rotationInitiale;
    private Coroutine sequence;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        deplacement = GetComponent<DeplacementDoctor>();
        joueur = GetComponent<DoctorPlayerController>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        positionInitiale = transform.position;
        rotationInitiale = transform.rotation;
        EtatActuel = Etat.Normal;
    }

    public void DeclencherMalaise()
    {
        if (EtatActuel != Etat.Normal) return;
        sequence = StartCoroutine(SequenceMalaise());
    }

    public void Reanimer()
    {
        if (sequence != null)
        {
            StopCoroutine(sequence);
            sequence = null;
        }

        // Mode Doctor joueur : on rend le contrôle au joueur à la position de départ (pas de NavMeshAgent).
        if (joueur != null && joueur.isActiveAndEnabled)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.Rebind();
                animator.Update(0f);
            }

            joueur.Reinitialiser(positionInitiale, rotationInitiale);
            EtatActuel = Etat.Normal;
            return;
        }

        transform.SetPositionAndRotation(positionInitiale, rotationInitiale);

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.Rebind();
            animator.Update(0f);
        }

        if (agent != null)
        {
            agent.enabled = true;
            agent.Warp(positionInitiale);
        }

        if (deplacement != null)
            deplacement.enabled = true;

        EtatActuel = Etat.Normal;
    }

    private IEnumerator SequenceMalaise()
    {
        EtatActuel = Etat.Malaise;
        surMalaise.Invoke();

        if (joueur != null && joueur.isActiveAndEnabled)
            joueur.PreparerChute();

        if (deplacement != null)
        {
            if (deplacement.enabled) deplacement.Arreter();
            deplacement.enabled = false;
        }

        if (agent != null)
            agent.enabled = false;

        // Phase 1 : le Doctor vacille de plus en plus (et titube vers la zone de chute si elle est définie).
        Vector3 depart = transform.position;
        Quaternion rotationDepart = transform.rotation;
        Vector3 cible = depart;
        Quaternion rotationCible = rotationDepart;

        if (zoneChute != null)
        {
            cible = new Vector3(zoneChute.position.x, depart.y, zoneChute.position.z);
            // Le Doctor tombe à la renverse : son dos est tourné vers la direction de la flèche bleue du repère.
            rotationCible = Quaternion.Euler(0f, zoneChute.eulerAngles.y + 180f, 0f);
        }

        float t = 0f;
        while (t < dureeMalaise)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dureeMalaise);
            float lisse = Mathf.SmoothStep(0f, 1f, k);
            float angle = Mathf.Sin(t * 6f) * 9f * k;

            transform.rotation = Quaternion.Slerp(rotationDepart, rotationCible, lisse) * Quaternion.Euler(angle * 0.5f, 0f, angle);

            if (zoneChute != null)
                transform.position = Vector3.Lerp(depart, cible, lisse);

            yield return null;
        }

        transform.SetPositionAndRotation(cible, rotationCible);

        // Phase 2 : la chute.
        EtatActuel = Etat.Chute;

        int declencheur = TrouverDeclencheur();
        if (declencheur != 0)
        {
            animator.SetTrigger(declencheur);
            yield return new WaitForSeconds(dureeChute);
        }
        else
        {
            Vector3 p0 = transform.position;
            Quaternion r0 = transform.rotation;
            Quaternion r1 = Quaternion.AngleAxis(-90f, transform.right) * r0;
            Vector3 p1 = p0 + Vector3.up * hauteurAuSol;

            t = 0f;
            while (t < dureeChute)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / dureeChute);
                k = k * k; // accélération : la chute s'accélère
                transform.rotation = Quaternion.Slerp(r0, r1, k);
                transform.position = Vector3.Lerp(p0, p1, k);
                yield return null;
            }
        }

        // Phase 3 : le Doctor reste inconscient jusqu'à Reanimer().
        EtatActuel = Etat.Inconscient;
        surInconscient.Invoke();
        sequence = null;
    }

    private int TrouverDeclencheur()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return 0;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.type != AnimatorControllerParameterType.Trigger) continue;

            string nom = p.name.ToLowerInvariant();
            foreach (string cherche in declencheursChute)
            {
                if (!string.IsNullOrEmpty(cherche) && nom == cherche.ToLowerInvariant())
                    return p.nameHash;
            }
        }

        return 0;
    }
}
