using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

/// <summary>
/// Le joueur EST le Doctor : il se déplace au clavier et la caméra est toujours dans ses yeux.
///  - Déplacement : ZQSD (AZERTY) ou flèches, Maj = courir.
///  - Regard : clic droit maintenu + souris (le curseur reste libre pour les boutons).
///  - Collisions : CharacterController (murs, meubles et sol à colliders), plus de NavMesh pour le joueur.
///  - Pendant l'observation : mouvement bloqué, le regard se tourne vers le microscope.
///  - Pendant la chute : la caméra suit la tête du Doctor.
/// À placer sur l'objet racine du Doctor (celui qui porte DoctorReactionController).
/// </summary>
[DisallowMultipleComponent]
public class DoctorPlayerController : MonoBehaviour
{
    [Header("Références (automatiques si vides)")]
    [SerializeField] private Camera cameraYeux;
    [SerializeField] private Animator animator;
    [SerializeField] private MicroscopeObservationController observation;
    [SerializeField] private UIDocument document;

    [Header("Yeux")]
    [SerializeField] private float champDeVision = 70f;
    [Tooltip("0 = automatique (hauteur de l'os de la tête).")]
    [SerializeField] private float hauteurYeux = 0f;
    [Tooltip("Avance de la caméra devant la tête (mètres) : augmente si tu vois l'intérieur du visage.")]
    [SerializeField] private float avantYeux = 0.10f;

    [Header("Clavier")]
    [SerializeField] private float vitesseMarche = 2f;
    [SerializeField] private float vitesseCourse = 3.4f;
    [SerializeField] private float acceleration = 14f;
    [SerializeField] private float gravite = -20f;

    [Header("Souris")]
    [SerializeField] private float sensibilite = 0.12f;
    [SerializeField] private float limitePitch = 80f;
    [Tooltip("Si coché : le curseur est verrouillé et la souris regarde toujours (Échap pour le libérer).")]
    [SerializeField] private bool regardToujoursActif;

    [Header("Animation")]
    [SerializeField] private string parametreVitesse = "Speed";
    [SerializeField] private float lissageAnimation = 0.1f;
    [SerializeField] private float vitesseAutoRegard = 140f;

    private CharacterController controleur;
    private Transform tete;
    private int hashVitesse;
    private bool aParametreVitesse;
    private float yaw;
    private float pitch;
    private Vector3 vitesseHorizontale;
    private float vitesseVerticale;
    private bool verrouille;
    private bool suivreTete;
    private bool aCible;
    private Vector3 pointRegard;
    private bool curseurVerrouille;
    private VisualElement masque;
    private bool masqueVisible;

    public bool Verrouille => verrouille;

    private void Awake()
    {
        // Unity appelle Awake même sur un composant DÉSACTIVÉ. En mode VR, ModeJeu désactive ce script : on ne doit alors rien faire
        // (sinon il coupait le suivi du casque, la locomotion, la navigation du Doctor...).
        if (!enabled) return;

        DesactiverConcurrents();
        TrouverReferences();
        ConfigurerControleur();
        CacherTete();
        yaw = transform.eulerAngles.y;
    }

    private void OnDisable()
    {
        AppliquerCurseur(false);
    }

    // ---------- Préparation ----------

    private void DesactiverConcurrents()
    {
        // Ces scripts pilotaient le Doctor ou la caméra : ils entrent en conflit avec le mode joueur.
        foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            if (mb == null || mb == this) continue;

            string nom = mb.GetType().Name;
            if (nom == "DeplacementDoctor" || nom == "DoctorEyeCamera" || nom == "DoctorKeyboardController" ||
                nom == "DoctorAnimSpeed" || nom == "DoctorPointOfView" || nom == "PCPlayerController")
            {
                mb.enabled = false;
            }
        }

        foreach (NavMeshAgent agent in GetComponentsInChildren<NavMeshAgent>(true))
            agent.enabled = false;

        // Le CharacterController remplace le collider capsule du Doctor.
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule != null) capsule.enabled = false;
    }

    private void TrouverReferences()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
            if (animator == null) animator = GetComponentInParent<Animator>();
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;

            if (animator.isHuman)
                tete = animator.GetBoneTransform(HumanBodyBones.Head);

            hashVitesse = Animator.StringToHash(parametreVitesse);
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.nameHash == hashVitesse) aParametreVitesse = true;
            }
        }

        if (observation == null)
            observation = FindAnyObjectByType<MicroscopeObservationController>();

        if (cameraYeux == null)
            cameraYeux = Camera.main;

        if (cameraYeux == null)
        {
            foreach (Camera c in FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                if (c.name == "Main Camera" && c.targetTexture == null)
                {
                    cameraYeux = c;
                    break;
                }
            }
        }

        if (cameraYeux != null)
        {
            cameraYeux.gameObject.SetActive(true);
            cameraYeux.enabled = true;
            cameraYeux.fieldOfView = champDeVision;
            cameraYeux.nearClipPlane = 0.05f;
        }
        else
        {
            Debug.LogWarning("[DoctorJoueur] Aucune caméra « Main Camera » trouvée pour les yeux du Doctor.");
        }

        if (hauteurYeux <= 0f)
        {
            float mesuree = tete != null ? tete.position.y - transform.position.y + 0.07f : 1.65f;
            hauteurYeux = Mathf.Clamp(mesuree, 1.2f, 2.2f);
        }
    }

    private void ConfigurerControleur()
    {
        controleur = GetComponent<CharacterController>();
        if (controleur == null)
            controleur = gameObject.AddComponent<CharacterController>();

        controleur.height = hauteurYeux + 0.12f;
        controleur.radius = 0.28f;
        controleur.center = new Vector3(0f, controleur.height * 0.5f, 0f);
        controleur.stepOffset = 0.3f;
        controleur.slopeLimit = 50f;
        controleur.skinWidth = 0.03f;
    }

    private void CacherTete()
    {
        // La tête ne doit pas gêner la vue : ces pièces ne sont plus dessinées (elles gardent leur ombre).
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            string n = r.name.ToLowerInvariant();
            if (n.Contains("eye") || n.Contains("cap") || n.Contains("hair") || n.Contains("mask") || n.Contains("glass") ||
                n.Contains("hat") || n.Contains("helmet") || n.Contains("lash") || n.Contains("brow") || n.Contains("teeth"))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
        }
    }

    // ---------- Boucle ----------

    private void Update()
    {
        MettreAJourMasque();

        if (Keyboard.current == null || Mouse.current == null) return;

        if (suivreTete)
        {
            AppliquerCurseur(false);
            return;
        }

        if (verrouille)
        {
            AppliquerCurseur(false);
            vitesseHorizontale = Vector3.zero;
            AutoRegard();
            MettreAJourAnimation(0f);
            return;
        }

        LireSouris();
        Deplacer();
    }

    private void LateUpdate()
    {
        PlacerCamera();
    }

    private void LireSouris()
    {
        bool regarde = regardToujoursActif || Mouse.current.rightButton.isPressed;

        if (regardToujoursActif && Keyboard.current.escapeKey.wasPressedThisFrame)
            regardToujoursActif = false;

        AppliquerCurseur(regarde);

        if (!regarde) return;

        Vector2 delta = Mouse.current.delta.ReadValue();
        yaw += delta.x * sensibilite;
        pitch = Mathf.Clamp(pitch - delta.y * sensibilite, -limitePitch, limitePitch);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private void Deplacer()
    {
        Keyboard k = Keyboard.current;

        // L'Input System lit la POSITION des touches : wKey = Z sur un clavier AZERTY.
        Vector2 entree = Vector2.zero;
        if (k.wKey.isPressed || k.upArrowKey.isPressed) entree.y += 1f;
        if (k.sKey.isPressed || k.downArrowKey.isPressed) entree.y -= 1f;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) entree.x -= 1f;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) entree.x += 1f;
        entree = Vector2.ClampMagnitude(entree, 1f);

        float vitesse = k.leftShiftKey.isPressed ? vitesseCourse : vitesseMarche;
        Vector3 voulu = (transform.right * entree.x + transform.forward * entree.y) * vitesse;
        vitesseHorizontale = Vector3.MoveTowards(vitesseHorizontale, voulu, acceleration * Time.deltaTime);

        if (controleur.isGrounded && vitesseVerticale < 0f)
            vitesseVerticale = -2f;

        vitesseVerticale += gravite * Time.deltaTime;

        if (controleur.enabled)
            controleur.Move((vitesseHorizontale + Vector3.up * vitesseVerticale) * Time.deltaTime);

        MettreAJourAnimation(new Vector3(controleur.velocity.x, 0f, controleur.velocity.z).magnitude);
    }

    private void AutoRegard()
    {
        if (!aCible) return;

        Vector3 oeil = transform.position + Vector3.up * hauteurYeux;
        Vector3 direction = pointRegard - oeil;
        if (direction.sqrMagnitude < 0.001f) return;

        direction.Normalize();
        float yawCible = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        float pitchCible = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg, -limitePitch, limitePitch);

        float pas = vitesseAutoRegard * Time.deltaTime;
        yaw = Mathf.MoveTowardsAngle(yaw, yawCible, pas);
        pitch = Mathf.MoveTowardsAngle(pitch, pitchCible, pas);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private void PlacerCamera()
    {
        if (cameraYeux == null) return;

        Vector3 position;
        Quaternion rotation = transform.rotation * Quaternion.Euler(pitch, 0f, 0f);

        if (suivreTete && tete != null)
        {
            // Chute : la caméra suit la tête du Doctor.
            position = tete.position + transform.up * 0.07f + transform.forward * avantYeux;
            rotation = Quaternion.Slerp(cameraYeux.transform.rotation, rotation, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
        else
        {
            position = transform.position + transform.up * hauteurYeux + transform.forward * avantYeux;
        }

        cameraYeux.transform.SetPositionAndRotation(position, rotation);
    }

    private void MettreAJourAnimation(float vitesse)
    {
        if (animator == null || !aParametreVitesse) return;
        animator.SetFloat(hashVitesse, vitesse, lissageAnimation, Time.deltaTime);
    }

    private void AppliquerCurseur(bool verrouiller)
    {
        if (verrouiller == curseurVerrouille) return;

        curseurVerrouille = verrouiller;
        Cursor.lockState = verrouiller ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !verrouiller;
    }

    // ---------- API pour le scénario ----------

    /// <summary>Bloque ou libère le déplacement du joueur.</summary>
    public void Verrouiller(bool actif)
    {
        verrouille = actif;
        vitesseHorizontale = Vector3.zero;

        if (!actif)
            aCible = false;
    }

    /// <summary>Le regard se tourne doucement vers ce point (joueur verrouillé).</summary>
    public void RegarderVers(Vector3 point)
    {
        pointRegard = point;
        aCible = true;
    }

    /// <summary>Avant la chute : plus de contrôle, la caméra suit la tête.</summary>
    public void PreparerChute()
    {
        verrouille = true;
        aCible = false;
        suivreTete = true;
        vitesseHorizontale = Vector3.zero;
        MettreAJourAnimation(0f);

        if (controleur != null)
            controleur.enabled = false;
    }

    /// <summary>Remet le Doctor à un endroit donné et rend le contrôle au joueur.</summary>
    public void Reinitialiser(Vector3 position, Quaternion rotation)
    {
        if (controleur != null)
            controleur.enabled = false;

        transform.SetPositionAndRotation(position, rotation);

        yaw = rotation.eulerAngles.y;
        pitch = 0f;
        vitesseHorizontale = Vector3.zero;
        vitesseVerticale = 0f;
        verrouille = false;
        suivreTete = false;
        aCible = false;

        if (controleur != null)
            controleur.enabled = true;
    }

    // ---------- Masque sombre autour du cercle de l'oculaire ----------

    private void MettreAJourMasque()
    {
        if (masque == null || masque.panel == null)
        {
            masque = null;

            if (document == null)
            {
                foreach (UIDocument d in FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude))
                {
                    if (d.visualTreeAsset != null && d.visualTreeAsset.name == "PanneauMicroscope")
                    {
                        document = d;
                        break;
                    }
                }
            }

            if (document == null || document.rootVisualElement == null) return;

            masque = document.rootVisualElement.Q<VisualElement>("MasqueOculaire");
            if (masque == null) return;

            masque.style.display = DisplayStyle.None;
            masqueVisible = false;
        }

        bool visible = verrouille && !suivreTete && observation != null && observation.ObservationActive;
        if (visible == masqueVisible) return;

        masqueVisible = visible;
        masque.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}