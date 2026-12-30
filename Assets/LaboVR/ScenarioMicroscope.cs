using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Scénario : analyser 3 lames au microscope (poser, observer, identifier, retirer).
public class ScenarioMicroscope : MonoBehaviour
{
    public XRSocketInteractor platine;

    enum Etape { Poser, Observer, Question, Retirer, Fin }
    Etape etape;
    int numero, grossissement, score;

    // Les noms des lames dans la scène
    readonly string[] lames = { "Lame_Jaune", "Lame_Verte", "Lame_Rouge" };
    readonly string[] couleurs = { "JAUNE", "VERTE", "ROUGE" };
    readonly string[] reponses = { "Oignon", "Bactéries", "Sang" };
    readonly string[] explications =
    {
        "Des cellules végétales : parois rectangulaires et noyaux.",
        "Des bacilles : petites bactéries en bâtonnets.",
        "Des globules rouges (sans noyau) et quelques globules blancs."
    };

    Text consigne, message;
    RawImage image;
    Button[] zooms = new Button[3];
    Button[] choix = new Button[3];
    Button rejouer, ranger;
    Vector3[] departs = new Vector3[3];
    Quaternion[] rotations = new Quaternion[3];
    Camera casque;

    void Start()
    {
        var rect = (RectTransform)transform;
        consigne = Texte(rect, 0, 270, 760, 110, 32);
        image = new GameObject("Oculaire", typeof(RawImage)).GetComponent<RawImage>();
        image.transform.SetParent(rect, false);
        image.rectTransform.sizeDelta = new Vector2(280, 280);
        image.rectTransform.anchoredPosition = new Vector2(0, 60);
        message = Texte(rect, 0, -125, 760, 80, 28);

        int[] valeurs = { 4, 10, 40 };
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            zooms[i] = Bouton(rect, valeurs[i] + "x", (i - 1) * 250, -210, () => Zoomer(k));
            choix[i] = Bouton(rect, reponses[i], (i - 1) * 250, -300, () => Repondre(k));
        }
        rejouer = Bouton(rect, "Recommencer", 0, -300,
            () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        ranger = Bouton(rect, "Ranger la lame", 0, -260, () => StartCoroutine(Ranger()));
        for (int i = 0; i < 3; i++)
        {
            var l = GameObject.Find(lames[i]).transform;
            departs[i] = l.position;
            rotations[i] = l.rotation;
        }
        // Le panneau est dessiné par-dessus le décor : un meuble ne peut plus le cacher
        var dessus = new Material(Canvas.GetDefaultCanvasMaterial());
        dessus.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always);
        foreach (var element in GetComponentsInChildren<Graphic>(true))
            element.material = dessus;

        var rig = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (rig != null) casque = rig.Camera;
        GetComponent<Canvas>().worldCamera = casque;

        Aller(Etape.Poser);
    }

    void Update()
    {
        // Le panneau regarde toujours le joueur (texte jamais à l'envers)
        var cam = casque != null ? casque : Camera.main;
        if (cam != null)
        {
            // Panneau à droite du microscope, à hauteur des yeux
            var vers = Vector3.ProjectOnPlane(platine.transform.position - cam.transform.position, Vector3.up);
            if (Time.timeSinceLevelLoad < 2f && vers.sqrMagnitude > 0.04f)
            {
                // À 90 cm du joueur, un peu à droite du microscope : rien ne le cache
                var place = cam.transform.position + Quaternion.Euler(0f, -40f, 0f) * vers.normalized * 1.1f + Vector3.up * 0.2f;
                transform.localScale = Vector3.one * 0.0011f;
                transform.position = place;
            }

            var dir = Vector3.ProjectOnPlane(transform.position - cam.transform.position, Vector3.up);
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
        }

        if (etape == Etape.Fin) return;
        // Aide à la pose : la bonne lame tenue près du microscope s'accroche au socket
        if (etape == Etape.Poser && !platine.hasSelection)
        {
            var lame = GameObject.Find(lames[numero]);
            var saisie = lame != null
                ? lame.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>() : null;
            if (saisie != null && saisie.isSelected &&
                Vector3.Distance(lame.transform.position, platine.transform.position) < 0.5f)
            {
                var objet = (UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)saisie;
                platine.interactionManager.CancelInteractableSelection(objet);
                platine.interactionManager.SelectEnter((IXRSelectInteractor)platine, objet);
            }
        }

        string posee = platine.hasSelection
            ? platine.firstInteractableSelected.transform.name : null;

        if (etape == Etape.Poser && posee != null)
        {
            if (posee == lames[numero]) Aller(Etape.Observer);
            else message.text = "Ce n'est pas la lame demandée. Retire-la.";
        }
        else if ((etape == Etape.Observer || etape == Etape.Question) && posee != lames[numero])
            Aller(Etape.Poser);
        else if (etape == Etape.Retirer && posee == null)
        {
            numero++;
            Aller(numero < lames.Length ? Etape.Poser : Etape.Fin);
        }
    }

    void Zoomer(int niveau)
    {
        if (etape != Etape.Observer && etape != Etape.Question) return;
        if (etape == Etape.Observer && niveau > grossissement)
        {
            message.text = "Au microscope, on commence par le plus faible grossissement.";
            return;
        }
        image.texture = Dessiner(numero, 1 << niveau);
        if (etape == Etape.Observer && niveau == grossissement)
        {
            grossissement++;
            if (grossissement == 3) Aller(Etape.Question);
            else message.text = "Bien. Passe au grossissement suivant.";
        }
    }

    void Repondre(int k)
    {
        if (etape != Etape.Question) return;
        if (k == numero)
        {
            score += 10;
            Aller(Etape.Retirer);
        }
        else
        {
            score -= 2;
            message.text = "Non. Observe encore la forme des cellules.";
        }
    }

    // Détache la lame du socket et la remet à sa place sur la table
    System.Collections.IEnumerator Ranger()
    {
        if (etape != Etape.Retirer) yield break;
        int i = numero;
        var lame = GameObject.Find(lames[i]);
        platine.socketActive = false;
        yield return null;
        var corps = lame.GetComponent<Rigidbody>();
        corps.position = departs[i];
        corps.rotation = rotations[i];
        lame.transform.SetPositionAndRotation(departs[i], rotations[i]);
        if (!corps.isKinematic)
        {
            corps.linearVelocity = Vector3.zero;
            corps.angularVelocity = Vector3.zero;
        }
        yield return new WaitForSeconds(0.5f);
        platine.socketActive = true;
    }

    void Aller(Etape nouvelle)
    {
        etape = nouvelle;
        foreach (var b in zooms) b.gameObject.SetActive(etape == Etape.Observer || etape == Etape.Question);
        foreach (var b in choix) b.gameObject.SetActive(etape == Etape.Question);
        rejouer.gameObject.SetActive(etape == Etape.Fin);
        ranger.gameObject.SetActive(etape == Etape.Retirer);
        image.enabled = etape != Etape.Poser && etape != Etape.Fin;
        message.text = "";

        switch (etape)
        {
            case Etape.Poser:
                consigne.text = "Échantillon " + (numero + 1) + "/3 : pose la lame " + couleurs[numero] + " sur la platine du microscope.";
                grossissement = 0;
                image.texture = null;
                break;
            case Etape.Observer:
                consigne.text = "Observe l'échantillon : 4x, puis 10x, puis 40x.";
                image.enabled = false;
                image.texture = null;
                break;
            case Etape.Question:
                consigne.text = "Quel est cet échantillon ?";
                break;
            case Etape.Retirer:
                consigne.text = "Correct ! Clique sur « Ranger la lame ».";
                message.text = explications[numero];
                break;
            case Etape.Fin:
                consigne.text = "Analyse terminée. Score : " + score + " / 30";
                break;
        }
    }

    void LateUpdate()
    {
        image.enabled = image.texture != null && etape != Etape.Poser && etape != Etape.Fin;
    }

    // Image dessinée par code : ce que l'on voit dans l'oculaire
    static Texture2D Dessiner(int type, int zoom)
    {
        const int n = 256;
        var t = new Texture2D(n, n);
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (x - n / 2f) / zoom + 500f, v = (y - n / 2f) / zoom + 500f;
            Color c;
            if (type == 0) // oignon
            {
                float ligne = Mathf.Floor(v / 30f);
                float a = Mathf.Repeat(u + ligne * 23f, 64f), b = Mathf.Repeat(v, 30f);
                c = new Color(0.95f, 0.88f, 0.55f);
                if (a < 3f || b < 3f) c = new Color(0.5f, 0.4f, 0.1f);
                else if (Vector2.Distance(new Vector2(a, b), new Vector2(40, 16)) < 6f) c = new Color(0.65f, 0.35f, 0.1f);
            }
            else
            {
                int i = Mathf.FloorToInt(u / 24f), j = Mathf.FloorToInt(v / 24f);
                float h = Mathf.Repeat(Mathf.Sin(i * 12.9f + j * 78.2f) * 437.5f, 1f);
                var p = new Vector2(Mathf.Repeat(u, 24f) - 12f, Mathf.Repeat(v, 24f) - 12f);
                if (type == 1) // bacilles
                {
                    p = Quaternion.Euler(0, 0, h * 180f) * p;
                    float d = Vector2.Distance(p, new Vector2(Mathf.Clamp(p.x, -6f, 6f), 0));
                    c = d < 3f ? new Color(0.2f, 0.45f, 0.2f) : new Color(0.82f, 0.95f, 0.82f);
                }
                else // sang
                {
                    float r = p.magnitude;
                    c = new Color(1f, 0.9f, 0.85f);
                    if (h > 0.93f && r < 11f) c = r < 6f ? new Color(0.35f, 0.15f, 0.55f) : new Color(0.75f, 0.65f, 0.85f);
                    else if (r < 10f) c = r < 4f ? new Color(0.95f, 0.55f, 0.5f) : new Color(0.75f, 0.15f, 0.15f);
                }
            }
            bool dehors = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) > n / 2f;
            t.SetPixel(x, y, dehors ? Color.black : c);
        }
        t.Apply();
        return t;
    }

    static Text Texte(RectTransform parent, float x, float y, float l, float h, int police)
    {
        var t = new GameObject("Texte", typeof(Text)).GetComponent<Text>();
        t.transform.SetParent(parent, false);
        t.rectTransform.anchoredPosition = new Vector2(x, y);
        t.rectTransform.sizeDelta = new Vector2(l, h);
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = police;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    static Button Bouton(RectTransform parent, string nom, float x, float y, UnityEngine.Events.UnityAction action)
    {
        var o = new GameObject(nom, typeof(Image), typeof(Button));
        o.transform.SetParent(parent, false);
        var r = (RectTransform)o.transform;
        r.anchoredPosition = new Vector2(x, y);
        r.sizeDelta = new Vector2(230, 70);
        var texte = Texte(r, 0, 0, 230, 70, 30);
        texte.color = Color.black;
        texte.text = nom;
        var b = o.GetComponent<Button>();
        b.onClick.AddListener(action);
        return b;
    }
}
