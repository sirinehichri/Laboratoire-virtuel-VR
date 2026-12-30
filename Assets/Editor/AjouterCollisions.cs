// A placer dans Assets/Editor/. Menu : Labo VR > Ajouter les collisions
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AjouterCollisions
{
    [MenuItem("Labo VR/Ajouter les collisions")]
    public static void Ajouter()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var tous = scene.GetRootGameObjects()
            .SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();

        // 1. Murs et meubles du laboratoire
        int nombre = 0;
        foreach (var racine in tous.Where(t => t.name.StartsWith("Retro_laboratory") && !t.name.Contains("floor")))
            foreach (var filtre in racine.GetComponentsInChildren<MeshFilter>())
                if (filtre.sharedMesh != null && filtre.GetComponent<Collider>() == null)
                {
                    filtre.gameObject.AddComponent<MeshCollider>();
                    nombre++;
                }

        // 2. Limites invisibles autour de la zone de marche
        var zone = tous.FirstOrDefault(t => t.name == "ZoneTeleportation");
        if (zone != null && tous.All(t => t.name != "Limites"))
        {
            var sol = zone.GetComponent<BoxCollider>();
            var c = zone.position;
            float x = sol.size.x / 2f, z = sol.size.z / 2f;
            var limites = new GameObject("Limites").transform;
            Mur(limites, new Vector3(c.x + x, c.y + 1.5f, c.z), new Vector3(0.1f, 3f, 2f * z));
            Mur(limites, new Vector3(c.x - x, c.y + 1.5f, c.z), new Vector3(0.1f, 3f, 2f * z));
            Mur(limites, new Vector3(c.x, c.y + 1.5f, c.z + z), new Vector3(2f * x, 3f, 0.1f));
            Mur(limites, new Vector3(c.x, c.y + 1.5f, c.z - z), new Vector3(2f * x, 3f, 0.1f));
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Collisions ajoutées : " + nombre + " objets. Enregistre avec Ctrl+S.");
    }

    static void Mur(Transform parent, Vector3 position, Vector3 taille)
    {
        var mur = new GameObject("Mur");
        mur.transform.SetParent(parent);
        mur.transform.position = position;
        mur.AddComponent<BoxCollider>().size = taille;
    }
}
