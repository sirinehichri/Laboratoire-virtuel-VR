using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Installation des mécanismes VR du cours : sélecteur de mode, téléportation, grab, socket.
/// Menus « Laboratoire VR ». Scène ouverte, hors Play Mode.
/// </summary>
public static class VRSetupEditor
{
    private const string DossierAssets = "Assets/VRMicroscope";
    private const string ChemmMateriel = DossierAssets + "/AncrageTeleport.mat";

    // =====================================================================
    // 1) Sélecteur de mode PC / VR
    // =====================================================================
    [MenuItem("Laboratoire VR/1 - Installer le sélecteur de mode PC-VR")]
    public static void InstallerSelecteur()
    {
        List<string> rapport = new List<string>();

        ModeJeu selecteur = Object.FindAnyObjectByType<ModeJeu>(FindObjectsInactive.Include);
        if (selecteur == null)
        {
            GameObject go = new GameObject("ModeJeu");
            Undo.RegisterCreatedObjectUndo(go, "Créer ModeJeu");
            selecteur = Undo.AddComponent<ModeJeu>(go);
        }

        List<Object> objetsVR = new List<Object>();
        List<Object> objetsPC = new List<Object>();
        List<Object> composantsVR = new List<Object>();
        List<Object> composantsPC = new List<Object>();

        // Rig XR et simulateur : actifs en VR seulement.
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            bool xr = t.name.StartsWith("XR Origin") || t.name.Contains("Simulator");
            if (!xr) continue;
            if (t.parent != null && (t.parent.name.StartsWith("XR Origin") || t.parent.name.Contains("Simulator"))) continue;

            objetsVR.Add(t.gameObject);
            rapport.Add("VR : « " + t.name + " ».");
        }

        // Caméra du PC (hors rig XR, hors caméra du microscope) : active en PC seulement.
        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            if (c.targetTexture != null) continue;
            if (EstSousXR(c.transform)) continue;

            objetsPC.Add(c.gameObject);
            rapport.Add("PC : caméra « " + c.name + " ».");
        }

        foreach (DoctorPlayerController d in Object.FindObjectsByType<DoctorPlayerController>(FindObjectsInactive.Include))
        {
            composantsPC.Add(d);
            rapport.Add("PC : DoctorPlayerController sur « " + d.name + " ».");
        }

        foreach (PCPlayerController p in Object.FindObjectsByType<PCPlayerController>(FindObjectsInactive.Include))
        {
            composantsPC.Add(p);
            rapport.Add("PC : PCPlayerController sur « " + p.name + " ».");
        }

        foreach (PCMicroscopeController p in Object.FindObjectsByType<PCMicroscopeController>(FindObjectsInactive.Include))
        {
            composantsPC.Add(p);
            rapport.Add("PC : PCMicroscopeController sur « " + p.name + " ».");
        }

        VRDoctorEyes yeux = selecteur.GetComponent<VRDoctorEyes>();
        if (yeux == null) yeux = Undo.AddComponent<VRDoctorEyes>(selecteur.gameObject);
        composantsVR.Add(yeux);
        rapport.Add("VR : VRDoctorEyes (caméra XR dans les yeux du Doctor).");

        if (objetsVR.Count == 0)
            rapport.Add("ATTENTION : aucun « XR Origin » trouvé dans la scène.");

        SerializedObject so = new SerializedObject(selecteur);
        EcrireTableau(so, "objetsVR", objetsVR);
        EcrireTableau(so, "objetsPC", objetsPC);
        EcrireTableau(so, "composantsVR", composantsVR);
        EcrireTableau(so, "composantsPC", composantsPC);
        SerializedProperty mode = so.FindProperty("mode");
        if (mode != null) mode.enumValueIndex = (int)ModeJeu.Mode.VR;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(selecteur.gameObject.scene);
        rapport.Add("Mode par défaut : VR. Pour la démo PC, change « Mode » sur l'objet ModeJeu.");
        Afficher("Sélecteur de mode", string.Join("\n", rapport));
    }

    private static bool EstSousXR(Transform t)
    {
        while (t != null)
        {
            if (t.name.StartsWith("XR Origin")) return true;
            t = t.parent;
        }

        return false;
    }

    private static void EcrireTableau(SerializedObject so, string champ, List<Object> valeurs)
    {
        SerializedProperty tableau = so.FindProperty(champ);
        if (tableau == null) return;

        tableau.arraySize = valeurs.Count;
        for (int i = 0; i < valeurs.Count; i++)
            tableau.GetArrayElementAtIndex(i).objectReferenceValue = valeurs[i];
    }

    // =====================================================================
    // 2) Téléportation : zone sur le sol + ancrages
    // =====================================================================
    [MenuItem("Laboratoire VR/2 - Téléportation : sol + ancrages (table, microscope)")]
    public static void InstallerTeleportation()
    {
        List<string> rapport = new List<string>();

        System.Type typeZone = TrouverTypeXRI("TeleportationArea");
        System.Type typeAncrage = TrouverTypeXRI("TeleportationAnchor");
        if (typeZone == null || typeAncrage == null)
        {
            Afficher("Téléportation", "Types TeleportationArea / TeleportationAnchor introuvables : vérifie que XR Interaction Toolkit est bien installé.");
            return;
        }

        int zones = 0;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (!t.name.ToLowerInvariant().Contains("floor")) continue;

            Collider collider = t.GetComponentInChildren<Collider>(true);
            if (collider == null)
            {
                rapport.Add("« " + t.name + " » : pas de collider, ignoré.");
                continue;
            }

            GameObject cible = collider.gameObject;
            if (cible.GetComponent(typeZone) != null) continue;

            Component zone = Undo.AddComponent(cible, typeZone);
            ReglerCoucheTeleport(zone, rapport);
            zones++;
        }

        rapport.Add(zones + " TeleportationArea ajoutée(s) sur le sol.");

        CreerAncrage("TableExperience", typeAncrage, rapport);
        CreerAncrage("PosteMicroscope", typeAncrage, rapport);

        EditorSceneManager.MarkAllScenesDirty();
        rapport.Add("À FAIRE : déplace chaque « Ancrage_… » DEVANT le meuble, sur le sol (pas dans le meuble).");
        Afficher("Téléportation", string.Join("\n", rapport));
    }

    private static void CreerAncrage(string nomMarqueur, System.Type typeAncrage, List<string> rapport)
    {
        Transform marqueur = TrouverTransform(nomMarqueur);
        if (marqueur == null)
        {
            rapport.Add("Marqueur « " + nomMarqueur + " » introuvable : ancrage non créé.");
            return;
        }

        string nom = "Ancrage_" + nomMarqueur;
        if (GameObject.Find(nom) != null)
        {
            rapport.Add(nom + " existe déjà.");
            return;
        }

        GameObject ancrage = new GameObject(nom);
        Undo.RegisterCreatedObjectUndo(ancrage, "Créer " + nom);
        ancrage.transform.SetPositionAndRotation(marqueur.position, marqueur.rotation);

        BoxCollider boite = Undo.AddComponent<BoxCollider>(ancrage);
        boite.size = new Vector3(0.8f, 0.1f, 0.8f);
        boite.center = new Vector3(0f, 0.05f, 0f);

        Component composant = Undo.AddComponent(ancrage, typeAncrage);
        ReglerCoucheTeleport(composant, rapport);

        // Disque visible pour repérer l'ancrage.
        GameObject disque = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Undo.RegisterCreatedObjectUndo(disque, "Disque ancrage");
        disque.name = "Visuel";
        disque.transform.SetParent(ancrage.transform, false);
        disque.transform.localScale = new Vector3(0.8f, 0.01f, 0.8f);
        Collider colliderDisque = disque.GetComponent<Collider>();
        if (colliderDisque != null) Object.DestroyImmediate(colliderDisque);

        Material materiel = MaterielAncrage();
        if (materiel != null) disque.GetComponent<Renderer>().sharedMaterial = materiel;

        rapport.Add(nom + " créé (à la position de « " + nomMarqueur + " »).");
    }

    private static void ReglerCoucheTeleport(Component composant, List<string> rapport)
    {
        int masque = InteractionLayerMask.GetMask("Teleport");
        if (masque == 0)
        {
            rapport.Add("Couche d'interaction « Teleport » absente : règle « Interaction Layers » à la main (comme dans les exemples XRI).");
            return;
        }

        SerializedObject so = new SerializedObject(composant);
        SerializedProperty bits = so.FindProperty("m_InteractionLayers.m_Bits");
        if (bits == null) return;

        bits.uintValue = (uint)masque;
        so.ApplyModifiedProperties();
    }

    private static Material MaterielAncrage()
    {
        Material existant = AssetDatabase.LoadAssetAtPath<Material>(ChemmMateriel);
        if (existant != null) return existant;

        if (!AssetDatabase.IsValidFolder(DossierAssets))
            AssetDatabase.CreateFolder("Assets", "VRMicroscope");

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) return null;

        Material materiel = new Material(shader);
        materiel.color = new Color(0f, 0.9f, 1f);
        AssetDatabase.CreateAsset(materiel, ChemmMateriel);
        return materiel;
    }

    // =====================================================================
    // 3) Grab : rendre la sélection saisissable
    // =====================================================================
    [MenuItem("Laboratoire VR/3 - Grab : rendre la sélection saisissable")]
    public static void RendreSaisissable()
    {
        GameObject[] selection = Selection.gameObjects;
        if (selection.Length == 0)
        {
            Afficher("Grab", "Sélectionne d'abord dans la Hierarchy les objets à rendre saisissables (tubes, échantillons, boîtes de Pétri...), puis relance ce menu.");
            return;
        }

        List<string> rapport = new List<string>();

        foreach (GameObject go in selection)
        {
            if (go.GetComponent<Rigidbody>() == null)
                Undo.AddComponent<Rigidbody>(go);

            if (go.GetComponentInChildren<Collider>(true) == null)
                AjouterBoite(go);

            if (go.GetComponent<XRGrabInteractable>() == null)
                Undo.AddComponent<XRGrabInteractable>(go);

            rapport.Add("« " + go.name + " » : Rigidbody + Collider + XR Grab Interactable.");
        }

        EditorSceneManager.MarkAllScenesDirty();
        Afficher("Grab", string.Join("\n", rapport));
    }

    // =====================================================================
    // 4) Socket : zone d'analyse
    // =====================================================================
    [MenuItem("Laboratoire VR/4 - Socket : créer la zone d'analyse")]
    public static void CreerZoneAnalyse()
    {
        if (GameObject.Find("ZoneAnalyse") != null)
        {
            Afficher("Socket", "« ZoneAnalyse » existe déjà.");
            return;
        }

        Transform table = TrouverTransform("TableExperience");

        GameObject zone = new GameObject("ZoneAnalyse");
        Undo.RegisterCreatedObjectUndo(zone, "Créer ZoneAnalyse");
        zone.transform.position = table != null ? table.position + Vector3.up * 0.1f : Vector3.zero;

        XRSocketInteractor socket = Undo.AddComponent<XRSocketInteractor>(zone);
        socket.attachTransform = zone.transform;

        SphereCollider sphere = Undo.AddComponent<SphereCollider>(zone);
        sphere.isTrigger = true;
        sphere.radius = 0.15f;

        Texture2D icone = EditorGUIUtility.IconContent("sv_icon_dot4_pix16_gizmo").image as Texture2D;
        if (icone != null) EditorGUIUtility.SetIconForObject(zone, icone);

        Selection.activeGameObject = zone;
        EditorSceneManager.MarkAllScenesDirty();

        Afficher("Socket",
            "« ZoneAnalyse » créée (XR Socket Interactor + zone déclencheur).\n" +
            "Place-la sur la table d'expérience, à l'endroit où l'échantillon doit s'emboîter.\n" +
            "Le socket de la platine du microscope (XR Slide Socket) reste en place.");
    }

    // =====================================================================
    // 5) Annule le menu « Laboratoire > 8 » (interactors XR coupés)
    // =====================================================================
    [MenuItem("Laboratoire VR/5 - Réactiver les interactors XR (annule le menu 8)")]
    public static void ReactiverInteractors()
    {
        List<string> rapport = new List<string>();
        int compte = 0;

        foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            if (mb == null) continue;

            string nom = mb.GetType().Name;
            if (nom != "XRPokeInteractor" && nom != "XRRayInteractor" && nom != "XRDirectInteractor" && nom != "NearFarInteractor") continue;
            if (mb.enabled) continue;

            Undo.RecordObject(mb, "Réactiver interactor XR");
            mb.enabled = true;
            EditorUtility.SetDirty(mb);
            compte++;
            rapport.Add(nom + " réactivé sur « " + mb.gameObject.name + " ».");
        }

        if (compte == 0) rapport.Add("Aucun interactor désactivé trouvé.");

        EditorSceneManager.MarkAllScenesDirty();
        Afficher("Interactors XR", string.Join("\n", rapport));
    }

    // =====================================================================
    // 6) Réafficher le Doctor (annule les rendus désactivés à la main)
    // =====================================================================
    [MenuItem("Laboratoire VR/6 - Réafficher le Doctor (remet tous ses rendus)")]
    public static void ReafficherDoctor()
    {
        List<string> rapport = new List<string>();
        HashSet<Renderer> vus = new HashSet<Renderer>();
        int compte = 0;

        List<Transform> racines = new List<Transform>();

        foreach (Animator a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include))
        {
            bool doctor = a.gameObject.name.StartsWith("Salute") ||
                          (a.runtimeAnimatorController != null && a.runtimeAnimatorController.name == "DoctroController");
            if (doctor) racines.Add(a.transform);
        }

        foreach (DeplacementDoctor d in Object.FindObjectsByType<DeplacementDoctor>(FindObjectsInactive.Include))
            racines.Add(d.transform);

        foreach (Transform racine in racines)
        {
            foreach (Renderer r in racine.GetComponentsInChildren<Renderer>(true))
            {
                if (!vus.Add(r)) continue;

                bool change = !r.enabled || r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.On;
                if (!change) continue;

                Undo.RecordObject(r, "Réafficher le Doctor");
                r.enabled = true;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                EditorUtility.SetDirty(r);
                compte++;
                rapport.Add("« " + r.name + " » réaffiché.");
            }
        }

        if (compte == 0) rapport.Add("Tous les rendus du Doctor étaient déjà actifs (ou le Doctor est introuvable).");
        rapport.Add("En mode VR, le script cache seulement chapeau / masque / cils quand la caméra est dans sa tête, et seulement pendant le Play.");

        EditorSceneManager.MarkAllScenesDirty();
        Afficher("Doctor", string.Join("\n", rapport));
    }

    // =====================================================================
    // Outils
    // =====================================================================
    private static System.Type TrouverTypeXRI(string nom)
    {
        foreach (System.Type type in TypeCache.GetTypesDerivedFrom<MonoBehaviour>())
        {
            if (type.Name == nom && type.Namespace != null &&
                type.Namespace.StartsWith("UnityEngine.XR.Interaction.Toolkit"))
                return type;
        }

        return null;
    }

    private static Transform TrouverTransform(string nom)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t.name == nom) return t;
        }

        return null;
    }

    private static void AjouterBoite(GameObject cible)
    {
        Renderer[] rendus = cible.GetComponentsInChildren<Renderer>(true);
        if (rendus.Length == 0)
        {
            Undo.AddComponent<BoxCollider>(cible);
            return;
        }

        Bounds monde = rendus[0].bounds;
        for (int i = 1; i < rendus.Length; i++)
            monde.Encapsulate(rendus[i].bounds);

        Transform t = cible.transform;
        Bounds local = new Bounds(t.InverseTransformPoint(monde.center), Vector3.zero);

        for (int x = -1; x <= 1; x += 2)
        {
            for (int y = -1; y <= 1; y += 2)
            {
                for (int z = -1; z <= 1; z += 2)
                    local.Encapsulate(t.InverseTransformPoint(monde.center + Vector3.Scale(monde.extents, new Vector3(x, y, z))));
            }
        }

        BoxCollider boite = Undo.AddComponent<BoxCollider>(cible);
        boite.center = local.center;
        boite.size = local.size;
    }

    private static void Afficher(string titre, string texte)
    {
        Debug.Log("[Laboratoire VR] " + titre + " :\n" + texte);
        EditorUtility.DisplayDialog("Laboratoire VR - " + titre, texte + "\n\nPense à sauvegarder la scène (Ctrl+S).", "OK");
    }
}
