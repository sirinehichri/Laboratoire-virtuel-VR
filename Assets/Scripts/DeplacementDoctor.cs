using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

/// <summary>
/// Doctor : navigation NavMesh + animation Idle/Walk + prise d'objets du laboratoire.
///
/// CORRECTIONS par rapport à l'ancienne version :
/// - L'ancien script n'envoyait AUCUNE valeur à l'Animator : l'animation « walk » ne pouvait pas se jouer.
///   Ici la vitesse réelle de déplacement est envoyée au paramètre « Speed » (ou à un bool walk).
/// - Root Motion coupé : le NavMeshAgent déplace déjà le personnage (sinon glissement / double mouvement).
/// - Les flèches ne sont plus utilisées (elles servent déjà à PCPlayerController, donc le joueur ET le
///   Doctor bougeaient en même temps). Contrôle clavier optionnel sur I / J / K / L.
/// - Le Doctor peut prendre et poser des objets : touche E (voir ObjetPrenable).
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class DeplacementDoctor : MonoBehaviour
{
    [Header("Navigation (NavMesh)")]
    public Transform destination;
    public bool allerVersDestinationAuDemarrage = true;
    public float vitesse = 2f;
    public float distanceArret = 0.5f;

    [Header("Contrôle clavier (optionnel)")]
    [Tooltip("Désactivé par défaut. Si activé : I = avancer, K = reculer, J = gauche, L = droite.")]
    public bool controleClavier = false;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string parametreVitesse = "Speed";
    [SerializeField] private float seuilMarche = 0.1f;
    [SerializeField] private float lissage = 0.1f;

    [Header("Prendre des objets")]
    [SerializeField] private Transform mainAttache;
    [SerializeField] private float distancePrise = 1.8f;
    [SerializeField] private Key touchePrise = Key.E;
    [Tooltip("Rend automatiquement prenable tout objet de la scène qui possède un Rigidbody.")]
    [SerializeField] private bool rendreRigidbodiesPrenables = true;

    private NavMeshAgent agent;
    private Vector3 dernierePosition;
    private int hashVitesse;
    private bool aVitesse;
    private int hashMarche;
    private bool aMarche;
    private ObjetPrenable objetTenu;
    private ObjetPrenable objetCible;
    private bool avertiNavMesh;

    public bool TientUnObjet => objetTenu != null;

    private void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = vitesse;
        agent.stoppingDistance = distanceArret;

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            animator.applyRootMotion = false;
            ConfigurerAnimator();
        }
        else
        {
            Debug.LogWarning("[Doctor] Aucun Animator trouvé sur le Doctor ou ses enfants.");
        }

        if (mainAttache == null)
            mainAttache = TrouverMain();

        if (rendreRigidbodiesPrenables)
            RendrePrenables();

        dernierePosition = transform.position;

        if (allerVersDestinationAuDemarrage && destination != null)
            AllerVers(destination.position);
    }

    private void Update()
    {
        if (agent == null) return;

        if (controleClavier)
            GererClavier();

        GererCible();

        if (Keyboard.current != null && Keyboard.current[touchePrise].wasPressedThisFrame)
            ActionPrise();

        MettreAJourAnimation();
    }

    // ---------- Navigation ----------

    public void AllerVers(Vector3 position)
    {
        if (agent == null) return;

        if (!agent.isOnNavMesh)
        {
            if (!avertiNavMesh)
            {
                Debug.LogWarning("[Doctor] Le Doctor n'est pas sur un NavMesh. Bake le NavMesh du sol " +
                                 "(GameObject > AI > NavMesh Surface > Bake) et place le Doctor dessus.");
                avertiNavMesh = true;
            }
            return;
        }

        if (NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            position = hit.position;

        agent.isStopped = false;
        agent.SetDestination(position);
    }

    private void GererClavier()
    {
        Keyboard clavier = Keyboard.current;
        if (clavier == null) return;

        float h = 0f;
        float v = 0f;
        if (clavier.jKey.isPressed) h -= 1f;
        if (clavier.lKey.isPressed) h += 1f;
        if (clavier.iKey.isPressed) v += 1f;
        if (clavier.kKey.isPressed) v -= 1f;

        Vector3 direction = new Vector3(h, 0f, v);
        if (direction.sqrMagnitude <= 0f) return;

        direction.Normalize();

        if (agent.isOnNavMesh)
            agent.ResetPath();

        agent.Move(direction * vitesse * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 10f * Time.deltaTime);
    }

    // ---------- API pour le scénario ----------

    /// <summary>Vrai quand le Doctor est arrivé à sa destination (faux s'il n'est pas sur un NavMesh).</summary>
    public bool Arrive
    {
        get
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return false;
            return !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.15f;
        }
    }

    public void Arreter()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = true;
        }
    }

    public void TeleporterVers(Vector3 position)
    {
        if (agent == null || !agent.enabled || !agent.Warp(position))
            transform.position = position;
    }

    public void RegarderVers(Vector3 pointMonde)
    {
        Vector3 direction = pointMonde - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction);
    }

    // ---------- Animation ----------

    private void ConfigurerAnimator()
    {
        if (animator.runtimeAnimatorController == null)
        {
            Debug.LogWarning("[Doctor] L'Animator n'a pas d'Animator Controller.");
            return;
        }

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Float && p.name == parametreVitesse)
            {
                aVitesse = true;
                hashVitesse = p.nameHash;
                break;
            }
        }

        if (!aVitesse)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.type == AnimatorControllerParameterType.Float && p.name.ToLowerInvariant().Contains("speed"))
                {
                    aVitesse = true;
                    hashVitesse = p.nameHash;
                    break;
                }
            }
        }

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            string nom = p.name.ToLowerInvariant();
            if (p.type == AnimatorControllerParameterType.Bool && (nom.Contains("walk") || nom.Contains("marche")))
            {
                aMarche = true;
                hashMarche = p.nameHash;
                break;
            }
        }

        if (!aVitesse && !aMarche)
            Debug.LogWarning("[Doctor] Aucun paramètre « " + parametreVitesse + " » (float) ni bool « walk » dans l'Animator Controller. " +
                             "Lance le menu Laboratoire > 1 - Corriger le Doctor.");
    }

    private void MettreAJourAnimation()
    {
        if (animator == null) return;

        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float vitesseReelle = (transform.position - dernierePosition).magnitude / dt;
        dernierePosition = transform.position;

        if (aVitesse)
            animator.SetFloat(hashVitesse, vitesseReelle, lissage, dt);

        if (aMarche)
            animator.SetBool(hashMarche, vitesseReelle > seuilMarche);
    }

    // ---------- Prise d'objets ----------

    private void ActionPrise()
    {
        if (objetTenu != null)
        {
            PoserObjet();
            return;
        }

        ObjetPrenable plusProche = null;
        float meilleureDistance = float.MaxValue;

        foreach (ObjetPrenable objet in ObjetPrenable.Tous)
        {
            if (objet == null || objet.EstPris) continue;
            if (objet.transform.IsChildOf(transform)) continue;

            float d = Vector3.Distance(transform.position, objet.transform.position);
            if (d < meilleureDistance)
            {
                meilleureDistance = d;
                plusProche = objet;
            }
        }

        if (plusProche == null) return;

        if (meilleureDistance <= distancePrise)
        {
            PrendreObjet(plusProche);
        }
        else
        {
            // Trop loin : le Doctor marche jusqu'à l'objet puis le prend en arrivant.
            objetCible = plusProche;
            AllerVers(plusProche.transform.position);
        }
    }

    private void GererCible()
    {
        if (objetCible == null) return;

        if (objetCible.EstPris)
        {
            objetCible = null;
            return;
        }

        float d = Vector3.Distance(transform.position, objetCible.transform.position);
        if (d <= distancePrise)
        {
            PrendreObjet(objetCible);
            objetCible = null;
        }
    }

    public void PrendreObjet(ObjetPrenable objet)
    {
        if (objet == null || objetTenu != null || mainAttache == null) return;

        objet.Prendre(mainAttache);
        objetTenu = objet;
    }

    public void PoserObjet()
    {
        if (objetTenu == null) return;

        Vector3 position = transform.position + transform.forward * 0.6f + Vector3.up * 0.1f;
        objetTenu.Poser(position);
        objetTenu = null;
    }

    private Transform TrouverMain()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>())
        {
            string nom = t.name.ToLowerInvariant();
            if (nom.EndsWith("righthand") || nom == "hand_r" || nom == "hand.r" || nom == "r_hand" || nom.EndsWith("hand_r"))
                return t;
        }

        GameObject point = new GameObject("MainAttache");
        point.transform.SetParent(transform, false);
        point.transform.localPosition = new Vector3(0.3f, 1f, 0.5f);
        return point.transform;
    }

    private void RendrePrenables()
    {
        foreach (Rigidbody corps in FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude))
        {
            if (corps == null) continue;
            if (corps.transform.IsChildOf(transform)) continue;
            if (corps.GetComponentInParent<CharacterController>() != null) continue;
            if (corps.GetComponentInParent<NavMeshAgent>() != null) continue;
            if (corps.GetComponent<ObjetPrenable>() != null) continue;

            corps.gameObject.AddComponent<ObjetPrenable>();
        }
    }
}
