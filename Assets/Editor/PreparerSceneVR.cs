// A placer dans Assets/Editor/. Menu : Outils > Préparer la scène VR
using System.Collections.Generic;
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class PreparerSceneVR
{
    [MenuItem("Outils/Préparer la scène VR")]
    public static void Preparer()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var origin = Tous<XROrigin>().FirstOrDefault();
        if (origin == null)
        {
            Debug.LogError("Aucun XR Origin. Ouvre Assets/sisi.unity.");
            return;
        }

        // 1. Activer le rig VR et sa caméra, couper les caméras PC
        origin.gameObject.SetActive(true);
        if (origin.Camera != null) origin.Camera.gameObject.SetActive(true);
        foreach (var cam in Tous<Camera>())
            if (cam != origin.Camera && cam.targetTexture == null)
                cam.gameObject.SetActive(false);

        // 2. Couper les scripts souris qui gênent la VR
        foreach (var script in Tous<MonoBehaviour>())
        {
            if (script == null) continue;
            var nom = script.GetType().Name;
            if (nom == "DeplacerLame" || nom == "PCPlayerController")
                script.enabled = false;
        }

        // 3. Gestionnaire d'interaction et interface
        if (!Tous<XRInteractionManager>().Any())
            new GameObject("XR Interaction Manager", typeof(XRInteractionManager));
        if (!Tous<EventSystem>().Any())
            new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));

        // 4. Sol et téléportation
        var decor = Tous<Renderer>()
            .Where(r => r.name.ToLower().Contains("floor") || r.name.ToLower().Contains("wall"))
            .ToList();
        var limites = new Bounds(origin.transform.position, new Vector3(4f, 0f, 4f));
        foreach (var r in decor) limites.Encapsulate(r.bounds);
        var sols = decor.Where(r => r.name.ToLower().Contains("floor")).ToList();
        float hauteur = sols.Count > 0 ? sols.Max(r => r.bounds.max.y) : 0f;

        if (GameObject.Find("ZoneTeleportation") == null)
        {
            var zone = new GameObject("ZoneTeleportation");
            zone.transform.position = new Vector3(limites.center.x, hauteur - 0.05f, limites.center.z);
            var boite = zone.AddComponent<BoxCollider>();
            boite.size = new Vector3(limites.size.x, 0.1f, limites.size.z);
            var area = zone.AddComponent<TeleportationArea>();
            area.interactionLayers = InteractionLayerMask.GetMask("Teleport");
        }

        // 5. Point d'ancrage de téléportation près du microscope
        var socket = Tous<XRSocketInteractor>().FirstOrDefault();
        if (socket != null && GameObject.Find("AncreMicroscope") == null)
        {
            var ancre = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ancre.name = "AncreMicroscope";
            var cible = socket.transform.position;
            var recul = Vector3.ProjectOnPlane(origin.transform.position - cible, Vector3.up);
            if (recul.sqrMagnitude < 0.01f) recul = Vector3.back;
            var pos = cible + recul.normalized * 0.9f;
            ancre.transform.position = new Vector3(pos.x, hauteur + 0.01f, pos.z);
            ancre.transform.rotation = Quaternion.LookRotation(-recul.normalized);
            ancre.transform.localScale = new Vector3(0.6f, 0.01f, 0.6f);
            var tp = ancre.AddComponent<TeleportationAnchor>();
            tp.interactionLayers = InteractionLayerMask.GetMask("Teleport");
            tp.matchOrientation = MatchOrientation.TargetUpAndForward;
        }

        // 6. Simulateur pour tester sans casque
        if (GameObject.Find("XR Interaction Simulator") == null)
        {
            var prefab = AssetDatabase.FindAssets("XR Interaction Simulator t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith("/XR Interaction Simulator.prefab"))
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .FirstOrDefault();
            if (prefab != null) PrefabUtility.InstantiatePrefab(prefab);
            else Debug.LogWarning("Prefab du simulateur introuvable.");
        }

        // 7. Vérifications
        if (!Tous<XRGrabInteractable>().Any()) Debug.LogWarning("Aucun objet saisissable.");
        if (socket == null) Debug.LogWarning("Aucun socket.");
        foreach (var canvas in Tous<Canvas>())
            if (canvas.isRootCanvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                Debug.LogWarning("Canvas invisible au casque, à passer en World Space : " + canvas.name);

        // 8. Mettre cette scène en premier dans le build
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != scene.path).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(scene.path, true));
        EditorBuildSettings.scenes = scenes.ToArray();

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Scène VR préparée. Vérifie puis enregistre avec Ctrl+S.");
    }

    static IEnumerable<T> Tous<T>() where T : Component =>
        EditorSceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<T>(true));
}
