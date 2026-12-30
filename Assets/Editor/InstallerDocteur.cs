// A placer dans Assets/Editor/. Menu : Labo VR > Docteur = mon corps
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class InstallerDocteur
{
    [MenuItem("Labo VR/Docteur = mon corps")]
    public static void Installer()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var racines = scene.GetRootGameObjects();
        var origin = racines.SelectMany(g => g.GetComponentsInChildren<XROrigin>()).FirstOrDefault();
        var animator = racines.SelectMany(g => g.GetComponentsInChildren<Animator>())
            .Where(a => a.isHuman && a.runtimeAnimatorController != null)
            .OrderByDescending(a => a.runtimeAnimatorController.name == "DoctroController")
            .FirstOrDefault();
        if (origin == null || origin.Camera == null || animator == null)
        {
            Debug.LogError("XR Origin ou Doctor introuvable. Ouvre sisi et lance d'abord 'Finaliser la scène'.");
            return;
        }

        var enfants = origin.GetComponentsInChildren<Transform>(true);
        var gauche = enfants.FirstOrDefault(t => t.name == "Left Controller");
        var droite = enfants.FirstOrDefault(t => t.name == "Right Controller");
        if (gauche == null || droite == null)
        {
            Debug.LogError("Manettes introuvables dans le XR Origin.");
            return;
        }

        // Couper les anciens scripts et la navigation du Doctor
        foreach (var script in racines.SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true)))
            if (script != null && script.GetType().Name.Contains("Doctor"))
                script.enabled = false;
        foreach (var agent in animator.GetComponentsInParent<NavMeshAgent>(true)
                     .Concat(animator.GetComponentsInChildren<NavMeshAgent>(true)))
            agent.enabled = false;
        foreach (var collision in animator.transform.root.GetComponentsInChildren<Collider>(true))
            collision.enabled = false;
        foreach (var corps in animator.transform.root.GetComponentsInChildren<Rigidbody>(true))
            corps.isKinematic = true;

        var ancien = origin.transform.Find("CorpsHumanoide");
        if (ancien != null) ancien.gameObject.SetActive(false);

        var avatar = origin.GetComponent<AvatarDocteur>();
        if (avatar == null) avatar = origin.gameObject.AddComponent<AvatarDocteur>();
        avatar.animator = animator;
        avatar.origine = origin.transform;
        avatar.tete = origin.Camera.transform;
        avatar.manetteGauche = gauche;
        avatar.manetteDroite = droite;

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Le Doctor est maintenant ton corps. Enregistre avec Ctrl+S.");
    }
}
