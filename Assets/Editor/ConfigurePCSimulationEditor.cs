using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public static class ConfigurePCSimulationEditor
{
    private const string BackupScenePath = "Assets/Scenes/Biologie_Laboratoire_V2_Backup.unity";

    [MenuItem("VR Biologie/4 - Configurer la simulation PC")]
    public static void Configure()
    {
        var scene = EditorSceneManager.OpenScene(BackupScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[PC Biologie] Scene introuvable: " + BackupScenePath);
            return;
        }

        var xrOrigin = FindByName("XR Origin (XR Rig)");
        var mainCamera = FindByName("Main Camera")?.GetComponent<Camera>();
        var slide = FindByName("Lame_Observation");
        var socketObject = FindByName("XR Slide Socket");
        var socket = socketObject != null ? socketObject.GetComponent<XRSocketInteractor>() : null;
        var observationSystem = FindByName("MicroscopeVRSystem");
        var observation = observationSystem != null ? observationSystem.GetComponent<MicroscopeObservationController>() : null;

        if (xrOrigin == null)
        {
            Debug.LogError("[PC Biologie] XR Origin introuvable. Aucun XR Origin n'a ete cree.");
            return;
        }

        if (mainCamera == null)
        {
            Debug.LogError("[PC Biologie] Main Camera introuvable.");
            return;
        }

        var player = xrOrigin.GetComponent<PCPlayerController>();
        if (player == null)
            player = xrOrigin.AddComponent<PCPlayerController>();
        player.ConfigureFromEditor(mainCamera);

        if (slide == null)
            Debug.LogWarning("[PC Biologie] Lame_Observation introuvable.");
        if (socket == null)
            Debug.LogWarning("[PC Biologie] XR Slide Socket introuvable.");
        if (observation == null)
            Debug.LogWarning("[PC Biologie] MicroscopeObservationController introuvable.");

        var microscopeControllerObject = observationSystem;
        if (microscopeControllerObject == null)
            microscopeControllerObject = xrOrigin;

        var pcMicroscope = microscopeControllerObject.GetComponent<PCMicroscopeController>();
        if (pcMicroscope == null)
            pcMicroscope = microscopeControllerObject.AddComponent<PCMicroscopeController>();
        pcMicroscope.ConfigureFromEditor(mainCamera, slide, socket, observation);

        foreach (var mono in slide != null ? slide.GetComponents<MonoBehaviour>() : new MonoBehaviour[0])
        {
            if (mono == null) continue;
            string name = mono.GetType().Name;
            if (name == "DeplacerLame" || name == "GlisserDeposerLame" || name == "GestionnaireMiseAuPoint")
                mono.enabled = false;
        }

        EditorUtility.SetDirty(player);
        EditorUtility.SetDirty(pcMicroscope);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[PC Biologie] Mode PC configure uniquement dans " + BackupScenePath);
    }

    [MenuItem("VR Biologie/5 - Tester la simulation PC en Play Mode")]
    public static void StartPlayModeValidation()
    {
        var scene = EditorSceneManager.OpenScene(BackupScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[PC Test] Scene introuvable: " + BackupScenePath);
            EditorApplication.Exit(1);
            return;
        }

        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            EditorApplication.delayCall += ValidatePlayMode;
        }
    }

    private static void ValidatePlayMode()
    {
        var player = Object.FindAnyObjectByType<PCPlayerController>();
        var pcMicroscope = Object.FindAnyObjectByType<PCMicroscopeController>();
        var observation = Object.FindAnyObjectByType<MicroscopeObservationController>();
        var socket = Object.FindAnyObjectByType<XRSocketInteractor>();

        bool valid = player != null && pcMicroscope != null && observation != null && socket != null;

        Debug.Log(valid
            ? "[PC Test] Play Mode valide: PCPlayerController, PCMicroscopeController, observation et socket trouves."
            : "[PC Test] Echec Play Mode: composants PC ou microscope manquants.");

        EditorApplication.Exit(valid ? 0 : 1);
    }

    [MenuItem("VR Biologie/6 - Corriger uniquement la camera PC")]
    public static void ConfigureOnlyXROriginCamera()
    {
        var scene = EditorSceneManager.OpenScene(BackupScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[PC Camera] Scene introuvable: " + BackupScenePath);
            return;
        }

        var xrOrigin = FindByName("XR Origin (XR Rig)");
        if (xrOrigin == null)
        {
            Debug.LogError("[PC Camera] XR Origin (XR Rig) introuvable.");
            return;
        }

        Camera xrCamera = null;
        foreach (var camera in xrOrigin.GetComponentsInChildren<Camera>(true))
        {
            if (camera.gameObject.name == "Main Camera")
            {
                xrCamera = camera;
                break;
            }
        }

        if (xrCamera == null)
        {
            Debug.LogError("[PC Camera] Camera enfant Main Camera introuvable sous XR Origin.");
            return;
        }

        var player = xrOrigin.GetComponent<PCPlayerController>();
        if (player == null)
        {
            Debug.LogError("[PC Camera] PCPlayerController introuvable sur XR Origin.");
            return;
        }

        var serialized = new SerializedObject(player);
        var cameraProperty = serialized.FindProperty("playerCamera");
        if (cameraProperty == null)
        {
            Debug.LogError("[PC Camera] Champ playerCamera introuvable.");
            return;
        }

        cameraProperty.objectReferenceValue = xrCamera;
        serialized.ApplyModifiedProperties();

        var microscopeController = FindByName("MicroscopeVRSystem")?.GetComponent<PCMicroscopeController>();
        if (microscopeController != null)
        {
            var microscopeSerialized = new SerializedObject(microscopeController);
            var microscopeCameraProperty = microscopeSerialized.FindProperty("playerCamera");
            if (microscopeCameraProperty != null)
            {
                microscopeCameraProperty.objectReferenceValue = xrCamera;
                microscopeSerialized.ApplyModifiedProperties();
                EditorUtility.SetDirty(microscopeController);
            }
        }

        EditorUtility.SetDirty(player);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log($"[PC Camera] Reference sauvegardee: GameObject={xrCamera.gameObject.name}; Parent={xrCamera.transform.parent?.name ?? "NULL"}; InstanceID={xrCamera.GetEntityId()}; Camera.enabled={xrCamera.enabled}");
    }

    [MenuItem("VR Biologie/7 - Corriger uniquement la camera PC du microscope")]
    public static void ConfigureOnlyPCMicroscopeCamera()
    {
        var scene = EditorSceneManager.OpenScene(BackupScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[PC Microscope Camera] Scene introuvable: " + BackupScenePath);
            return;
        }

        var xrOrigin = FindByName("XR Origin (XR Rig)");
        if (xrOrigin == null)
        {
            Debug.LogError("[PC Microscope Camera] XR Origin introuvable.");
            return;
        }

        Camera xrCamera = null;
        foreach (var camera in xrOrigin.GetComponentsInChildren<Camera>(true))
        {
            if (camera.gameObject.name == "Main Camera")
            {
                xrCamera = camera;
                break;
            }
        }

        if (xrCamera == null)
        {
            Debug.LogError("[PC Microscope Camera] Camera enfant XR Main Camera introuvable.");
            return;
        }

        var microscopeSystem = FindByName("MicroscopeVRSystem");
        var microscopeController = microscopeSystem != null
            ? microscopeSystem.GetComponent<PCMicroscopeController>()
            : null;

        if (microscopeController == null)
        {
            Debug.LogError("[PC Microscope Camera] PCMicroscopeController introuvable sur MicroscopeVRSystem.");
            return;
        }

        var serialized = new SerializedObject(microscopeController);
        var cameraProperty = serialized.FindProperty("playerCamera");
        if (cameraProperty == null)
        {
            Debug.LogError("[PC Microscope Camera] Champ playerCamera introuvable.");
            return;
        }

        var previousReference = cameraProperty.objectReferenceValue;
        cameraProperty.objectReferenceValue = xrCamera;
        serialized.ApplyModifiedProperties();

        EditorUtility.SetDirty(microscopeController);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        SerializedObject verification = new SerializedObject(microscopeController);
        verification.Update();
        var verifiedReference = verification.FindProperty("playerCamera").objectReferenceValue as Camera;

        Debug.Log($"[PC Microscope Camera] Ancienne reference={previousReference?.name ?? "NULL"}; nouvelle reference={verifiedReference?.name ?? "NULL"}; sauvegarde={scene.path}");
    }

    private static GameObject FindByName(string name)
    {
        foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (transform.name == name)
                return transform.gameObject;
        }
        return null;
    }
}
