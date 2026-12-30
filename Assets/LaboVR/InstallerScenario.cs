// A placer dans Assets/Editor/. Menu : Labo VR > Installer le scénario microscope
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class InstallerScenario
{
    [MenuItem("Labo VR/Installer le scénario microscope")]
    public static void Installer()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var tous = scene.GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        var poste = tous.FirstOrDefault(t => t.name == "Poste_TP");
        var ancien = tous.Select(t => t.GetComponent<XRSocketInteractor>())
            .FirstOrDefault(s => s != null && !(s is SocketFiltre));
        if (poste == null || ancien == null)
        {
            Debug.LogError("Poste_TP ou socket du microscope introuvable.");
            return;
        }
        if (tous.Any(t => t.name == "SocketMicroscope"))
        {
            Debug.Log("Le scénario est déjà installé.");
            return;
        }

        // Enlever le test (cylindres, socles, ancien panneau)
        var mission = poste.GetComponent<MissionLabo>();
        if (mission != null) Object.DestroyImmediate(mission);
        foreach (var enfant in poste.Cast<Transform>().ToArray())
            if (enfant.name != "Table") Object.DestroyImmediate(enfant.gameObject);
        foreach (var t in tous)
            if (t != null && t.name == "Lame_Observation") t.gameObject.SetActive(false);

        // Socket sur la platine, à la place de l'ancien
        var platine = new GameObject("SocketMicroscope");
        platine.transform.SetPositionAndRotation(ancien.transform.position, ancien.transform.rotation);
        var zone = platine.AddComponent<SphereCollider>();
        zone.isTrigger = true;
        zone.radius = 0.12f;
        var socket = platine.AddComponent<SocketFiltre>();
        socket.idAccepte = "Lame";
        ancien.gameObject.SetActive(false);

        // Les trois lames colorées sur la table
        string[] noms = { "Lame_Jaune", "Lame_Verte", "Lame_Rouge" };
        Color[] couleurs = { Color.yellow, Color.green, Color.red };
        for (int i = 0; i < 3; i++)
        {
            var lame = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lame.name = noms[i];
            lame.transform.SetParent(poste, false);
            lame.transform.localPosition = new Vector3((i - 1) * 0.3f, 0.85f, 0f);
            lame.transform.localScale = new Vector3(0.14f, 0.02f, 0.07f);
            var rendu = lame.GetComponent<Renderer>();
            var matiere = new Material(rendu.sharedMaterial);
            matiere.color = couleurs[i];
            rendu.sharedMaterial = matiere;
            lame.AddComponent<Rigidbody>();
            lame.AddComponent<XRGrabInteractable>();
            lame.AddComponent<InstrumentLabo>().id = "Lame";
        }

        // Panneau du scénario à côté du microscope
        var panneau = new GameObject("PanneauScenario", typeof(Canvas), typeof(TrackedDeviceGraphicRaycaster), typeof(Image));
        var canvas = panneau.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        panneau.GetComponent<Image>().color = new Color(0.05f, 0.1f, 0.2f, 0.95f);
        var rect = (RectTransform)panneau.transform;
        rect.sizeDelta = new Vector2(800, 700);
        rect.localScale = Vector3.one * 0.0016f;
        rect.position = ancien.transform.position + Vector3.right * 0.9f + Vector3.up * 0.45f;
        panneau.AddComponent<ScenarioMicroscope>().platine = socket;

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Scénario installé. Enregistre avec Ctrl+S.");
    }
}
