using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Affiche des bactéries animées dans le champ de la caméra du microscope (MicroscopeRenderCamera).
/// Trois types, de couleurs différentes : bacilles (vert), coques (magenta), spirilles (orange).
/// Le placement est calculé à partir de la caméra, donc le zoom (FOV) les agrandit réellement ;
/// elles sont plus nombreuses au centre pour rester visibles à X40 et X100.
/// Aucun asset externe n'est nécessaire (formes générées par code).
/// </summary>
public class BacteriaVisualizationController : MonoBehaviour
{
    [SerializeField] private MicroscopeObservationController observation;
    [Tooltip("Optionnel : la cellule/lame observée. Sert à régler la distance des bactéries à la caméra.")]
    [SerializeField] private Transform cible;
    [SerializeField] private int nombreMax = 80;
    [SerializeField] private float dureeContamination = 8f;
    [SerializeField] private float fovReference = 60f;
    [Tooltip("Taille d'une bactérie par rapport à la largeur du champ à X4.")]
    [SerializeField] private float tailleRelative = 0.012f;
    [SerializeField] private float amplitudeMouvement = 0.012f;
    [SerializeField] private float exposantCentre = 2f;

    public string Description => "Bacilles (vert), coques (magenta) et spirilles (orange) : contamination bactérienne de l'échantillon.";
    public bool Contamine { get; private set; }
    public int NombreActif => actifs;

    private class Bacterie
    {
        public Transform racine;
        public Vector2 base2D;
        public float phase;
        public float vitesse;
        public float angle;
        public float apparition;
    }

    private readonly List<Bacterie> bacteries = new List<Bacterie>();
    private Transform conteneur;
    private Vector3 origine;
    private Vector3 droite;
    private Vector3 haut;
    private float demiLargeur;
    private float chrono;
    private int actifs;

    public void Contaminer()
    {
        Nettoyer();

        Camera camera = observation != null ? observation.ObservationCamera : null;
        if (camera == null)
        {
            Debug.LogWarning("[Bacteries] Caméra du microscope introuvable : assigne « observation ».");
            return;
        }

        float distance = 0.5f;
        int couche = 0;
        if (cible != null)
        {
            distance = Vector3.Dot(cible.position - camera.transform.position, camera.transform.forward);
            couche = cible.gameObject.layer;
        }

        distance = Mathf.Max(distance * 0.98f, camera.nearClipPlane * 1.5f + 0.01f);

        origine = camera.transform.position + camera.transform.forward * distance;
        droite = camera.transform.right;
        haut = camera.transform.up;
        demiLargeur = distance * Mathf.Tan(fovReference * 0.5f * Mathf.Deg2Rad);

        if ((camera.cullingMask & (1 << couche)) == 0)
            Debug.LogWarning("[Bacteries] La caméra du microscope ne voit pas la couche " + LayerMask.LayerToName(couche) + ".");

        conteneur = new GameObject("Bacteries").transform;
        conteneur.SetParent(transform, false);

        float taille = demiLargeur * 2f * tailleRelative;

        for (int i = 0; i < nombreMax; i++)
        {
            int type = i % 3;
            Bacterie b = new Bacterie();
            b.racine = CreerBacterie(type, taille, couche);
            b.racine.gameObject.SetActive(false);

            float u = Mathf.Pow(Random.value, exposantCentre);
            float a = Random.value * Mathf.PI * 2f;
            b.base2D = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * u * demiLargeur;
            b.phase = Random.value * 100f;
            b.vitesse = 0.4f + Random.value * 0.8f;
            b.angle = Random.value * 360f;
            b.apparition = (i / (float)nombreMax) * dureeContamination;
            bacteries.Add(b);
        }

        chrono = 0f;
        actifs = 0;
        Contamine = true;
    }

    public void Nettoyer()
    {
        if (conteneur != null)
            Destroy(conteneur.gameObject);

        bacteries.Clear();
        conteneur = null;
        actifs = 0;
        Contamine = false;
    }

    private void Update()
    {
        if (!Contamine) return;

        chrono += Time.deltaTime;
        Quaternion orientation = Quaternion.LookRotation(Vector3.Cross(droite, haut), haut);
        int compteur = 0;

        foreach (Bacterie b in bacteries)
        {
            if (b.racine == null) continue;

            if (chrono < b.apparition) continue;

            if (!b.racine.gameObject.activeSelf)
                b.racine.gameObject.SetActive(true);

            compteur++;

            float t = Time.time * b.vitesse + b.phase;
            float dx = (Mathf.PerlinNoise(t, 0.3f) - 0.5f) * 2f * amplitudeMouvement * demiLargeur * 2f;
            float dy = (Mathf.PerlinNoise(0.7f, t) - 0.5f) * 2f * amplitudeMouvement * demiLargeur * 2f;

            b.racine.position = origine + droite * (b.base2D.x + dx) + haut * (b.base2D.y + dy);
            b.racine.rotation = orientation * Quaternion.Euler(0f, 0f, b.angle + Mathf.Sin(t * 1.7f) * 25f);

            float pousse = Mathf.Clamp01((chrono - b.apparition) / 1f);
            b.racine.localScale = Vector3.one * pousse;
        }

        actifs = compteur;
    }

    private Transform CreerBacterie(int type, float taille, int couche)
    {
        GameObject racine = new GameObject("Bacterie_" + type);
        racine.transform.SetParent(conteneur, false);
        racine.layer = couche;

        if (type == 0)
        {
            // Bacille : capsule allongée
            GameObject c = Forme(PrimitiveType.Capsule, racine.transform, new Color(0.3f, 0.85f, 0.35f), couche);
            c.transform.localScale = new Vector3(taille * 0.4f, taille * 0.5f, taille * 0.4f);
        }
        else if (type == 1)
        {
            // Coque : sphère
            GameObject s = Forme(PrimitiveType.Sphere, racine.transform, new Color(0.85f, 0.25f, 0.6f), couche);
            s.transform.localScale = Vector3.one * taille * 0.55f;
        }
        else
        {
            // Spirille : chaîne de petites sphères en zigzag
            for (int i = 0; i < 6; i++)
            {
                GameObject s = Forme(PrimitiveType.Sphere, racine.transform, new Color(0.95f, 0.65f, 0.2f), couche);
                s.transform.localScale = Vector3.one * taille * 0.28f;
                s.transform.localPosition = new Vector3(Mathf.Sin(i * 1.5f) * taille * 0.2f, (i - 2.5f) * taille * 0.22f, 0f);
            }
        }

        return racine.transform;
    }

    private GameObject Forme(PrimitiveType type, Transform parent, Color couleur, int couche)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) Destroy(collider);

        go.transform.SetParent(parent, false);
        go.layer = couche;

        Renderer rendu = go.GetComponent<Renderer>();
        if (rendu != null) rendu.material.color = couleur;

        return go;
    }
}
