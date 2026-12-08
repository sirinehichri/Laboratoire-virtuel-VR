using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Répare le Doctor (scène Biologie_Laboratoire_V2_Backup ouverte, hors Play Mode) :
///  5 - un seul agent / DeplacementDoctor, à la RACINE, avec le modèle (Animator) en enfant ;
///  6 - Animator : Idle (vrai clip) + Walk (+ Fall si un clip de chute existe), sans Salut ;
///  7 - vérifie que le Doctor, la table et le microscope sont sur le NavMesh ;
///  8 - coupe les interactors XR du rig (simulation PC) : supprime le conflit des deux UI Input Module.
/// </summary>
public static class DoctorSetupEditor
{
    private const string DossierPersonnages = "Assets/Personnages";

    // =====================================================================
    // 5) Un seul Doctor : agent à la racine, modèle en enfant
    // =====================================================================
    [MenuItem("Laboratoire/5 - Réparer le Doctor (un seul agent à la racine)")]
    public static void ReparerHierarchie()
    {
        List<string> rapport = new List<string>();

        Animator animatorModele = TrouverAnimatorDoctor();
        if (animatorModele == null)
        {
            Afficher("Doctor", "Animator du Doctor introuvable (contrôleur DoctroController ou objet « Salute »).");
            return;
        }

        Transform modele = animatorModele.transform;

        DeplacementDoctor principal = ChoisirPrincipal();
        if (principal == null)
        {
            Afficher("Doctor", "Aucun DeplacementDoctor dans la scène.");
            return;
        }

        // 1) Doublons : un seul DeplacementDoctor, un seul NavMeshAgent, plus d'ancienne caméra des yeux.
        foreach (DeplacementDoctor d in Object.FindObjectsByType<DeplacementDoctor>(FindObjectsInactive.Include))
        {
            if (d == principal) continue;
            rapport.Add("DeplacementDoctor en double supprimé sur « " + d.gameObject.name + " ».");
            Undo.DestroyObjectImmediate(d);
        }

        foreach (NavMeshAgent a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include))
        {
            if (a.gameObject == principal.gameObject) continue;
            if (a.transform != modele && !a.transform.IsChildOf(modele) && !principal.transform.IsChildOf(a.transform)) continue;

            rapport.Add("NavMeshAgent en double supprimé sur « " + a.gameObject.name + " ».");
            Undo.DestroyObjectImmediate(a);
        }

        foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            if (mb == null) continue;

            string nom = mb.GetType().Name;
            if (nom != "DoctorEyeCamera" && nom != "DoctorKeyboardController" && nom != "DoctorAnimSpeed") continue;

            GameObject go = mb.gameObject;
            rapport.Add(nom + " supprimé sur « " + go.name + " » (remplacé par DoctorPointOfView).");
            Undo.DestroyObjectImmediate(mb);

            if (go != null && go.name == "DoctorEyeCamera" && go.transform.childCount == 0 && go.GetComponents<Component>().Length == 1)
                Undo.DestroyObjectImmediate(go);
        }

        // 2) Hiérarchie : agent à la racine, modèle dessous.
        Transform racineAgent = principal.transform;
        bool dejaBon = racineAgent == modele || modele.IsChildOf(racineAgent);

        if (dejaBon && racineAgent == modele)
        {
            rapport.Add("L'agent est sur l'objet du modèle : hiérarchie déjà utilisable.");
        }
        else if (dejaBon)
        {
            rapport.Add("Hiérarchie déjà correcte (modèle sous l'agent).");
        }
        else
        {
            Vector3 position = modele.position;
            Quaternion rotation = modele.rotation;

            if (racineAgent.IsChildOf(modele))
                Undo.SetTransformParent(racineAgent, modele.parent, "Doctor : agent à la racine");

            racineAgent.SetPositionAndRotation(position, rotation);
            racineAgent.localScale = Vector3.one;

            Undo.SetTransformParent(modele, racineAgent, "Doctor : modèle sous l'agent");
            modele.localPosition = Vector3.zero;
            modele.localRotation = Quaternion.identity;

            rapport.Add("Agent « " + racineAgent.name + " » mis à la racine ; modèle « " + modele.name + " » placé dessous.");
        }

        // 3) Repère de destination : pas enfant du Doctor.
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t.name == "DestinationDoctor" && (t.IsChildOf(racineAgent) || t.IsChildOf(modele)))
            {
                Undo.SetTransformParent(t, null, "DestinationDoctor à la racine");
                rapport.Add("DestinationDoctor sorti du Doctor (position conservée).");
            }
        }

        // 4) Références Animator + scénario.
        animatorModele.applyRootMotion = false;
        EditorUtility.SetDirty(animatorModele);

        Affecter(principal, "animator", animatorModele);

        DoctorReactionController reaction = principal.GetComponent<DoctorReactionController>();
        if (reaction != null) Affecter(reaction, "animator", animatorModele);

        LaboratoryScenarioManager scenario = Object.FindAnyObjectByType<LaboratoryScenarioManager>(FindObjectsInactive.Include);
        if (scenario != null)
        {
            Affecter(scenario, "doctor", principal);
            if (reaction != null) Affecter(scenario, "reaction", reaction);
            rapport.Add("Scénario branché sur ce Doctor.");
        }

        NavMeshAgent agent = principal.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            Undo.RecordObject(agent, "Réglages NavMeshAgent");
            agent.radius = 0.3f;
            agent.height = 1.8f;
            agent.baseOffset = 0f;
        }

        rapport.Add("Apply Root Motion coupé ; Animator branché sur DeplacementDoctor et DoctorReactionController.");
        rapport.Add("Ensuite : menu 7 (NavMesh), puis menu 6 (animations).");

        EditorSceneManager.MarkSceneDirty(principal.gameObject.scene);
        Afficher("Doctor", string.Join("\n", rapport));
    }

    private static Animator TrouverAnimatorDoctor()
    {
        foreach (Animator a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include))
        {
            if (a.runtimeAnimatorController != null && a.runtimeAnimatorController.name == "DoctroController")
                return a;
        }

        foreach (Animator a in Object.FindObjectsByType<Animator>(FindObjectsInactive.Include))
        {
            if (a.gameObject.name.StartsWith("Salute"))
                return a;
        }

        return null;
    }

    private static DeplacementDoctor ChoisirPrincipal()
    {
        DeplacementDoctor[] tous = Object.FindObjectsByType<DeplacementDoctor>(FindObjectsInactive.Include);
        if (tous.Length == 0) return null;

        foreach (DeplacementDoctor d in tous)
        {
            if (d.GetComponent<DoctorReactionController>() != null)
                return d;
        }

        return tous[0];
    }

    private static void Affecter(Object cible, string champ, Object valeur)
    {
        SerializedObject so = new SerializedObject(cible);
        SerializedProperty propriete = so.FindProperty(champ);
        if (propriete == null) return;

        propriete.objectReferenceValue = valeur;
        so.ApplyModifiedProperties();
    }

    // =====================================================================
    // 6) Animator : Idle + Walk (+ Fall), sans Salut
    // =====================================================================
    [MenuItem("Laboratoire/6 - Doctor : Animator Idle + Walk (+ Fall)")]
    public static void ConstruireAnimator()
    {
        List<string> rapport = new List<string>();

        string[] guidsControleur = AssetDatabase.FindAssets("DoctroController t:AnimatorController");
        if (guidsControleur.Length == 0)
        {
            Afficher("Animator", "DoctroController introuvable dans le projet.");
            return;
        }

        AnimatorController controleur = AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GUIDToAssetPath(guidsControleur[0]));

        Avatar avatar = TrouverAvatar("Salute");
        if (avatar == null || !avatar.isHuman)
        {
            Afficher("Animator", "L'avatar du Doctor (Salute.fbx) n'est pas Humanoid. Sélectionne Salute.fbx > Rig > Animation Type = Humanoid > Apply, puis relance ce menu.");
            return;
        }

        AnimationClip walk = ChargerClip(new[] { "walk" }, avatar, true);
        AnimationClip idle = ChargerClip(new[] { "idle" }, avatar, true);

        if (walk == null || idle == null)
        {
            string manque = (walk == null ? "marche (nom contenant « Walk ») " : "") + (idle == null ? "repos (nom contenant « Idle »)" : "");
            Afficher("Animator", "Clip introuvable dans " + DossierPersonnages + " : " + manque +
                     "\nTélécharge-le sur Mixamo (FBX for Unity, Without Skin), mets-le dans ce dossier, puis relance ce menu.");
            return;
        }

        // Paramètre Speed (float).
        bool aSpeed = false;
        foreach (AnimatorControllerParameter p in controleur.parameters)
        {
            if (p.name == "Speed" && p.type == AnimatorControllerParameterType.Float) aSpeed = true;
        }

        if (!aSpeed)
        {
            controleur.AddParameter("Speed", AnimatorControllerParameterType.Float);
            rapport.Add("Paramètre Speed (float) ajouté.");
        }

        AnimatorStateMachine machine = controleur.layers[0].stateMachine;

        AnimatorState etatIdle = TrouverEtat(machine, "Idle");
        if (etatIdle == null) etatIdle = machine.AddState("Idle", new Vector3(320f, 80f, 0f));

        AnimatorState etatWalk = TrouverEtat(machine, "Walk");
        if (etatWalk == null) etatWalk = machine.AddState("Walk", new Vector3(320f, 180f, 0f));

        etatIdle.name = "Idle";
        etatWalk.name = "Walk";
        etatIdle.motion = idle;
        etatWalk.motion = walk;
        etatIdle.speed = 1f;   // l'ancien Idle était réglé à 0 : pose figée
        etatWalk.speed = 1f;
        machine.defaultState = etatIdle;
        rapport.Add("Idle (clip « " + idle.name + " », par défaut) et Walk (clip « " + walk.name + " ») configurés.");

        // Chute (optionnelle) si un clip existe.
        AnimationClip chute = ChargerClip(new[] { "fall", "dying", "death", "faint", "collaps" }, avatar, false);
        if (chute != null)
        {
            bool aFall = false;
            foreach (AnimatorControllerParameter p in controleur.parameters)
            {
                if (p.name == "Fall" && p.type == AnimatorControllerParameterType.Trigger) aFall = true;
            }

            if (!aFall) controleur.AddParameter("Fall", AnimatorControllerParameterType.Trigger);

            AnimatorState etatFall = TrouverEtat(machine, "Fall");
            if (etatFall == null) etatFall = machine.AddState("Fall", new Vector3(620f, 130f, 0f));
            etatFall.motion = chute;
            etatFall.speed = 1f;

            foreach (AnimatorStateTransition t in machine.anyStateTransitions)
            {
                if (t.destinationState == etatFall) machine.RemoveAnyStateTransition(t);
            }

            AnimatorStateTransition versFall = machine.AddAnyStateTransition(etatFall);
            versFall.hasExitTime = false;
            versFall.duration = 0.15f;
            versFall.canTransitionToSelf = false;
            versFall.AddCondition(AnimatorConditionMode.If, 0f, "Fall");

            rapport.Add("État Fall ajouté (clip « " + chute.name + " », durée " + chute.length.ToString("0.0") + " s) : règle « Duree Chute » de DoctorReactionController dessus.");
        }
        else
        {
            rapport.Add("Aucun clip de chute (nom contenant Fall / Dying / Death / Faint) : la chute procédurale reste utilisée.");
        }

        // Suppression de l'animation « Salut ».
        List<AnimatorState> aSupprimer = new List<AnimatorState>();
        foreach (ChildAnimatorState enfant in machine.states)
        {
            AnimatorState etat = enfant.state;
            if (etat == etatIdle || etat == etatWalk) continue;
            if (etat.name == "Fall") continue;

            string nomClip = etat.motion != null ? etat.motion.name : "";
            if (EstSalut(etat.name) || EstSalut(nomClip))
                aSupprimer.Add(etat);
            else
                rapport.Add("Autre état conservé : « " + etat.name + " » (vérifie qu'il est utile).");
        }

        foreach (AnimatorState etat in aSupprimer)
        {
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

            rapport.Add("État « " + etat.name + " » supprimé (salut).");
            machine.RemoveState(etat);
        }

        // Transitions Idle <-> Walk.
        foreach (AnimatorStateTransition t in etatIdle.transitions)
        {
            if (t.destinationState == etatWalk) etatIdle.RemoveTransition(t);
        }

        foreach (AnimatorStateTransition t in etatWalk.transitions)
        {
            if (t.destinationState == etatIdle) etatWalk.RemoveTransition(t);
        }

        AnimatorStateTransition versWalk = etatIdle.AddTransition(etatWalk);
        versWalk.hasExitTime = false;
        versWalk.duration = 0.15f;
        versWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");

        AnimatorStateTransition versIdle = etatWalk.AddTransition(etatIdle);
        versIdle.hasExitTime = false;
        versIdle.duration = 0.15f;
        versIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        rapport.Add("Transitions Idle <-> Walk : Speed > 0.1 / < 0.1, sans Exit Time.");

        EditorUtility.SetDirty(controleur);
        AssetDatabase.SaveAssets();
        Afficher("Animator", string.Join("\n", rapport));
    }

    private static bool EstSalut(string nom)
    {
        string n = nom.ToLowerInvariant();
        return n.Contains("salut") || n.Contains("hello") || n.Contains("wave") || n.Contains("greet");
    }

    private static AnimatorState TrouverEtat(AnimatorStateMachine machine, string nom)
    {
        foreach (ChildAnimatorState enfant in machine.states)
        {
            if (string.Equals(enfant.state.name, nom, System.StringComparison.OrdinalIgnoreCase))
                return enfant.state;
        }

        return null;
    }

    private static Avatar TrouverAvatar(string nomModele)
    {
        foreach (string guid in AssetDatabase.FindAssets(nomModele + " t:Model"))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            if (!System.IO.Path.GetFileNameWithoutExtension(chemin).Equals(nomModele, System.StringComparison.OrdinalIgnoreCase)) continue;

            foreach (Object objet in AssetDatabase.LoadAllAssetsAtPath(chemin))
            {
                Avatar avatar = objet as Avatar;
                if (avatar != null) return avatar;
            }
        }

        return null;
    }

    private static AnimationClip ChargerClip(string[] motsCles, Avatar avatar, bool boucle)
    {
        if (!AssetDatabase.IsValidFolder(DossierPersonnages)) return null;

        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { DossierPersonnages }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            string nomFichier = System.IO.Path.GetFileNameWithoutExtension(chemin).ToLowerInvariant();
            if (nomFichier.Contains("salute")) continue;

            bool correspond = false;
            foreach (string mot in motsCles)
            {
                if (nomFichier.Contains(mot)) correspond = true;
            }

            if (!correspond) continue;

            ConfigurerImport(chemin, avatar, boucle);

            foreach (Object objet in AssetDatabase.LoadAllAssetsAtPath(chemin))
            {
                AnimationClip clip = objet as AnimationClip;
                if (clip != null && !clip.name.StartsWith("__preview__"))
                    return clip;
            }
        }

        return null;
    }

    private static void ConfigurerImport(string chemin, Avatar avatar, bool boucle)
    {
        ModelImporter importeur = AssetImporter.GetAtPath(chemin) as ModelImporter;
        if (importeur == null) return;

        importeur.animationType = ModelImporterAnimationType.Human;
        importeur.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        importeur.sourceAvatar = avatar;

        ModelImporterClipAnimation[] clips = importeur.clipAnimations;
        if (clips == null || clips.Length == 0)
            clips = importeur.defaultClipAnimations;

        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].loopTime = boucle;
            clips[i].loopPose = boucle;

            // Le déplacement est fait par le NavMeshAgent : le corps reste sur le sol et ne glisse pas.
            clips[i].lockRootRotation = true;
            clips[i].keepOriginalOrientation = true;
            clips[i].lockRootHeightY = true;
            clips[i].keepOriginalPositionY = true;
            clips[i].lockRootPositionXZ = false;
            clips[i].keepOriginalPositionXZ = false;
        }

        importeur.clipAnimations = clips;
        importeur.SaveAndReimport();
    }

    // =====================================================================
    // 7) Vérification du NavMesh
    // =====================================================================
    [MenuItem("Laboratoire/7 - Vérifier le NavMesh (Doctor, table, microscope)")]
    public static void VerifierNavMesh()
    {
        List<string> rapport = new List<string>();

        DeplacementDoctor doctor = Object.FindAnyObjectByType<DeplacementDoctor>(FindObjectsInactive.Include);
        Transform table = TrouverTransform("TableExperience");
        Transform poste = TrouverTransform("PosteMicroscope");
        Transform destination = TrouverTransform("DestinationDoctor");

        Vector3 pointDoctor, pointTable, pointPoste;
        bool okDoctor = Verifier(rapport, "Doctor", doctor != null ? doctor.transform : null, out pointDoctor);
        bool okTable = Verifier(rapport, "TableExperience", table, out pointTable);
        bool okPoste = Verifier(rapport, "PosteMicroscope", poste, out pointPoste);
        Vector3 inutile;
        Verifier(rapport, "DestinationDoctor", destination, out inutile);

        if (okDoctor && okTable) rapport.Add("Chemin Doctor -> table : " + StatutChemin(pointDoctor, pointTable));
        if (okDoctor && okPoste) rapport.Add("Chemin Doctor -> microscope : " + StatutChemin(pointDoctor, pointPoste));

        rapport.Add("Si un point est HORS NavMesh : déplace-le sur la zone bleue (ou re-bake le NavMeshSurface), puis relance ce menu.");
        Afficher("NavMesh", string.Join("\n", rapport));
    }

    private static bool Verifier(List<string> rapport, string nom, Transform t, out Vector3 surNavMesh)
    {
        surNavMesh = Vector3.zero;

        if (t == null)
        {
            rapport.Add(nom + " : objet introuvable dans la scène.");
            return false;
        }

        NavMeshHit hit;
        if (NavMesh.SamplePosition(t.position, out hit, 3f, NavMesh.AllAreas))
        {
            surNavMesh = hit.position;
            float distance = Vector3.Distance(t.position, hit.position);
            rapport.Add(nom + " : " + (distance <= 0.5f ? "OK, sur le NavMesh." : "à " + distance.ToString("0.0") + " m du NavMesh (acceptable pour une destination, à rapprocher pour le Doctor)."));
            return true;
        }

        rapport.Add(nom + " : HORS NavMesh (aucun point à moins de 3 m). Place-le sur la zone bleue.");
        return false;
    }

    private static string StatutChemin(Vector3 depart, Vector3 arrivee)
    {
        NavMeshPath chemin = new NavMeshPath();
        if (!NavMesh.CalculatePath(depart, arrivee, NavMesh.AllAreas, chemin))
            return "aucun chemin calculé.";

        switch (chemin.status)
        {
            case NavMeshPathStatus.PathComplete: return "COMPLET (atteignable).";
            case NavMeshPathStatus.PathPartial: return "PARTIEL (obstacle ou îlot de NavMesh séparé).";
            default: return "INVALIDE.";
        }
    }

    private static Transform TrouverTransform(string nom)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            if (t.name == nom) return t;
        }

        return null;
    }

    // =====================================================================
    // 8) Simulation PC : couper les interactors XR du rig
    // =====================================================================
    [MenuItem("Laboratoire/8 - PC : couper les interactors XR du rig (UI Input)")]
    public static void CouperInteractorsXR()
    {
        List<string> rapport = new List<string>();
        int compte = 0;

        foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            if (mb == null) continue;

            string nom = mb.GetType().Name;
            if (nom != "XRPokeInteractor" && nom != "XRRayInteractor" && nom != "XRDirectInteractor" && nom != "NearFarInteractor") continue;

            Undo.RecordObject(mb, "Couper interactor XR");
            mb.enabled = false;
            EditorUtility.SetDirty(mb);
            compte++;
            rapport.Add(nom + " désactivé sur « " + mb.gameObject.name + " ».");
        }

        if (compte == 0)
            rapport.Add("Aucun interactor XR actif trouvé.");

        rapport.Add("Les sockets (XR Slide Socket) ne sont pas touchés. Relance le Play : l'avertissement « Only one UI Input Module » doit disparaître.");

        EditorSceneManager.MarkAllScenesDirty();
        Afficher("Interactors XR", string.Join("\n", rapport));
    }

    // =====================================================================
    // 9) NavMesh : les meubles deviennent des obstacles
    // =====================================================================
    [MenuItem("Laboratoire/9 - NavMesh : meubles = obstacles (puis Bake)")]
    public static void PreparerNavMesh()
    {
        List<string> rapport = new List<string>();
        int collidersAjoutes = 0;
        int obstacles = 0;

        // Le Doctor et le rig du joueur ne doivent pas être « cuits » dans le NavMesh.
        DeplacementDoctor doctor = Object.FindAnyObjectByType<DeplacementDoctor>(FindObjectsInactive.Include);
        if (doctor != null)
        {
            IgnorerDuBake(doctor.transform.root.gameObject);
            rapport.Add("Doctor ignoré au bake (" + doctor.transform.root.name + ").");
        }

        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
        {
            string nom = t.name;
            if (nom.Contains("XR Origin") || nom == "Salute")
            {
                IgnorerDuBake(t.gameObject);
                continue;
            }

            if (!nom.StartsWith("Retro_laboratory")) continue;
            if (nom.ToLowerInvariant().Contains("floor")) continue;
            if (t.parent != null && t.parent.name.StartsWith("Retro_laboratory")) continue; // on ne traite que l'objet le plus haut

            if (t.GetComponentInChildren<Collider>(true) == null && AjouterBoite(t.gameObject))
                collidersAjoutes++;

            NavMeshModifier modifier = t.GetComponent<NavMeshModifier>();
            if (modifier == null) modifier = Undo.AddComponent<NavMeshModifier>(t.gameObject);

            Undo.RecordObject(modifier, "NavMeshModifier meuble");
            modifier.overrideArea = true;
            modifier.area = 1; // Not Walkable
            modifier.applyToChildren = true;
            EditorUtility.SetDirty(modifier);
            obstacles++;
        }

        rapport.Add(obstacles + " objets « Retro_laboratory » (sauf le sol) marqués non franchissables.");
        rapport.Add(collidersAjoutes + " BoxCollider ajoutés aux meubles qui n'en avaient pas.");

        NavMeshSurface[] surfaces = Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include);
        foreach (NavMeshSurface surface in surfaces)
            rapport.Add("NavMeshSurface « " + surface.gameObject.name + " » : Collect = " + surface.collectObjects + ".");

        if (surfaces.Length > 1)
            rapport.Add("Tu as " + surfaces.Length + " NavMeshSurface : garde celui en « All » (supprime le composant des autres) pour éviter les NavMesh superposés.");

        rapport.Add("À FAIRE : sélectionne le NavMeshSurface gardé > clique Bake. Puis relance le menu 7 pour vérifier.");

        EditorSceneManager.MarkAllScenesDirty();
        Afficher("NavMesh", string.Join("\n", rapport));
    }

    private static void IgnorerDuBake(GameObject cible)
    {
        NavMeshModifier modifier = cible.GetComponent<NavMeshModifier>();
        if (modifier == null) modifier = Undo.AddComponent<NavMeshModifier>(cible);

        Undo.RecordObject(modifier, "Ignorer du bake");
        modifier.ignoreFromBuild = true;
        modifier.applyToChildren = true;
        EditorUtility.SetDirty(modifier);
    }

    private static bool AjouterBoite(GameObject cible)
    {
        Renderer[] rendus = cible.GetComponentsInChildren<Renderer>(true);
        if (rendus.Length == 0) return false;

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
                {
                    Vector3 coin = monde.center + Vector3.Scale(monde.extents, new Vector3(x, y, z));
                    local.Encapsulate(t.InverseTransformPoint(coin));
                }
            }
        }

        BoxCollider boite = Undo.AddComponent<BoxCollider>(cible);
        boite.center = local.center;
        boite.size = local.size;
        return true;
    }

    // =====================================================================
    // 10) Zone de chute du Doctor
    // =====================================================================
    [MenuItem("Laboratoire/10 - Créer la zone de chute du Doctor")]
    public static void CreerZoneChute()
    {
        DoctorReactionController reaction = Object.FindAnyObjectByType<DoctorReactionController>(FindObjectsInactive.Include);
        if (reaction == null)
        {
            Afficher("Zone de chute", "Aucun DoctorReactionController dans la scène.");
            return;
        }

        GameObject zone = GameObject.Find("ZoneChute");
        if (zone == null)
        {
            zone = new GameObject("ZoneChute");
            Undo.RegisterCreatedObjectUndo(zone, "Créer ZoneChute");

            Transform poste = TrouverTransform("PosteMicroscope");
            Vector3 position = poste != null ? poste.position + Vector3.right * 1.2f : reaction.transform.position;
            zone.transform.position = position;

            Texture2D icone = EditorGUIUtility.IconContent("sv_icon_dot6_pix16_gizmo").image as Texture2D;
            if (icone != null) EditorGUIUtility.SetIconForObject(zone, icone);
        }

        Affecter(reaction, "zoneChute", zone.transform);
        Selection.activeGameObject = zone;
        EditorSceneManager.MarkAllScenesDirty();

        Afficher("Zone de chute",
            "Repère « ZoneChute » créé et branché sur DoctorReactionController.\n" +
            "1) Déplace-le sur une zone DÉGAGÉE du sol (ni sous la table, ni dans un meuble).\n" +
            "2) Tourne-le pour que la flèche bleue (Z) pointe vers l'endroit où le Doctor doit tomber (espace libre).\n" +
            "Pendant le malaise, le Doctor titube jusqu'à ce point puis tombe dans cette direction.");
    }

    // =====================================================================
    // 11) Mode Doctor joueur : clavier + caméra toujours dans ses yeux
    // =====================================================================
    [MenuItem("Laboratoire/11 - Mode Doctor joueur (clavier + caméra dans ses yeux)")]
    public static void ActiverModeJoueur()
    {
        // 1) Un seul Doctor propre (doublons, ancienne caméra, hiérarchie).
        ReparerHierarchie();

        DeplacementDoctor principal = ChoisirPrincipal();
        Animator modele = TrouverAnimatorDoctor();
        if (principal == null || modele == null) return;

        GameObject racine = principal.gameObject;

        // 2) Le contrôleur du joueur sur la racine du Doctor.
        DoctorPlayerController joueur = racine.GetComponent<DoctorPlayerController>();
        if (joueur == null) joueur = Undo.AddComponent<DoctorPlayerController>(racine);

        Affecter(joueur, "animator", modele);

        Camera camera = Camera.main;
        if (camera != null) Affecter(joueur, "cameraYeux", camera);

        // 3) Le scénario pilote le joueur.
        LaboratoryScenarioManager scenario = Object.FindAnyObjectByType<LaboratoryScenarioManager>(FindObjectsInactive.Include);
        if (scenario != null) Affecter(scenario, "joueur", joueur);

        EditorSceneManager.MarkSceneDirty(racine.scene);

        List<string> rapport = new List<string>();
        rapport.Add("DoctorPlayerController ajouté sur « " + racine.name + " ».");
        rapport.Add(camera != null ? "Caméra des yeux : « " + camera.name + " »." : "ATTENTION : aucune Main Camera active trouvée (le script la cherchera au Play).");
        rapport.Add(scenario != null ? "Scénario branché sur le joueur." : "ATTENTION : aucun LaboratoryScenarioManager dans la scène.");
        rapport.Add("Au Play : ZQSD / flèches (Maj = courir), clic droit + souris = regarder, E = action, Entrée = étape suivante.");
        rapport.Add("Le NavMesh n'est plus utilisé pour le joueur ; les murs et meubles doivent avoir des colliders (menu 9 en ajoute).");
        Afficher("Mode Doctor joueur", string.Join("\n", rapport));
    }

    private static void Afficher(string titre, string texte)
    {
        Debug.Log("[Laboratoire] " + titre + " :\n" + texte);
        EditorUtility.DisplayDialog("Laboratoire - " + titre, texte + "\n\nPense à sauvegarder la scène (Ctrl+S).", "OK");
    }
}
