using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Panneau plus grand, textes contrastés et boutons colorés. A ajouter sur PanneauScenario.
public class StylePanneau : MonoBehaviour
{
    public float taille = 0.0016f;

    IEnumerator Start()
    {
        // Attendre que le scénario et l'accueil aient créé leurs éléments
        yield return null;
        yield return null;

        foreach (var bouton in GetComponentsInChildren<Button>(true))
        {
            var image = bouton.GetComponent<Image>();
            switch (bouton.name)
            {
                case "4x":
                case "10x":
                case "40x":
                    image.color = new Color(0.55f, 0.85f, 1f);
                    break;
                case "Oignon":
                case "Bactéries":
                case "Sang":
                    image.color = new Color(1f, 0.85f, 0.4f);
                    break;
                default:
                    image.color = new Color(0.4f, 0.9f, 0.55f);
                    break;
            }
        }

        // Contour noir autour des textes blancs
        foreach (var texte in GetComponentsInChildren<Text>(true))
            if (texte.color == Color.white)
                texte.gameObject.AddComponent<Outline>().effectDistance = new Vector2(1.5f, -1.5f);
    }

    void LateUpdate()
    {
        transform.localScale = Vector3.one * taille;
    }
}
