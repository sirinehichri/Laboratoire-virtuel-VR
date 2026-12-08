using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// <summary>
/// Vue « yeux du Doctor » : une caméra placée à hauteur de sa tête (elle suit l'os de la tête, donc
/// elle bouge avec la marche et tombe avec lui pendant le malaise).
/// - Touche V : bascule entre la caméra du joueur et la caméra du Doctor.
/// - Pendant l'étape Observation du scénario, la vue passe automatiquement dans les yeux du Doctor,
///   qui regarde vers le microscope ; le cercle de l'oculaire s'affiche au centre sur un fond sombre.
/// À mettre sur n'importe quel objet actif (par ex. LaboratoryScenario). Tout se retrouve automatiquement.
/// </summary>
public class DoctorPointOfView : MonoBehaviour
{
    [Header("Références (automatiques si vides)")]
    [SerializeField] private DeplacementDoctor doctor;
    [SerializeField] private LaboratoryScenarioManager scenario;
    [SerializeField] private MicroscopeObservationController observation;
    [SerializeField] private Camera cameraJoueur;
    [SerializeField] private UIDocument document;
    [Tooltip("Objet que le Doctor regarde pendant l'observation (par défaut : Retro_laboratory_Microscope).")]
    [SerializeField] private Transform microscope;

    [Header("Caméra des yeux")]
    [SerializeField] private float champDeVision = 70f;
    [Tooltip("Hauteur au-dessus de l'os de la tête (mètres).")]
    [SerializeField] private float hauteurAuDessusTete = 0.08f;
    [Tooltip("Avance devant la tête (mètres) : augmente si tu vois l'intérieur du visage.")]
    [SerializeField] private float avantTete = 0.12f;
    [SerializeField] private float lissage = 18f;

    [Header("Regard vers le microscope")]
    [Tooltip("Hauteur (mètres) au-dessus de la base du microscope visée par le Doctor.")]
    [SerializeField] private float hauteurOculaire = 0.9f;
    [SerializeField] private float vitesseRegard = 4f;

    [Header("Commandes et scénario")]
    [SerializeField] private Key toucheBascule = Key.V;
    [SerializeField] private bool vueDocteurPendantObservation = true;
    [SerializeField] private bool vueDocteurPendantIncident = true;
    [SerializeField] private string nomMasque = "MasqueOculaire";

    public bool VueDocteurActive { get; private set; }

    private Camera cameraYeux;
    private AudioListener ecouteurYeux;
    private AudioListener ecouteurJoueur;
    private Transform corps;
    private Transform tete;
    private EtapeScenario etapeCourante = EtapeScenario.Introduction;
    private Vector3 positionLissee;
    private Quaternion rotationLissee;
    private bool aPose;
    private VisualElement masque;
    private bool masqueVisible;

    private void OnEnable()
    {
        Resoudre();

        if (scenario != null)
        {
            etapeCourante = scenario.Etape;
            scenario.EtapeChangee += OnEtape;
        }
    }

    private void OnDisable()
    {
        if (scenario != null)
            scenario.EtapeChangee -= OnEtape;

        if (VueDocteurActive)
            Basculer(false);
    }

    private void OnDestroy()
    {
        if (cameraYeux != null)
            Destroy(cameraYeux.gameObject);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toucheBascule].wasPressedThisFrame)
            Basculer(!VueDocteurActive);

        MettreAJourMasque();
    }

    private void LateUpdate()
    {
        if (VueDocteurActive)
            MettreAJourCamera();
    }

    // ---------- Scénario ----------

    private void OnEtape(EtapeScenario etape)
    {
        etapeCourante = etape;

        switch (etape)
        {
            case EtapeScenario.Observation:
                Basculer(vueDocteurPendantObservation);
                break;

            case EtapeScenario.Incident:
                Basculer(vueDocteurPendantIncident);
                break;

            default:
                Basculer(false);
                break;
        }
    }

    // ---------- Bascule des caméras ----------

    public void Basculer(bool actif)
    {
        if (actif == VueDocteurActive) return;

        if (actif && !PreparerCamera())
            return;

        VueDocteurActive = actif;
        aPose = false;

        if (cameraYeux != null)
            cameraYeux.enabled = actif;

        if (ecouteurYeux != null)
            ecouteurYeux.enabled = actif;

        if (cameraJoueur != null)
        {
            cameraJoueur.enabled = !actif;
            if (ecouteurJoueur != null)
                ecouteurJoueur.enabled = !actif;
        }

        if (actif)
            MettreAJourCamera();
    }

    private bool PreparerCamera()
    {
        Resoudre();

        if (doctor == null)
        {
            Debug.LogWarning("[VueDocteur] Aucun DeplacementDoctor trouvé dans la scène.");
            return false;
        }

        if (corps == null || tete == null)
            TrouverTete();

        if (cameraYeux == null)
        {
            GameObject go = new GameObject("DoctorEyeCamera");
            cameraYeux = go.AddComponent<Camera>();
            cameraYeux.fieldOfView = champDeVision;
            cameraYeux.nearClipPlane = 0.05f;
            cameraYeux.farClipPlane = 200f;
            cameraYeux.clearFlags = CameraClearFlags.Skybox;
            cameraYeux.enabled = false;

            ecouteurYeux = go.AddComponent<AudioListener>();
            ecouteurYeux.enabled = false;
        }

        return true;
    }

    private void MettreAJourCamera()
    {
        if (cameraYeux == null || corps == null) return;

        Vector3 racineTete = tete != null ? tete.position : corps.position + corps.up * 1.6f;
        Vector3 cible = racineTete + corps.up * hauteurAuDessusTete + corps.forward * avantTete;
        Quaternion orientation = corps.rotation;

        // Pendant l'observation, le Doctor regarde vers le microscope.
        if (etapeCourante == EtapeScenario.Observation && microscope != null)
        {
            Vector3 direction = microscope.position + Vector3.up * hauteurOculaire - cible;
            if (direction.sqrMagnitude > 0.0001f)
                orientation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        if (!aPose)
        {
            positionLissee = cible;
            rotationLissee = orientation;
            aPose = true;
        }
        else
        {
            positionLissee = Vector3.Lerp(positionLissee, cible, 1f - Mathf.Exp(-lissage * Time.deltaTime));
            rotationLissee = Quaternion.Slerp(rotationLissee, orientation, 1f - Mathf.Exp(-vitesseRegard * Time.deltaTime));
        }

        cameraYeux.transform.SetPositionAndRotation(positionLissee, rotationLissee);
    }

    // ---------- Recherche des références ----------

    private void Resoudre()
    {
        if (doctor == null) doctor = FindAnyObjectByType<DeplacementDoctor>();
        if (scenario == null) scenario = FindAnyObjectByType<LaboratoryScenarioManager>();
        if (observation == null) observation = FindAnyObjectByType<MicroscopeObservationController>();

        if (cameraJoueur == null) cameraJoueur = Camera.main;
        if (cameraJoueur != null && ecouteurJoueur == null)
            ecouteurJoueur = cameraJoueur.GetComponent<AudioListener>();

        if (microscope == null)
        {
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            {
                if (t.name.StartsWith("Retro_laboratory_Microscope"))
                {
                    microscope = t;
                    break;
                }
            }
        }
    }

    private void TrouverTete()
    {
        Animator animator = doctor.GetComponentInChildren<Animator>();
        if (animator == null) animator = doctor.GetComponentInParent<Animator>();

        corps = animator != null ? animator.transform : doctor.transform;
        tete = null;

        if (animator != null && animator.isHuman)
            tete = animator.GetBoneTransform(HumanBodyBones.Head);

        if (tete == null)
        {
            foreach (Transform t in corps.GetComponentsInChildren<Transform>())
            {
                if (t.name.ToLowerInvariant().EndsWith("head"))
                {
                    tete = t;
                    break;
                }
            }
        }

        if (tete == null)
            Debug.LogWarning("[VueDocteur] Os de la tête introuvable : la caméra est placée à 1,6 m au-dessus du Doctor.");
    }

    // ---------- Masque sombre autour du cercle ----------

    private void MettreAJourMasque()
    {
        LierMasque();
        if (masque == null) return;

        bool visible = VueDocteurActive && observation != null && observation.ObservationActive;
        if (visible == masqueVisible) return;

        masqueVisible = visible;
        masque.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void LierMasque()
    {
        if (masque != null && masque.panel != null) return;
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

        if (document == null) return;

        VisualElement racine = document.rootVisualElement;
        if (racine == null) return;

        masque = racine.Q<VisualElement>(nomMasque);
        if (masque != null)
        {
            masque.style.display = DisplayStyle.None;
            masqueVisible = false;
        }
    }
}
