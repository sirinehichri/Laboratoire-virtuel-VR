using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Crée (ou met à jour) le panneau de commandes du microscope en UI Toolkit :
/// un objet "PanneauMicroscope" (UIDocument + PanneauMicroscope.uxml) et un objet
/// toujours actif "MicroscopeUIController" qui porte MicroscopeControlPanelController.
/// Aucun Canvas, aucun UGUI.
/// </summary>
public static class CreateMicroscopeControlPanelEditor
{
    private const string PanelObjectName = "PanneauMicroscope";
    private const string ControllerObjectName = "MicroscopeUIController";

    [MenuItem("VR Biologie/Créer panneau UI Toolkit du microscope")]
    public static void CreatePanel()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Panneau microscope", "Quitte le Play Mode avant de lancer cette commande.", "OK");
            return;
        }

        var observation = Object.FindAnyObjectByType<MicroscopeObservationController>(FindObjectsInactive.Include);
        if (observation == null)
        {
            EditorUtility.DisplayDialog("Panneau microscope",
                "Aucun MicroscopeObservationController dans la scène ouverte. Ouvre Biologie_Laboratoire_V2_Backup.unity.", "OK");
            return;
        }

        var visualTree = FindAsset<VisualTreeAsset>("PanneauMicroscope t:VisualTreeAsset");
        if (visualTree == null)
        {
            EditorUtility.DisplayDialog("Panneau microscope",
                "PanneauMicroscope.uxml introuvable. Mets-le dans Assets/UI.", "OK");
            return;
        }

        var panelSettings = FindAsset<PanelSettings>("ParametresInterface t:PanelSettings");
        if (panelSettings == null)
            panelSettings = FindAsset<PanelSettings>("t:PanelSettings");
        if (panelSettings == null)
        {
            EditorUtility.DisplayDialog("Panneau microscope",
                "Aucun Panel Settings trouvé. Crée-en un : Assets > Create > UI Toolkit > Panel Settings Asset.", "OK");
            return;
        }

        var samples = Object.FindAnyObjectByType<GestionEchantillons>(FindObjectsInactive.Include);

        // --- Objet du panneau (UIDocument) ---
        GameObject panelGo = GameObject.Find(PanelObjectName);
        if (panelGo == null)
        {
            panelGo = new GameObject(PanelObjectName);
            Undo.RegisterCreatedObjectUndo(panelGo, "Créer panneau microscope");
        }

        var document = panelGo.GetComponent<UIDocument>();
        if (document == null)
            document = Undo.AddComponent<UIDocument>(panelGo);

        Undo.RecordObject(document, "Configurer UIDocument");
        document.panelSettings = panelSettings;
        document.visualTreeAsset = visualTree;
        document.sortingOrder = 10;
        EditorUtility.SetDirty(document);

        // --- Objet contrôleur (toujours actif) ---
        GameObject controllerGo = GameObject.Find(ControllerObjectName);
        if (controllerGo == null)
        {
            controllerGo = new GameObject(ControllerObjectName);
            Undo.RegisterCreatedObjectUndo(controllerGo, "Créer contrôleur panneau");
        }

        var controller = controllerGo.GetComponent<MicroscopeControlPanelController>();
        if (controller == null)
            controller = Undo.AddComponent<MicroscopeControlPanelController>(controllerGo);

        Undo.RecordObject(controller, "Configurer contrôleur panneau");
        controller.ConfigureFromEditor(document, observation, samples);
        EditorUtility.SetDirty(controller);

        // --- Oculaire : l'observation affiche son image dans le même UIDocument ---
        Undo.RecordObject(observation, "Configurer oculaire");
        observation.ConfigureFromEditor(observation.ObservationCamera, observation.ObservationRenderTexture, document);
        EditorUtility.SetDirty(observation);

        EditorSceneManager.MarkSceneDirty(panelGo.scene);
        Selection.activeGameObject = panelGo;

        if (samples == null)
            Debug.LogWarning("[PanneauMicroscope] Aucun GestionEchantillons trouvé : les boutons Créer/Supprimer ne feront rien.");
        if (observation.ObservationCamera == null || observation.ObservationRenderTexture == null)
            Debug.LogWarning("[PanneauMicroscope] Observation Camera ou Render Texture manquant sur MicroscopeObservationController : assigne-les dans l'Inspector.");

        Debug.Log("[PanneauMicroscope] Panneau UI Toolkit créé/mis à jour. Sauvegarde la scène (Ctrl+S).");
    }

    private static T FindAsset<T>(string filter) where T : Object
    {
        string[] guids = AssetDatabase.FindAssets(filter);
        if (guids.Length == 0) return null;
        return AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }
}
