using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;

public static class IntegrateXRBiologyEditor
{
    private const string BackupScenePath = "Assets/Scenes/Biologie_Laboratoire_V2_Backup.unity";
    private const string XrRigPrefabPath = "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

    [MenuItem("VR Biologie/1 - Integrer le XR Rig dans la scene Backup")]
    public static void IntegrateXrRig()
    {
        var scene = EditorSceneManager.OpenScene(BackupScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[VR Biologie] Impossible d'ouvrir " + BackupScenePath);
            return;
        }

        var existing = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Select(t => t.gameObject)
            .FirstOrDefault(go => go.name == "XR Origin (XR Rig)");

        if (existing != null)
        {
            ConfigureExistingRig(existing);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[VR Biologie] XR Origin (XR Rig) existe deja. Configuration appliquee.");
            return;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrRigPrefabPath);
        if (prefab == null)
        {
            Debug.LogError("[VR Biologie] Prefab XR introuvable: " + XrRigPrefabPath);
            return;
        }

        var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        rig.name = "XR Origin (XR Rig)";
        rig.transform.position = new Vector3(0f, 0.14f, -12f);
        rig.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        rig.transform.localScale = Vector3.one;

        ConfigureExistingRig(rig);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = rig;

        Debug.Log("[VR Biologie] XR Origin (XR Rig) integre a " + BackupScenePath);
    }

    private static void ConfigureExistingRig(GameObject rig)
    {
        rig.transform.position = new Vector3(0f, 0.14f, -12f);
        rig.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        rig.transform.localScale = Vector3.one;

        DisableComponentsAndChildren(rig, "Jump");
        DisableComponentsAndChildren(rig, "Climb");
        DisableComponentsAndChildren(rig, "Grab Move");

        foreach (var mono in rig.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mono == null) continue;

            var typeName = mono.GetType().Name;
            if (typeName == "ContinuousTurnProvider")
                mono.enabled = false;

            if (typeName == "GazeTeleportationAimAssist" ||
                typeName == "GazeController")
                mono.enabled = false;

            if (typeName == "GrabMoveProvider" ||
                typeName == "TwoHandedGrabMoveProvider")
                mono.enabled = false;
        }

        foreach (var transform in rig.GetComponentsInChildren<Transform>(true))
        {
            if (transform.name == "Jump" ||
                transform.name == "Climb" ||
                transform.name == "Grab Move")
                transform.gameObject.SetActive(false);
        }

        Debug.Log("[VR Biologie] Jump, Climb, Grab Move, Continuous Turn et Gaze Aim Assist ont ete prepares pour desactivation.");
    }

    private static void DisableComponentsAndChildren(GameObject rig, string childName)
    {
        var child = rig.GetComponentsInChildren<Transform>(true)
            .Select(t => t.gameObject)
            .FirstOrDefault(go => go.name == childName);

        if (child != null)
            child.SetActive(false);
    }
}
