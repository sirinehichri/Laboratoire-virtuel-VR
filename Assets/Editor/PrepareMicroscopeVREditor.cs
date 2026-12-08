using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Prépare le système microscope dans la scène Backup (lame, socket, caméra microscopique,
/// RenderTexture). Version UI Toolkit : plus de Canvas, de RawImage ni de masque UGUI.
/// L'oculaire et les boutons sont créés par CreateMicroscopeControlPanelEditor.
/// </summary>
public static class PrepareMicroscopeVREditor
{
    private const string BackupScenePath = "Assets/Scenes/Biologie_Laboratoire_V2_Backup.unity";
    private const string VrAssetFolder = "Assets/VRMicroscope";
    private const string RenderTexturePath = VrAssetFolder + "/MicroscopeRenderTexture.renderTexture";
    private const string PanelObjectName = "PanneauMicroscope";

    [MenuItem("VR Biologie/2 - Preparer le microscope VR dans la scene Backup")]
    public static void PrepareMicroscopeVr()
    {
        var scene = EditorSceneManager.OpenScene(BackupScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[VR Biologie] Scene Backup introuvable: " + BackupScenePath);
            return;
        }

        EnsureAssetFolder();
        var renderTexture = EnsureRenderTexture();

        var microscope = FindByName("Retro_laboratory_Microscope");
        var slide = FindByName("Lame_Observation");
        var reception = FindByName("PointReceptionLame");

        if (microscope == null || slide == null || reception == null)
        {
            Debug.LogError("[VR Biologie] Elements obligatoires introuvables: microscope, lame ou PointReceptionLame.");
            return;
        }

        ConfigureSlide(slide);
        ConfigureReception(reception);

        var observationRoot = FindByName("MicroscopeVRSystem");
        if (observationRoot == null)
            observationRoot = new GameObject("MicroscopeVRSystem");

        observationRoot.transform.SetParent(microscope.transform, false);
        observationRoot.transform.localPosition = Vector3.zero;
        observationRoot.transform.localRotation = Quaternion.identity;

        var observation = observationRoot.GetComponent<MicroscopeObservationController>();
        if (observation == null)
            observation = observationRoot.AddComponent<MicroscopeObservationController>();

        // --- Caméra microscopique ---
        var renderCameraGO = observationRoot.transform.Find("MicroscopeRenderCamera")?.gameObject;
        bool cameraIsNew = renderCameraGO == null;
        if (cameraIsNew)
        {
            renderCameraGO = new GameObject("MicroscopeRenderCamera");
            renderCameraGO.transform.SetParent(observationRoot.transform, false);
        }

        var renderCamera = renderCameraGO.GetComponent<Camera>();
        if (renderCamera == null)
            renderCamera = renderCameraGO.AddComponent<Camera>();

        if (renderCamera.GetComponent<UniversalAdditionalCameraData>() == null)
            renderCameraGO.AddComponent<UniversalAdditionalCameraData>();

        renderCamera.targetTexture = renderTexture;
        renderCamera.enabled = false;

        // Réglages et placement initiaux seulement pour une caméra neuve :
        // on ne réécrase pas une caméra déjà réglée à la main.
        if (cameraIsNew)
        {
            renderCamera.fieldOfView = 60f;
            renderCamera.nearClipPlane = 0.01f;
            renderCamera.farClipPlane = 100f;
            renderCamera.clearFlags = CameraClearFlags.SolidColor;
            renderCamera.backgroundColor = new Color(0.82f, 0.84f, 0.72f);

            renderCameraGO.transform.position = reception.transform.position + new Vector3(0f, 0.45f, -0.12f);
            renderCameraGO.transform.LookAt(reception.transform.position);
        }

        // --- Oculaire : UI Toolkit (créé par CreateMicroscopeControlPanelEditor) ---
        var panelDocument = Object.FindObjectsByType<UIDocument>(FindObjectsInactive.Include)
            .FirstOrDefault(d => d.gameObject.name == PanelObjectName);

        if (panelDocument == null)
            Debug.LogWarning("[VR Biologie] Objet '" + PanelObjectName + "' introuvable : lance ensuite le menu 'Créer panneau UI Toolkit du microscope'.");

        if (microscope.transform.Find("MicroscopeOcularUI") != null)
            Debug.LogWarning("[VR Biologie] Ancien Canvas 'MicroscopeOcularUI' encore présent sous le microscope : supprime-le (UGUI interdit).");

        observation.ConfigureFromEditor(renderCamera, renderTexture, panelDocument);

        if (observationRoot.GetComponent<MicroscopeSlideSocketController>() == null)
            observationRoot.AddComponent<MicroscopeSlideSocketController>();

        if (observationRoot.GetComponent<MicroscopePedagogicalCatalog>() == null)
            observationRoot.AddComponent<MicroscopePedagogicalCatalog>();

        var existingManagerCount = Object.FindObjectsByType<XRInteractionManager>(FindObjectsInactive.Include).Length;
        if (existingManagerCount != 1)
            Debug.LogWarning("[VR Biologie] Managers XR attendus: 1, trouves: " + existingManagerCount);

        EditorUtility.SetDirty(observation);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = observationRoot;

        Debug.Log("[VR Biologie] Systeme microscope prepare dans " + BackupScenePath);
    }

    private static void ConfigureSlide(GameObject slide)
    {
        if (slide.GetComponent<XRGrabInteractable>() == null)
            slide.AddComponent<XRGrabInteractable>();

        var rb = slide.GetComponent<Rigidbody>();
        if (rb == null)
            rb = slide.AddComponent<Rigidbody>();

        rb.mass = Mathf.Max(rb.mass, 0.05f);
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

        if (slide.GetComponent<Collider>() == null)
        {
            var collider = slide.AddComponent<BoxCollider>();
            collider.isTrigger = false;
        }

        if (slide.GetComponent<MicroscopeSampleInfo>() == null)
        {
            var sample = slide.AddComponent<MicroscopeSampleInfo>();
            sample.SetSample("Cellule animale", "Membrane, noyau et mitochondries.");
        }

        // Anciens scripts de glisser-déposer à la souris : en conflit avec PCMicroscopeController.
        DisableMouseInteractionComponent(slide, "DeplacerLame");
        DisableMouseInteractionComponent(slide, "GlisserDeposerLame");
        DisableMouseInteractionComponent(slide, "GestionnaireMiseAuPoint");
    }

    private static void ConfigureReception(GameObject reception)
    {
        var socketRoot = reception.transform.Find("XR Slide Socket")?.gameObject;
        if (socketRoot == null)
            socketRoot = new GameObject("XR Slide Socket");

        socketRoot.transform.SetParent(reception.transform, false);
        socketRoot.transform.localPosition = Vector3.zero;
        socketRoot.transform.localRotation = Quaternion.identity;
        socketRoot.transform.localScale = Vector3.one;

        var socket = socketRoot.GetComponent<XRSocketInteractor>();
        if (socket == null)
            socket = socketRoot.AddComponent<XRSocketInteractor>();

        socket.attachTransform = socketRoot.transform;

        var collider = socketRoot.GetComponent<SphereCollider>();
        if (collider == null)
            collider = socketRoot.AddComponent<SphereCollider>();

        collider.radius = 0.35f;
        collider.isTrigger = true;
    }

    private static void DisableMouseInteractionComponent(GameObject target, string typeName)
    {
        foreach (var component in target.GetComponents<MonoBehaviour>())
        {
            if (component != null && component.GetType().Name == typeName)
                component.enabled = false;
        }
    }

    private static void EnsureAssetFolder()
    {
        if (AssetDatabase.IsValidFolder(VrAssetFolder)) return;

        var split = VrAssetFolder.Split('/');
        var current = split[0];
        for (int i = 1; i < split.Length; i++)
        {
            var next = current + "/" + split[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, split[i]);
            current = next;
        }
    }

    private static RenderTexture EnsureRenderTexture()
    {
        var existing = AssetDatabase.LoadAssetAtPath<RenderTexture>(RenderTexturePath);
        if (existing != null) return existing;

        var descriptor = new RenderTextureDescriptor(512, 512, RenderTextureFormat.ARGB32, 24);
        descriptor.msaaSamples = 1;
        descriptor.sRGB = true;

        var texture = new RenderTexture(descriptor)
        {
            name = "MicroscopeRenderTexture",
            filterMode = FilterMode.Bilinear,
            antiAliasing = 1
        };

        AssetDatabase.CreateAsset(texture, RenderTexturePath);
        return texture;
    }

    private static GameObject FindByName(string name)
    {
        return Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Select(t => t.gameObject)
            .FirstOrDefault(go => go.name == name);
    }
}