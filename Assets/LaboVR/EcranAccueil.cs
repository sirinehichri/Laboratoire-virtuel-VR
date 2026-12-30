using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Écran d'accueil : objectif et commandes. A ajouter sur PanneauScenario.
public class EcranAccueil : MonoBehaviour
{
    IEnumerator Start()
    {
        yield return null; // attendre que le scénario ait créé ses textes et boutons

        var fond = Element("Accueil", transform, Vector2.zero, new Vector2(800, 700));
        fond.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.12f, 0.24f, 1f);

        Texte(fond, "LABORATOIRE DE BIOLOGIE", 270, 70, 46, new Color(0.4f, 0.9f, 1f));
        Texte(fond, "Objectif : apprendre à utiliser un microscope\net à identifier 3 échantillons.",
              160, 110, 32, Color.white);
        Texte(fond, "1. Prends la lame demandée (bouton Grip)\n" +
                    "2. Pose-la sur la platine du microscope\n" +
                    "3. Observe à 4x, 10x puis 40x (gâchette)\n" +
                    "4. Identifie l'échantillon\n\n" +
                    "Joystick gauche : marcher\nJoystick droit : se téléporter",
              -40, 290, 28, Color.white);

        var bouton = Element("Commencer", fond, new Vector2(0, -270), new Vector2(320, 90));
        var image = bouton.gameObject.AddComponent<Image>();
        image.color = new Color(0.25f, 0.85f, 0.45f);
        bouton.gameObject.AddComponent<Button>().onClick.AddListener(() => fond.gameObject.SetActive(false));
        Texte(bouton, "Commencer", 0, 90, 36, Color.black);

        // Dessiné par-dessus le décor, comme le reste du panneau
        var dessus = new Material(Canvas.GetDefaultCanvasMaterial());
        dessus.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
        foreach (var element in fond.GetComponentsInChildren<Graphic>(true))
            element.material = dessus;
    }

    static RectTransform Element(string nom, Transform parent, Vector2 position, Vector2 taille)
    {
        var r = (RectTransform)new GameObject(nom, typeof(RectTransform)).transform;
        r.SetParent(parent, false);
        r.anchoredPosition = position;
        r.sizeDelta = taille;
        return r;
    }

    static void Texte(RectTransform parent, string contenu, float y, float hauteur, int police, Color couleur)
    {
        var t = Element("Texte", parent, new Vector2(0, y), new Vector2(760, hauteur))
            .gameObject.AddComponent<Text>();
        t.text = contenu;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = police;
        t.color = couleur;
        t.alignment = TextAnchor.MiddleCenter;
        t.raycastTarget = false;
    }
}
