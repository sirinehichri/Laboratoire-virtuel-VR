using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Gère la vue microscopique : caméra dédiée + RenderTexture, objectifs X4/X10/X40
/// (FOV de la caméra microscopique UNIQUEMENT) et mise au point.
/// L'oculaire est affiché dans un élément UI Toolkit (pas de Canvas / RawImage).
/// </summary>
public class MicroscopeObservationController : MonoBehaviour
{
    [System.Serializable]
    public class ObjectiveSetting
    {
        public string label;
        [Range(0.1f, 100f)] public float magnification = 4f;
        [Range(1f, 179f)] public float fieldOfView = 60f;
    }

    [Header("Vue microscopique")]
    [SerializeField] private Camera observationCamera;
    [SerializeField] private RenderTexture observationRenderTexture;

    [Header("Oculaire (UI Toolkit)")]
    [Tooltip("UIDocument qui contient l'élément de l'oculaire (même UIDocument que le panneau possible).")]
    [SerializeField] private UIDocument ocularDocument;
    [Tooltip("Nom (name) de l'élément UXML qui affiche l'image du microscope.")]
    [SerializeField] private string ocularElementName = "OculaireImage";

    [Header("Objectifs")]
    [SerializeField] private ObjectiveSetting[] objectives =
    {
        new ObjectiveSetting { label = "X4", magnification = 4f, fieldOfView = 60f },
        new ObjectiveSetting { label = "X10", magnification = 10f, fieldOfView = 24f },
        new ObjectiveSetting { label = "X40", magnification = 40f, fieldOfView = 6f }
    };

    [Header("Mise au point")]
    [SerializeField, Range(0f, 1f)] private float focus = 0.5f;
    [SerializeField, Min(0f)] private float focusSpeed = 0.35f;
    [SerializeField] private Vector2 focusRange = new Vector2(-0.08f, 0.08f);

    [Header("Observation")]
    [SerializeField] private bool observationActive;

    private int objectiveIndex;
    private Vector3 baseLocalPosition;
    private VisualElement ocularElement;

    public float Magnification => objectives != null && objectives.Length > 0 ? objectives[objectiveIndex].magnification : 0f;
    public string ObjectiveLabel => objectives != null && objectives.Length > 0 ? objectives[objectiveIndex].label : "";
    public float Focus => focus;
    public int ObjectiveCount => objectives != null ? objectives.Length : 0;
    public int ObjectiveIndex => objectiveIndex;
    public bool ObservationActive => observationActive;

    public Camera ObservationCamera => observationCamera;
    public RenderTexture ObservationRenderTexture => observationRenderTexture;

    private void Reset()
    {
        observationCamera = GetComponentInChildren<Camera>(true);
    }

    private void Awake()
    {
        if (observationCamera != null)
        {
            // On mémorise la position d'origine : la mise au point ne fait que s'en écarter.
            baseLocalPosition = observationCamera.transform.localPosition;

            if (observationRenderTexture != null)
                observationCamera.targetTexture = observationRenderTexture;
        }

        ApplyObjective(0);
        ApplyFocus();
    }

    private void OnEnable()
    {
        SetObservationActive(observationActive);
    }

    private void Start()
    {
        RefreshDisplay();
    }

    private void Update()
    {
        // L'UIDocument peut reconstruire son arbre : on retrouve l'élément si besoin.
        if (observationActive && (ocularElement == null || ocularElement.panel == null))
            RefreshDisplay();
    }

    private void OnDisable()
    {
        if (observationCamera != null)
            observationCamera.enabled = false;

        ClearDisplay();
    }

    public void SetObservationActive(bool active)
    {
        observationActive = active;

        if (observationCamera != null)
            observationCamera.enabled = active;

        RefreshDisplay();
    }

    public void SetObjectiveX4() => ApplyObjective(0);
    public void SetObjectiveX10() => ApplyObjective(1);
    public void SetObjectiveX40() => ApplyObjective(2);
    public void SetObjectiveIndex(int index) => ApplyObjective(index);

    public void AdjustFocus(float direction)
    {
        if (direction == 0f) return;

        focus = Mathf.Clamp01(focus + direction * focusSpeed * Time.deltaTime);
        ApplyFocus();
    }

    public void SetFocus(float normalizedFocus)
    {
        focus = Mathf.Clamp01(normalizedFocus);
        ApplyFocus();
    }

    private void ApplyObjective(int index)
    {
        if (objectives == null || objectives.Length == 0) return;

        objectiveIndex = Mathf.Clamp(index, 0, objectives.Length - 1);

        // Uniquement la caméra microscopique : jamais la caméra du joueur.
        if (observationCamera != null)
            observationCamera.fieldOfView = objectives[objectiveIndex].fieldOfView;

        ApplyFocus();
    }

    private void ApplyFocus()
    {
        if (observationCamera == null) return;

        float offset = Mathf.Lerp(focusRange.x, focusRange.y, focus);
        observationCamera.transform.localPosition = baseLocalPosition + new Vector3(0f, 0f, offset);
    }

    // ---------- Affichage UI Toolkit ----------

    private void ResolveOcularElement()
    {
        if (ocularElement != null && ocularElement.panel != null) return;
        ocularElement = null;

        if (ocularDocument == null) return;

        VisualElement root = ocularDocument.rootVisualElement;
        if (root == null) return;

        ocularElement = root.Q<VisualElement>(ocularElementName);
        if (ocularElement == null)
            Debug.LogWarning($"[Microscope] Élément UXML '{ocularElementName}' introuvable dans {ocularDocument.name}.");
    }

    private void RefreshDisplay()
    {
        ResolveOcularElement();
        if (ocularElement == null) return;

        if (observationActive && observationRenderTexture != null)
            ocularElement.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(observationRenderTexture));
        else
            ocularElement.style.backgroundImage = StyleKeyword.None;
    }

    private void ClearDisplay()
    {
        if (ocularElement != null && ocularElement.panel != null)
            ocularElement.style.backgroundImage = StyleKeyword.None;
    }

#if UNITY_EDITOR
    public void ConfigureFromEditor(Camera camera, RenderTexture renderTexture, UIDocument display)
    {
        observationCamera = camera;
        observationRenderTexture = renderTexture;
        ocularDocument = display;
        SetObservationActive(false);
    }
#endif
}
