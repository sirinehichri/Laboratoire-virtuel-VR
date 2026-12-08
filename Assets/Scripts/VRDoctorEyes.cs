using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// Mode VR / XR Device Simulator : place la caméra du XR Origin dans les yeux du Doctor.
///  - Au démarrage, le XR Origin est déplacé pour que la caméra soit à hauteur de sa tête, dans son axe.
///  - Ensuite le XR Origin accompagne les déplacements du Doctor ; la locomotion et la téléportation
///    du joueur restent possibles (elles s'ajoutent au déplacement du Doctor).
///  - Pendant la chute, la caméra suit la tête du Doctor ; elle est replacée dans ses yeux à la réanimation.
///  - Quand la caméra est près de sa tête, son chapeau / masque / cils sont cachés (ils gardent leur ombre).
/// Ce composant est désactivé en mode PC par ModeJeu. Aucun déplacement manuel de caméra n'est nécessaire.
/// </summary>
[DefaultExecutionOrder(100)]
public class VRDoctorEyes : MonoBehaviour
{
    [Header("Références (automatiques si vides)")]
    [SerializeField] private Transform racineXR;
    [SerializeField] private Camera cameraXR;
    [SerializeField] private DeplacementDoctor doctor;
    [SerializeField] private DoctorReactionController reaction;

    [Header("Yeux")]
    [SerializeField] private float avantYeux = 0.10f;
    [SerializeField] private float hauteurAuDessusTete = 0.07f;

    [Header("Comportement")]
    [SerializeField] private bool placerAuDemarrage = true;
    [SerializeField] private bool suivreLeDocteur = true;
    [SerializeField] private bool suivreLaTetePendantChute = true;
    [Tooltip("Sous cette distance (mètres) entre la caméra et la tête, les accessoires de tête sont cachés.")]
    [SerializeField] private float distanceMasquageTete = 0.6f;
    [Tooltip("Bascule entre « dans les yeux du Doctor » et « vue libre » (pour voir le Doctor marcher).")]
    [SerializeField] private Key toucheBascule = Key.F2;
    [Tooltip("Coché = dans les yeux du Doctor ; décoché = vue libre. Modifiable pendant le Play (ou touches V / F2 dans la fenêtre Game).")]
    [SerializeField] private bool dansLesYeux = true;

    private Transform corps;
    private Transform tete;
    private readonly List<Renderer> accessoires = new List<Renderer>();
    private bool accessoiresCaches;
    private bool initialise;
    private bool etatPrecedent = true;
    private bool etaitEnChute;
    private Vector3 dernierePosition;
    private float derniereRotationY;

    private void Start()
    {
        StartCoroutine(Initialiser());
    }

    private void OnDisable()
    {
        MasquerAccessoires(false);
    }

    private IEnumerator Initialiser()
    {
        // On attend que le simulateur / les Tracked Pose Driver aient donné une pose à la caméra.
        yield return null;
        yield return null;

        TrouverReferences();

        if (racineXR == null || cameraXR == null || corps == null)
        {
            Debug.LogWarning("[VRDoctorEyes] Caméra XR ou Doctor introuvable : la caméra n'est pas placée dans ses yeux.");
            yield break;
        }

        if (!placerAuDemarrage) dansLesYeux = false;
        etatPrecedent = dansLesYeux;

        if (dansLesYeux)
        {
            PlacerAuxYeux();
            Debug.Log("[VRDoctorEyes] Caméra XR placée dans les yeux du Doctor (« " + corps.name + " »). V ou F2 = vue libre.");
        }

        MemoriserDoctor();
        initialise = true;
    }

    private void TrouverReferences()
    {
        if (doctor == null) doctor = FindAnyObjectByType<DeplacementDoctor>(FindObjectsInactive.Include);
        if (reaction == null) reaction = FindAnyObjectByType<DoctorReactionController>(FindObjectsInactive.Include);

        Animator animator = null;
        if (doctor != null)
        {
            animator = doctor.GetComponentInChildren<Animator>(true);
            if (animator == null) animator = doctor.GetComponentInParent<Animator>();
        }

        if (animator == null)
        {
            foreach (Animator a in FindObjectsByType<Animator>(FindObjectsInactive.Include))
            {
                if (a.gameObject.name.StartsWith("Salute"))
                {
                    animator = a;
                    break;
                }
            }
        }

        if (animator != null)
        {
            corps = animator.transform;
            if (animator.isHuman) tete = animator.GetBoneTransform(HumanBodyBones.Head);
        }
        else if (doctor != null)
        {
            corps = doctor.transform;
        }

        accessoires.Clear();
        if (corps != null)
        {
            foreach (Renderer r in corps.GetComponentsInChildren<Renderer>(true))
            {
                string n = r.name.ToLowerInvariant();
                if (n.Contains("eye") || n.Contains("cap") || n.Contains("hair") || n.Contains("mask") || n.Contains("glass") ||
                    n.Contains("hat") || n.Contains("helmet") || n.Contains("lash") || n.Contains("brow") || n.Contains("teeth"))
                {
                    accessoires.Add(r);
                }
            }
        }

        if (cameraXR == null)
        {
            foreach (Camera c in FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (c.targetTexture == null && EstSousXR(c.transform))
                {
                    cameraXR = c;
                    break;
                }
            }
        }

        if (racineXR == null && cameraXR != null)
        {
            Transform t = cameraXR.transform;
            while (t != null && !t.name.StartsWith("XR Origin"))
                t = t.parent;

            racineXR = t;
        }
    }

    private static bool EstSousXR(Transform t)
    {
        while (t != null)
        {
            if (t.name.StartsWith("XR Origin")) return true;
            t = t.parent;
        }

        return false;
    }

    private Vector3 PositionYeux()
    {
        Vector3 racine = tete != null ? tete.position : corps.position + corps.up * 1.6f;
        return racine + corps.up * hauteurAuDessusTete + corps.forward * avantYeux;
    }

    private void PlacerAuxYeux()
    {
        // 1) Orientation : la caméra regarde dans la direction du Doctor.
        float cible = corps.eulerAngles.y;
        float ecart = Mathf.DeltaAngle(cameraXR.transform.eulerAngles.y, cible);
        racineXR.RotateAround(cameraXR.transform.position, Vector3.up, ecart);

        // 2) Position : la caméra va à hauteur des yeux.
        racineXR.position += PositionYeux() - cameraXR.transform.position;
        Physics.SyncTransforms();
    }

    private void MemoriserDoctor()
    {
        dernierePosition = corps.position;
        derniereRotationY = corps.eulerAngles.y;
    }

    private void LateUpdate()
    {
        // Bascule : touches V ou F2 (fenêtre Game active) ou case « Dans Les Yeux » de l'Inspector.
        if (Keyboard.current != null &&
            (Keyboard.current[Key.V].wasPressedThisFrame || Keyboard.current[toucheBascule].wasPressedThisFrame))
        {
            if (!initialise)
                Debug.LogWarning("[VRDoctorEyes] Touche reçue, mais le composant n'est pas initialisé (Doctor ou caméra XR introuvable).");

            dansLesYeux = !dansLesYeux;
        }

        if (!initialise || racineXR == null || cameraXR == null || corps == null) return;

        if (dansLesYeux != etatPrecedent)
        {
            etatPrecedent = dansLesYeux;
            Debug.Log("[VRDoctorEyes] " + (dansLesYeux ? "Retour dans les yeux du Doctor." : "Vue libre : le Doctor est visible."));

            if (dansLesYeux)
            {
                PlacerAuxYeux();
                MemoriserDoctor();
            }
            else
            {
                MasquerAccessoires(false);
            }
        }

        if (!dansLesYeux) return;

        bool enChute = reaction != null && reaction.EtatActuel != DoctorReactionController.Etat.Normal;

        if (enChute)
        {
            if (suivreLaTetePendantChute)
            {
                racineXR.position += PositionYeux() - cameraXR.transform.position;
                Physics.SyncTransforms();
            }

            etaitEnChute = true;
        }
        else
        {
            if (etaitEnChute)
            {
                // Réanimation : le Doctor est remis debout, la caméra retrouve ses yeux.
                etaitEnChute = false;
                PlacerAuxYeux();
            }
            else if (suivreLeDocteur)
            {
                Vector3 deplacement = corps.position - dernierePosition;
                deplacement.y = 0f;
                racineXR.position += deplacement;

                float rotation = Mathf.DeltaAngle(derniereRotationY, corps.eulerAngles.y);
                if (Mathf.Abs(rotation) > 0.0001f)
                    racineXR.RotateAround(cameraXR.transform.position, Vector3.up, rotation);

                Physics.SyncTransforms();
            }

            MemoriserDoctor();
        }

        float distance = Vector3.Distance(cameraXR.transform.position, PositionYeux());
        MasquerAccessoires(distance <= distanceMasquageTete);
    }

    private void MasquerAccessoires(bool masquer)
    {
        if (masquer == accessoiresCaches) return;

        accessoiresCaches = masquer;
        foreach (Renderer r in accessoires)
        {
            if (r != null)
                r.shadowCastingMode = masquer ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
    }
}
