using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Outils de correction de la scène (menu « Laboratoire »).
/// À lancer avec la scène Biologie_Laboratoire_V2_Backup ouverte, puis sauvegarder (Ctrl+S).
/// Si ce fichier pose un problème de compilation, supprime-le : le reste du projet ne dépend pas de lui.
/// </summary>
public static class CorrectionLaboratoire
{
    private static List<T> ObjetsDeScene<T>() where T : Object
    {
        List<T> resultat = new List<T>();
        foreach (T element in Resources.FindObjectsOfTypeAll<T>())
        {
            Object objet = element;
            GameObject go = objet as GameObject;
            if (go == null)
            {
                Component composant = objet as Component;
                if (composant != null) go = composant.gameObject;
            }

            if (go == null) continue;
            if (EditorUtility.IsPersistent(go)) continue;
            if (!go.scene.IsValid() || !go.scene.isLoaded) continue;

            resultat.Add(element);
        }
        return resultat;
    }

    private static bool ConfirmerScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name.Contains("Backup")) return true;

        return EditorUtility.DisplayDialog("Laboratoire",
            "La scène active est « " + scene.name + " » (pas la scène Backup). Continuer quand même ?",
            "Continuer", "Annuler");
    }

    private static bool EstSalut(string nom)
    {
        string n = nom.ToLowerInvariant();
        return n.Contains("salut") || n.Contains("hello") || n.Contains("wave") || n.Contains("greet");
    }

    // =====================================================================
    // 1) DOCTOR : doublon, walk, suppression de l'animation « salut »
    // =====================================================================
    [MenuItem("Laboratoire/1 - Corriger le Doctor (walk, salut, doublon)")]
    public static void CorrigerDoctor()
    {
        if (!ConfirmerScene()) return;

        List<string> rapport = new List<string>();
        List<DeplacementDoctor> doctors = ObjetsDeScene<DeplacementDoctor>();

        // Doublon : un objet enfant « DeplacementDoctor » qui porte lui aussi script + NavMeshAgent.
        foreach (DeplacementDoctor d in doctors.ToArray())
        {
            if (d == null || d.transform.parent == null) continue;

            if (d.transform.parent.GetComponent<DeplacementDoctor>() != null)
            {
                rapport.Add("Doublon supprimé : " + d.gameObject.name + " (enfant de " + d.transform.parent.name + ")");
                doctors.Remove(d);
                Undo.DestroyObjectImmediate(d.gameObject);
            }
        }

        Transform destination = null;
        foreach (Transform t in ObjetsDeScene<Transform>())
        {
            if (t.name == "DestinationDoctor") { destination = t; break; }
        }

        foreach (DeplacementDoctor d in doctors)
        {
            if (d == null) continue;

            if (d.destination == null && destination != null)
            {
                d.destination = destination;
                EditorUtility.SetDirty(d);
                PrefabUtility.RecordPrefabInstancePropertyModifications(d);
                rapport.Add("Destination du Doctor = DestinationDoctor");
            }

            Animator animator = d.GetComponentInChildren<Animator>(true);
            if (animator == null)
            {
                rapport.Add("ATTENTION : aucun Animator trouvé sur le Doctor.");
                continue;
            }

            animator.applyRootMotion = false;
            EditorUtility.SetDirty(animator);
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

            AnimatorController controleur = animator.runtimeAnimatorController as AnimatorController;
            if (controleur == null)
            {
                rapport.Add("ATTENTION : l'Animator du Doctor n'a pas d'Animator Controller modifiable (ou c'est un Override Controller).");
                continue;
            }

            CorrigerControleur(controleur, rapport);
        }

        if (doctors.Count > 0)
            EditorSceneManager.MarkSceneDirty(doctors[0].gameObject.scene);

        AssetDatabase.SaveAssets();
        Rapport("Doctor", rapport);
    }

    private static void CorrigerControleur(AnimatorController controleur, List<string> rapport)
    {
        bool aSpeed = false;
        foreach (AnimatorControllerParameter p in controleur.parameters)
        {
            if (p.name == "Speed" && p.type == AnimatorControllerParameterType.Float) aSpeed = true;
        }

        if (!aSpeed)
        {
            controleur.AddParameter("Speed", AnimatorControllerParameterType.Float);
            rapport.Add("Paramètre Speed (float) ajouté à " + controleur.name);
        }

        foreach (AnimatorControllerLayer couche in controleur.layers)
        {
            AnimatorStateMachine machine = couche.stateMachine;
            AnimatorState idle = null;
            AnimatorState walk = null;
            List<AnimatorState> aSupprimer = new List<AnimatorState>();

            foreach (ChildAnimatorState enfant in machine.states)
            {
                AnimatorState etat = enfant.state;
                string nomEtat = etat.name.ToLowerInvariant();
                string nomClip = etat.motion != null ? etat.motion.name : "";

                if (EstSalut(nomEtat) || EstSalut(nomClip))
                {
                    aSupprimer.Add(etat);
                }
                else if (nomEtat.Contains("walk") || nomEtat.Contains("marche"))
                {
                    if (walk == null) walk = etat;
                }
                else if (nomEtat.Contains("idle") || nomEtat.Contains("repos"))
                {
                    if (idle == null) idle = etat;
                }
            }

            if (aSupprimer.Count > 0 && machine.states.Length - aSupprimer.Count <= 0)
            {
                rapport.Add("PROTECTION : la couche " + couche.name + " ne contient que l'animation « salut ». " +
                            "Je ne la supprime pas (le Doctor serait sans animation). Ajoute d'abord un état Idle et un état Walk, puis relance ce menu.");
                aSupprimer.Clear();
            }

            foreach (AnimatorState etat in aSupprimer)
            {
                if (machine.defaultState == etat)
                {
                    if (idle != null) machine.defaultState = idle;
                    else if (walk != null) machine.defaultState = walk;
                }

                foreach (AnimatorStateTransition t in machine.anyStateTransitions)
                {
                    if (t.destinationState == etat) machine.RemoveAnyStateTransition(t);
                }

                foreach (ChildAnimatorState autre in machine.states)
                {
                    foreach (AnimatorStateTransition t in autre.state.transitions)
                    {
                        if (t.destinationState == etat) autre.state.RemoveTransition(t);
                    }
                }

                rapport.Add("État « salut » supprimé : " + etat.name);
                machine.RemoveState(etat);
            }

            if (idle != null && walk != null)
            {
                foreach (AnimatorStateTransition t in idle.transitions)
                {
                    if (t.destinationState == walk) idle.RemoveTransition(t);
                }
                foreach (AnimatorStateTransition t in walk.transitions)
                {
                    if (t.destinationState == idle) walk.RemoveTransition(t);
                }

                AnimatorStateTransition versWalk = idle.AddTransition(walk);
                versWalk.hasExitTime = false;
                versWalk.duration = 0.15f;
                versWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

                AnimatorStateTransition versIdle = walk.AddTransition(idle);
                versIdle.hasExitTime = false;
                versIdle.duration = 0.15f;
                versIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

                rapport.Add("Transitions Idle <-> Walk configurées (Speed > 0.1 / < 0.1, sans Exit Time)");

                AnimationClip clip = walk.motion as AnimationClip;
                if (clip != null)
                {
                    try
                    {
                        AnimationClipSettings reglages = AnimationUtility.GetAnimationClipSettings(clip);
                        reglages.loopTime = true;
                        AnimationUtility.SetAnimationClipSettings(clip, reglages);
                    }
                    catch (System.Exception)
                    {
                        rapport.Add("Vérifie à la main : clip « " + clip.name + " » > Loop Time coché (import du modèle).");
                    }
                }
            }
            else if (walk == null)
            {
                rapport.Add("ATTENTION : aucun état contenant « walk » ou « marche » dans la couche " + couche.name);
            }
            else if (idle == null)
            {
                rapport.Add("ATTENTION : aucun état « idle » dans la couche " + couche.name + " : transitions non créées.");
            }
        }

        EditorUtility.SetDirty(controleur);
    }

    // =====================================================================
    // 2) PANNEAU UI TOOLKIT + ÉCHANTILLONS
    // =====================================================================
    [MenuItem("Laboratoire/2 - Câbler le panneau UI Toolkit et les échantillons")]
    public static void CablerPanneau()
    {
        if (!ConfirmerScene()) return;

        List<string> rapport = new List<string>();

        VisualTreeAsset uxml = null;
        foreach (string guid in AssetDatabase.FindAssets("PanneauMicroscope t:VisualTreeAsset"))
        {
            uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (uxml != null) break;
        }

        if (uxml == null)
        {
            EditorUtility.DisplayDialog("Laboratoire", "PanneauMicroscope.uxml introuvable dans Assets/UI.", "OK");
            return;
        }

        PanelSettings reglages = null;
        foreach (UIDocument doc in ObjetsDeScene<UIDocument>())
        {
            if (doc.panelSettings != null) { reglages = doc.panelSettings; break; }
        }

        if (reglages == null)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:PanelSettings"))
            {
                reglages = AssetDatabase.LoadAssetAtPath<PanelSettings>(AssetDatabase.GUIDToAssetPath(guid));
                if (reglages != null) break;
            }
        }

        MicroscopeObservationController observation = null;
        foreach (MicroscopeObservationController o in ObjetsDeScene<MicroscopeObservationController>())
        {
            observation = o;
            break;
        }

        GestionEchantillons echantillons = null;
        foreach (GestionEchantillons g in ObjetsDeScene<GestionEchantillons>())
        {
            echantillons = g;
            break;
        }

        // --- Objet UIDocument du panneau (réutilisé s'il existe déjà) ---
        UIDocument documentPanneau = null;
        foreach (UIDocument doc in ObjetsDeScene<UIDocument>())
        {
            if (doc.visualTreeAsset == uxml) { documentPanneau = doc; break; }
        }

        MicroscopeControlPanelController controleur = null;
        if (documentPanneau == null)
        {
            GameObject go = new GameObject("PanneauMicroscope");
            Undo.RegisterCreatedObjectUndo(go, "Créer PanneauMicroscope");
            documentPanneau = go.AddComponent<UIDocument>();
            documentPanneau.panelSettings = reglages;
            documentPanneau.visualTreeAsset = uxml;
            rapport.Add("Objet PanneauMicroscope (UIDocument + UXML) créé");
        }

        controleur = documentPanneau.GetComponent<MicroscopeControlPanelController>();
        if (controleur == null)
            controleur = documentPanneau.gameObject.AddComponent<MicroscopeControlPanelController>();

        SerializedObject soControleur = new SerializedObject(controleur);
        soControleur.FindProperty("panelDocument").objectReferenceValue = documentPanneau;
        soControleur.FindProperty("observation").objectReferenceValue = observation;
        soControleur.FindProperty("gestionEchantillons").objectReferenceValue = echantillons;
        soControleur.ApplyModifiedProperties();
        rapport.Add("MicroscopeControlPanelController branché (UIDocument, observation, échantillons)");

        if (observation != null)
        {
            SerializedObject soObservation = new SerializedObject(observation);
            SerializedProperty propriete = soObservation.FindProperty("ocularDocument");
            if (propriete != null)
            {
                propriete.objectReferenceValue = documentPanneau;
                soObservation.ApplyModifiedProperties();
                rapport.Add("Oculaire UI Toolkit branché (élément OculaireImage)");
            }
        }
        else
        {
            rapport.Add("ATTENTION : MicroscopeObservationController introuvable dans la scène.");
        }

        // --- Ancien panneau Canvas / anciens doublons désactivés ---
        foreach (MicroscopeControlPanelController autre in ObjetsDeScene<MicroscopeControlPanelController>())
        {
            if (autre != controleur)
            {
                autre.enabled = false;
                autre.gameObject.SetActive(false);
                rapport.Add("Ancien panneau désactivé : " + autre.gameObject.name);
            }
        }

        foreach (Transform t in ObjetsDeScene<Transform>())
        {
            if (t.name == "MicroscopeOcularUI" && t.gameObject.activeSelf)
            {
                t.gameObject.SetActive(false);
                rapport.Add("Ancien oculaire Canvas désactivé : MicroscopeOcularUI");
            }
        }

        // --- Échantillons : prefab + point de création ---
        if (echantillons != null)
        {
            GameObject prefab = null;
            foreach (string guid in AssetDatabase.FindAssets("CelluleAnimale t:Prefab"))
            {
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab != null) break;
            }

            Transform position = null;
            foreach (Transform t in ObjetsDeScene<Transform>())
            {
                if (t.name == "PositionCreation") { position = t; break; }
            }

            if (echantillons.prefabEchantillon == null) echantillons.prefabEchantillon = prefab;
            if (echantillons.positionCreation == null) echantillons.positionCreation = position;
            echantillons.enabled = true;
            EditorUtility.SetDirty(echantillons);

            rapport.Add("GestionEchantillons : prefab = " + (echantillons.prefabEchantillon != null ? echantillons.prefabEchantillon.name : "NON TROUVÉ") +
                        ", PositionCreation = " + (echantillons.positionCreation != null ? echantillons.positionCreation.name : "NON TROUVÉ"));
        }
        else
        {
            rapport.Add("ATTENTION : GestionEchantillons introuvable dans la scène.");
        }

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Rapport("Panneau UI Toolkit", rapport);
    }

    // =====================================================================
    // 3) Rendre les objets sélectionnés prenables par le Doctor
    // =====================================================================
    [MenuItem("Laboratoire/3 - Rendre la sélection prenable par le Doctor")]
    public static void RendrePrenable()
    {
        List<string> rapport = new List<string>();

        foreach (GameObject go in Selection.gameObjects)
        {
            if (go.GetComponent<ObjetPrenable>() == null)
                Undo.AddComponent<ObjetPrenable>(go);

            if (go.GetComponent<Collider>() == null)
                Undo.AddComponent<BoxCollider>(go);

            if (go.GetComponent<Rigidbody>() == null)
                Undo.AddComponent<Rigidbody>(go);

            if (go.GetComponent<XRGrabInteractable>() == null)
                Undo.AddComponent<XRGrabInteractable>(go);

            rapport.Add("Prenable : " + go.name);
        }

        if (rapport.Count == 0)
            rapport.Add("Sélectionne d'abord des objets dans la Hierarchy.");
        else
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Rapport("Objets prenables", rapport);
    }


    // =====================================================================
    // 4) SCÉNARIO COMPLET : Doctor, bactéries, zoom X10/X40/X100
    // =====================================================================
    private static T Premier<T>() where T : Object
    {
        List<T> liste = ObjetsDeScene<T>();
        return liste.Count > 0 ? liste[0] : null;
    }

    private static Transform TrouverTransform(string nom, bool commencePar)
    {
        foreach (Transform t in ObjetsDeScene<Transform>())
        {
            if (commencePar ? t.name.StartsWith(nom) : t.name == nom)
                return t;
        }
        return null;
    }

    private static Transform CreerRepere(string nom, Vector3 position)
    {
        GameObject go = new GameObject(nom);
        Undo.RegisterCreatedObjectUndo(go, "Créer " + nom);
        go.transform.position = position;
        return go.transform;
    }

    private static Vector3 PointDevant(Transform objet, Vector3 depuis, float distance)
    {
        Vector3 direction = depuis - objet.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f) direction = Vector3.forward;
        direction.Normalize();

        Vector3 point = objet.position + direction * distance;
        point.y = depuis.y;
        return point;
    }

    [MenuItem("Laboratoire/4 - Installer le scénario (Doctor, bactéries, zoom)")]
    public static void InstallerScenario()
    {
        if (!ConfirmerScene()) return;

        List<string> rapport = new List<string>();

        DeplacementDoctor doctor = Premier<DeplacementDoctor>();
        if (doctor == null)
        {
            EditorUtility.DisplayDialog("Laboratoire", "Aucun DeplacementDoctor dans la scène.", "OK");
            return;
        }

        MicroscopeObservationController observation = Premier<MicroscopeObservationController>();

        UIDocument documentPanneau = null;
        foreach (UIDocument doc in ObjetsDeScene<UIDocument>())
        {
            if (doc.visualTreeAsset != null && doc.visualTreeAsset.name == "PanneauMicroscope") { documentPanneau = doc; break; }
        }

        if (documentPanneau == null)
        {
            EditorUtility.DisplayDialog("Laboratoire", "Lance d'abord le menu 2 (panneau UI Toolkit).", "OK");
            return;
        }

        // --- Doctor : attend le scénario au lieu de marcher tout seul ---
        doctor.allerVersDestinationAuDemarrage = false;
        EditorUtility.SetDirty(doctor);
        PrefabUtility.RecordPrefabInstancePropertyModifications(doctor);

        if (doctor.GetComponentInChildren<Collider>() == null)
        {
            AjouterColliderDoctor(doctor.gameObject);
            rapport.Add("Collider ajouté au Doctor (pour le clic / XR)");
        }

        DoctorReactionController reaction = doctor.GetComponent<DoctorReactionController>();
        if (reaction == null) reaction = Undo.AddComponent<DoctorReactionController>(doctor.gameObject);

        InteractionDoctor interaction = doctor.GetComponent<InteractionDoctor>();
        if (interaction == null) interaction = Undo.AddComponent<InteractionDoctor>(doctor.gameObject);

        if (doctor.GetComponent<XRSimpleInteractable>() == null)
        {
            Undo.AddComponent<XRSimpleInteractable>(doctor.gameObject);
            rapport.Add("XRSimpleInteractable ajouté au Doctor (interaction XR Ray)");
        }

        // --- Lieux du scénario (à déplacer dans la Scene view si besoin) ---
        Transform table = TrouverTransform("TableExperience", false);
        if (table == null)
        {
            Transform analyseur = TrouverTransform("Retro_laboratory_Analyzer", true);
            Vector3 position = analyseur != null
                ? PointDevant(analyseur, doctor.transform.position, 1.3f)
                : doctor.transform.position + doctor.transform.forward * 3f;
            table = CreerRepere("TableExperience", position);
            rapport.Add("Repère TableExperience créé (déplace-le où tu veux)");
        }

        Transform poste = TrouverTransform("PosteMicroscope", false);
        if (poste == null)
        {
            Transform microscope = TrouverTransform("Retro_laboratory_Microscope", true);
            Vector3 position = microscope != null
                ? PointDevant(microscope, doctor.transform.position, 1.1f)
                : doctor.transform.position + doctor.transform.forward * 5f;
            poste = CreerRepere("PosteMicroscope", position);
            rapport.Add("Repère PosteMicroscope créé (déplace-le où tu veux)");
        }

        // --- Objectif X100 pour le zoom ---
        if (observation != null)
        {
            SerializedObject soObs = new SerializedObject(observation);
            SerializedProperty objectifs = soObs.FindProperty("objectives");
            bool a100 = false;
            for (int i = 0; i < objectifs.arraySize; i++)
            {
                if (Mathf.Approximately(objectifs.GetArrayElementAtIndex(i).FindPropertyRelative("magnification").floatValue, 100f))
                    a100 = true;
            }

            if (!a100)
            {
                objectifs.arraySize = objectifs.arraySize + 1;
                SerializedProperty element = objectifs.GetArrayElementAtIndex(objectifs.arraySize - 1);
                element.FindPropertyRelative("label").stringValue = "X100";
                element.FindPropertyRelative("magnification").floatValue = 100f;
                element.FindPropertyRelative("fieldOfView").floatValue = 2.4f;
                soObs.ApplyModifiedProperties();
                rapport.Add("Objectif X100 ajouté (FOV 2.4)");
            }
        }
        else
        {
            rapport.Add("ATTENTION : MicroscopeObservationController introuvable.");
        }

        // --- Objet central du scénario ---
        LaboratoryScenarioManager manager = Premier<LaboratoryScenarioManager>();
        GameObject racine;
        if (manager == null)
        {
            racine = new GameObject("LaboratoryScenario");
            Undo.RegisterCreatedObjectUndo(racine, "Créer LaboratoryScenario");
            manager = racine.AddComponent<LaboratoryScenarioManager>();
        }
        else
        {
            racine = manager.gameObject;
        }

        BacteriaVisualizationController bacteries = racine.GetComponent<BacteriaVisualizationController>();
        if (bacteries == null) bacteries = racine.AddComponent<BacteriaVisualizationController>();

        Transform cellule = TrouverTransform("CelluleAnimale", true);

        SerializedObject soBact = new SerializedObject(bacteries);
        soBact.FindProperty("observation").objectReferenceValue = observation;
        soBact.FindProperty("cible").objectReferenceValue = cellule;
        soBact.ApplyModifiedProperties();

        SerializedObject soMgr = new SerializedObject(manager);
        soMgr.FindProperty("doctor").objectReferenceValue = doctor;
        soMgr.FindProperty("reaction").objectReferenceValue = reaction;
        soMgr.FindProperty("bacteries").objectReferenceValue = bacteries;
        soMgr.FindProperty("observation").objectReferenceValue = observation;
        soMgr.FindProperty("document").objectReferenceValue = documentPanneau;
        soMgr.FindProperty("tableExperience").objectReferenceValue = table;
        soMgr.FindProperty("posteMicroscope").objectReferenceValue = poste;
        soMgr.ApplyModifiedProperties();

        SerializedObject soInter = new SerializedObject(interaction);
        soInter.FindProperty("scenario").objectReferenceValue = manager;
        soInter.ApplyModifiedProperties();

        MicroscopeZoomController zoom = documentPanneau.GetComponent<MicroscopeZoomController>();
        if (zoom == null) zoom = documentPanneau.gameObject.AddComponent<MicroscopeZoomController>();

        SerializedObject soZoom = new SerializedObject(zoom);
        soZoom.FindProperty("observation").objectReferenceValue = observation;
        soZoom.FindProperty("document").objectReferenceValue = documentPanneau;
        soZoom.FindProperty("bacteries").objectReferenceValue = bacteries;
        soZoom.ApplyModifiedProperties();

        rapport.Add("Scénario installé : LaboratoryScenario, bactéries, zoom, réaction et interaction du Doctor");
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Rapport("Scénario", rapport);
    }

    private static void AjouterColliderDoctor(GameObject go)
    {
        Bounds limites = new Bounds(go.transform.position, Vector3.zero);
        bool initialise = false;
        foreach (Renderer rendu in go.GetComponentsInChildren<Renderer>())
        {
            if (!initialise) { limites = rendu.bounds; initialise = true; }
            else limites.Encapsulate(rendu.bounds);
        }

        CapsuleCollider capsule = Undo.AddComponent<CapsuleCollider>(go);
        if (initialise)
        {
            Vector3 echelle = go.transform.lossyScale;
            capsule.center = go.transform.InverseTransformPoint(limites.center);
            capsule.height = limites.size.y / Mathf.Max(0.0001f, echelle.y);
            capsule.radius = 0.3f / Mathf.Max(0.0001f, echelle.x);
        }
    }

    private static void Rapport(string titre, List<string> lignes)
    {
        string texte = lignes.Count > 0 ? string.Join("\n", lignes) : "Rien à corriger.";
        Debug.Log("[Laboratoire] " + titre + " :\n" + texte);
        EditorUtility.DisplayDialog("Laboratoire - " + titre, texte + "\n\nPense à sauvegarder la scène (Ctrl+S).", "OK");
    }
}
