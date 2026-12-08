using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public static class CorrectMicroscopeVRReferencesEditor
{
    private const string BackupScenePath = "Assets/Scenes/Biologie_Laboratoire_V2_Backup.unity";
    private const string XriActionsPath = "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/XRI Default Input Actions.inputactions";

    [MenuItem("VR Biologie/3 - Corriger les references du microscope VR")]
    public static void CorrectReferences()
    {
        var scene = EditorSceneManager.OpenScene(BackupScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[VR Biologie] Scene introuvable: " + BackupScenePath);
            return;
        }

        var managers = Object.FindObjectsByType<XRInteractionManager>(FindObjectsInactive.Include);
        if (managers.Length != 1)
        {
            Debug.LogWarning("[VR Biologie] Nombre de XR Interaction Manager attendu: 1, trouve: " + managers.Length);
        }

        var manager = managers.FirstOrDefault();

        var slide = FindByName("Lame_Observation");
        if (slide == null)
            Debug.LogWarning("[VR Biologie] Lame_Observation est introuvable.");
        else
        {
            var grab = slide.GetComponent<XRGrabInteractable>();
            if (grab == null)
            {
                grab = slide.AddComponent<XRGrabInteractable>();
                Debug.Log("[VR Biologie] XRGrabInteractable ajoute sur Lame_Observation.");
            }

            if (manager != null)
                grab.interactionManager = manager;

            DisableMouseScript(slide, "DeplacerLame");
            DisableMouseScript(slide, "GestionEchantillons");

            var grabSo = new SerializedObject(grab);
            grabSo.ApplyModifiedProperties();
        }

        var socketObject = FindByName("XR Slide Socket");
        XRSocketInteractor socket = null;
        if (socketObject == null)
        {
            var reception = FindByName("PointReceptionLame");
            if (reception != null)
                Debug.LogWarning("[VR Biologie] XR Slide Socket est absent. Creer ou executer l'outil de preparation du microscope.");
            else
                Debug.LogWarning("[VR Biologie] PointReceptionLame est introuvable.");
        }
        else
        {
            socket = socketObject.GetComponent<XRSocketInteractor>();
            if (socket == null)
            {
                socket = socketObject.AddComponent<XRSocketInteractor>();
                Debug.Log("[VR Biologie] XRSocketInteractor ajoute sur XR Slide Socket.");
            }

            if (manager != null)
                socket.interactionManager = manager;

            if (socket.attachTransform == null)
                socket.attachTransform = socketObject.transform;
        }

        foreach (var controller in Object.FindObjectsByType<MicroscopeSlideSocketController>(FindObjectsInactive.Include))
        {
            var serialized = new SerializedObject(controller);
            var socketProperty = serialized.FindProperty("slideSocket");
            if (socketProperty != null)
            {
                socketProperty.objectReferenceValue = socket;
                serialized.ApplyModifiedProperties();
            }
        }

        foreach (var grossissement in Object.FindObjectsByType<GestionGrossissement>(FindObjectsInactive.Include))
        {
            if (grossissement == null) continue;

            grossissement.cameraObservation = null;
            grossissement.enabled = false;

            var serialized = new SerializedObject(grossissement);
            var cameraProperty = serialized.FindProperty("cameraObservation");
            if (cameraProperty != null)
            {
                cameraProperty.objectReferenceValue = null;
                serialized.ApplyModifiedProperties();
            }
        }

        var microscopeCamera = FindByName("MicroscopeRenderCamera")?.GetComponent<Camera>();
        var microscopeController = Object.FindObjectsByType<MicroscopeObservationController>(FindObjectsInactive.Include).FirstOrDefault();

        if (microscopeController == null)
        {
            Debug.LogWarning("[VR Biologie] MicroscopeObservationController est introuvable.");
        }
        else
        {
            if (microscopeCamera == null)
                Debug.LogWarning("[VR Biologie] MicroscopeRenderCamera est introuvable.");

            var microscopeSerialized = new SerializedObject(microscopeController);
            var cameraProperty = microscopeSerialized.FindProperty("observationCamera");
            if (cameraProperty != null)
            {
                cameraProperty.objectReferenceValue = microscopeCamera;
            }

            var renderTextureProperty = microscopeSerialized.FindProperty("observationRenderTexture");
            if (renderTextureProperty != null)
            {
                var renderTexture = AssetDatabase.LoadAssetAtPath<RenderTexture>("Assets/VRMicroscope/MicroscopeRenderTexture.renderTexture");
                renderTextureProperty.objectReferenceValue = renderTexture;
                if (renderTexture == null)
                    Debug.LogWarning("[VR Biologie] RenderTexture microscope introuvable: Assets/VRMicroscope/MicroscopeRenderTexture.renderTexture");
            }

            var displayObject = FindByName("MicroscopeRawImage")?.GetComponent<RawImage>();
            var displayProperty = microscopeSerialized.FindProperty("observationDisplay");
            if (displayProperty != null)
                displayProperty.objectReferenceValue = displayObject;

            ConfigureObjectives(microscopeSerialized);
            microscopeSerialized.ApplyModifiedProperties();

            if (microscopeCamera != null)
            {
                microscopeCamera.enabled = false;
                microscopeCamera.targetTexture = AssetDatabase.LoadAssetAtPath<RenderTexture>("Assets/VRMicroscope/MicroscopeRenderTexture.renderTexture");
            }
        }

        ConnectFocusActionReference();
        ConnectObjectiveActionReference();

        VerifyAndLogRemainingReferences(manager, slide, socket, microscopeController, microscopeCamera);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[VR Biologie] Corrections du microscope VR appliquees uniquement a la scene Backup.");
    }

    private static void ConfigureObjectives(SerializedObject microscopeSerialized)
    {
        var objectives = microscopeSerialized.FindProperty("objectives");
        if (objectives == null)
            return;

        if (objectives.arraySize != 3)
            objectives.arraySize = 3;

        ConfigureObjective(objectives.GetArrayElementAtIndex(0), "X4", 4f, 60f);
        ConfigureObjective(objectives.GetArrayElementAtIndex(1), "X10", 10f, 24f);
        ConfigureObjective(objectives.GetArrayElementAtIndex(2), "X40", 40f, 6f);
    }

    private static void ConfigureObjective(SerializedProperty objective, string label, float magnification, float fieldOfView)
    {
        if (objective == null) return;

        var labelProperty = objective.FindPropertyRelative("label");
        if (labelProperty != null)
            labelProperty.stringValue = label;

        var magnificationProperty = objective.FindPropertyRelative("magnification");
        if (magnificationProperty != null)
            magnificationProperty.floatValue = magnification;

        var fieldProperty = objective.FindPropertyRelative("fieldOfView");
        if (fieldProperty != null)
            fieldProperty.floatValue = fieldOfView;
    }

    private static void ConnectFocusActionReference()
    {
        var actionAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(XriActionsPath);
        if (actionAsset == null)
        {
            Debug.LogWarning("[VR Biologie] XRI Default Input Actions est introuvable: " + XriActionsPath);
            return;
        }

        var rightMap = actionAsset.FindActionMap("XRI Right");
        var focusAction = rightMap != null ? rightMap.FindAction("Thumbstick") : null;

        if (focusAction == null)
        {
            Debug.LogError("[VR Biologie] Action introuvable: XRI Right/Thumbstick.");
            return;
        }

        var focusControllers = Object.FindObjectsByType<MicroscopeVRFocusInput>(FindObjectsInactive.Include);
        foreach (var focusController in focusControllers)
        {
            var serialized = new SerializedObject(focusController);
            var property = serialized.FindProperty("thumbstickYReference");
            if (property != null)
            {
                property.objectReferenceValue = InputActionReference.Create(focusAction);
                serialized.ApplyModifiedProperties();
            }
        }

        if (focusControllers.Length == 0)
        {
            var microscopeSystem = FindByName("MicroscopeVRSystem");
            if (microscopeSystem == null)
            {
                Debug.LogWarning("[VR Biologie] MicroscopeVRSystem est introuvable. La mise au point VR doit etre reliee apres preparation du microscope.");
                return;
            }

            var observation = microscopeSystem.GetComponent<MicroscopeObservationController>();
            var focusController = microscopeSystem.AddComponent<MicroscopeVRFocusInput>();
            focusController.ConfigureFromEditor(observation, InputActionReference.Create(focusAction));
            Debug.Log("[VR Biologie] MicroscopeVRFocusInput ajoute sur MicroscopeVRSystem et lie a XRI Right/Thumbstick.");
        }

        Debug.Log("[VR Biologie] Action de mise au point VR configuree: XRI Right/Thumbstick (<XRController>{RightHand}/{Primary2DAxis}).");
    }

    private static void ConnectObjectiveActionReference()
    {
        var actionAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(XriActionsPath);
        if (actionAsset == null)
        {
            Debug.LogWarning("[VR Biologie] XRI Default Input Actions est introuvable: " + XriActionsPath);
            return;
        }

        var rightInteraction = actionAsset.FindActionMap("XRI Right Interaction");
        var activateAction = rightInteraction != null ? rightInteraction.FindAction("Activate") : null;

        if (activateAction == null)
        {
            Debug.LogError("[VR Biologie] Action introuvable: XRI Right Interaction/Activate.");
            return;
        }

        var controllers = Object.FindObjectsByType<MicroscopeVRObjectiveInput>(FindObjectsInactive.Include);
        foreach (var controller in controllers)
        {
            var serialized = new SerializedObject(controller);
            var property = serialized.FindProperty("cycleActionReference");
            if (property != null)
            {
                property.objectReferenceValue = InputActionReference.Create(activateAction);
                serialized.ApplyModifiedProperties();
            }
        }

        if (controllers.Length == 0)
        {
            var microscopeSystem = FindByName("MicroscopeVRSystem");
            if (microscopeSystem == null)
            {
                Debug.LogWarning("[VR Biologie] MicroscopeVRSystem est introuvable. Les objectifs VR ne peuvent pas etre relies.");
                return;
            }

            var observation = microscopeSystem.GetComponent<MicroscopeObservationController>();
            var controller = microscopeSystem.AddComponent<MicroscopeVRObjectiveInput>();
            controller.ConfigureFromEditor(observation, InputActionReference.Create(activateAction));
            Debug.Log("[VR Biologie] MicroscopeVRObjectiveInput ajoute sur MicroscopeVRSystem.");
        }

        Debug.Log("[VR Biologie] Changement cyclique des objectifs lie a XRI Right Interaction/Activate (<XRController>{RightHand}/{TriggerButton}).");
    }

    private static void DisableMouseScript(GameObject target, string scriptName)
    {
        foreach (var component in target.GetComponents<MonoBehaviour>())
        {
            if (component != null && component.GetType().Name == scriptName)
                component.enabled = false;
        }
    }

    private static void VerifyAndLogRemainingReferences(
        XRInteractionManager manager,
        GameObject slide,
        XRSocketInteractor socket,
        MicroscopeObservationController microscopeController,
        Camera microscopeCamera)
    {
        if (manager == null)
            Debug.LogWarning("[VR Biologie] XR Interaction Manager absent. Les Interactors ne peuvent pas etre relies.");

        if (slide != null)
        {
            var grab = slide.GetComponent<XRGrabInteractable>();
            if (grab == null)
                Debug.LogWarning("[VR Biologie] XRGrabInteractable manquant sur Lame_Observation.");
            else if (grab.interactionManager != manager)
                Debug.LogWarning("[VR Biologie] XRGrabInteractable n'est pas lie au Manager.");
        }

        if (socket == null)
            Debug.LogWarning("[VR Biologie] XRSocketInteractor manquant sur XR Slide Socket.");
        else if (socket.interactionManager != manager)
            Debug.LogWarning("[VR Biologie] XRSocketInteractor n'est pas lie au Manager.");

        if (microscopeController == null)
            Debug.LogWarning("[VR Biologie] MicroscopeObservationController manquant.");
        if (microscopeCamera == null)
            Debug.LogWarning("[VR Biologie] MicroscopeRenderCamera manquante.");

        var xrRigCount = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Count(t => t.gameObject.name == "XR Origin (XR Rig)");

        if (xrRigCount == 0)
            Debug.Log("[VR Biologie] XR Origin absent. L'outil ne cree pas de XR Rig afin d'eviter un doublon. Utiliser l'outil XR Rig puis activer les composants VR.");
        else if (xrRigCount > 1)
            Debug.LogWarning("[VR Biologie] Plusieurs XR Origin (XR Rig) sont presents: " + xrRigCount);
    }

    private static GameObject FindByName(string name)
    {
        return Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Select(t => t.gameObject)
            .FirstOrDefault(go => go.name == name);
    }
}
