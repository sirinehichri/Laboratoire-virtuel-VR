// Menu : Labo VR > Finaliser la scène
using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class FinaliserLabo
{
    [MenuItem("Labo VR/Finaliser la scène")]
    public static void Finaliser()
    {
        PreparerSceneVR.Preparer();
        var origin = Object.FindAnyObjectByType<XROrigin>();
        if (origin == null) return;
        if (GameObject.Find("Poste_TP") != null)
        {
            Debug.Log("Poste_TP existe déjà.");
            return;
        }

        var zone = GameObject.Find("ZoneTeleportation");
        float sol = zone != null ? zone.transform.position.y + 0.05f : 0f;
        var avant = Vector3.ProjectOnPlane(origin.transform.forward, Vector3.up).normalized;
        var poste = new GameObject("Poste_TP").transform;
        poste.position = new Vector3(origin.transform.position.x, sol, origin.transform.position.z) + avant * 0.9f;
        poste.rotation = Quaternion.LookRotation(avant);

        Forme("Table", PrimitiveType.Cube, poste, new Vector3(0, 0.8f, 0), new Vector3(1.4f, 0.06f, 0.6f), Color.gray);

        string[] noms = { "Becher", "Fiole", "Erlenmeyer" };
        Color[] couleurs = { Color.red, Color.green, Color.blue };
        var sockets = new SocketFiltre[3];
        var instruments = new InstrumentLabo[3];

        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 0.35f;

            var objet = Forme(noms[i], PrimitiveType.Cylinder, poste, new Vector3(x, 0.93f, -0.15f),
                new Vector3(0.08f + 0.02f * i, 0.09f, 0.08f + 0.02f * i), couleurs[i]);
            objet.AddComponent<Rigidbody>();
            objet.AddComponent<XRGrabInteractable>();
            instruments[i] = objet.AddComponent<InstrumentLabo>();
            instruments[i].id = noms[i];

            var socle = Forme("Socle_" + noms[i], PrimitiveType.Cylinder, poste, new Vector3(x, 0.835f, 0.15f),
                new Vector3(0.16f, 0.005f, 0.16f), couleurs[i]);
            Object.DestroyImmediate(socle.GetComponent<Collider>());

            var s = new GameObject("Socket_" + noms[i]);
            s.transform.SetParent(poste, false);
            s.transform.localPosition = new Vector3(x, 0.93f, 0.15f);
            var collision = s.AddComponent<SphereCollider>();
            collision.isTrigger = true;
            collision.radius = 0.1f;
            sockets[i] = s.AddComponent<SocketFiltre>();
            sockets[i].idAccepte = noms[i];
        }

        // Panneau en World Space, lisible au casque
        var canvas = new GameObject("PanneauMission", typeof(Canvas), typeof(TrackedDeviceGraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rect = canvas.GetComponent<RectTransform>();
        rect.SetParent(poste, false);
        rect.sizeDelta = new Vector2(600, 300);
        rect.localPosition = new Vector3(0, 1.45f, 0.4f);
        rect.localScale = Vector3.one * 0.0022f;

        var mission = poste.gameObject.AddComponent<MissionLabo>();
        mission.sockets = sockets;
        mission.instruments = instruments;
        mission.texte = Texte(rect, new Vector2(0, 70), new Vector2(580, 120), Color.white);
        mission.boutonBille = Bouton(rect, "Bille", -130);
        mission.boutonReset = Bouton(rect, "Reset", 130);

        var point = new GameObject("PointApparition").transform;
        point.SetParent(poste, false);
        point.localPosition = new Vector3(0.55f, 1.1f, 0);
        mission.pointApparition = point;

        CreerCorps(origin);
        EditorSceneManager.MarkSceneDirty(poste.gameObject.scene);
        Debug.Log("Labo prêt. Enregistre avec Ctrl+S puis lance Play.");
    }

    static void CreerCorps(XROrigin origin)
    {
        var racine = new GameObject("CorpsHumanoide");
        racine.transform.SetParent(origin.transform, false);
        var corps = racine.AddComponent<CorpsHumanoide>();
        var enfants = origin.GetComponentsInChildren<Transform>(true);
        corps.tete = origin.Camera != null ? origin.Camera.transform : null;
        corps.mainGauche = enfants.FirstOrDefault(t => t.name == "Left Controller");
        corps.mainDroite = enfants.FirstOrDefault(t => t.name == "Right Controller");
        corps.torse = Membre("Torse", racine.transform, new Vector3(0.3f, 0.25f, 0.18f));
        corps.brasGauche = Membre("BrasGauche", racine.transform, new Vector3(0.07f, 0.25f, 0.07f));
        corps.brasDroit = Membre("BrasDroit", racine.transform, new Vector3(0.07f, 0.25f, 0.07f));
    }

    static Transform Membre(string nom, Transform parent, Vector3 echelle)
    {
        var objet = Forme(nom, PrimitiveType.Capsule, parent, Vector3.zero, echelle, Color.white);
        Object.DestroyImmediate(objet.GetComponent<Collider>());
        return objet.transform;
    }

    static GameObject Forme(string nom, PrimitiveType type, Transform parent, Vector3 pos, Vector3 echelle, Color couleur)
    {
        var objet = GameObject.CreatePrimitive(type);
        objet.name = nom;
        objet.transform.SetParent(parent, false);
        objet.transform.localPosition = pos;
        objet.transform.localScale = echelle;
        var rendu = objet.GetComponent<Renderer>();
        var matiere = new Material(rendu.sharedMaterial);
        matiere.color = couleur;
        rendu.sharedMaterial = matiere;
        return objet;
    }

    static Text Texte(Transform parent, Vector2 pos, Vector2 taille, Color couleur)
    {
        var texte = new GameObject("Texte", typeof(Text)).GetComponent<Text>();
        texte.transform.SetParent(parent, false);
        texte.rectTransform.anchoredPosition = pos;
        texte.rectTransform.sizeDelta = taille;
        texte.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texte.fontSize = 34;
        texte.alignment = TextAnchor.MiddleCenter;
        texte.color = couleur;
        return texte;
    }

    static Button Bouton(Transform parent, string nom, float x)
    {
        var objet = new GameObject("Bouton" + nom, typeof(Image), typeof(Button));
        objet.transform.SetParent(parent, false);
        var rect = objet.GetComponent<RectTransform>();
        rect.anchoredPosition = new Vector2(x, -70);
        rect.sizeDelta = new Vector2(200, 80);
        Texte(rect, Vector2.zero, rect.sizeDelta, Color.black).text = nom;
        return objet.GetComponent<Button>();
    }
}
