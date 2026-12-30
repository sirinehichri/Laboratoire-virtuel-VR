using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Objectif : ranger chaque instrument sur le socle de sa couleur.
public class MissionLabo : MonoBehaviour
{
    public SocketFiltre[] sockets;
    public InstrumentLabo[] instruments;
    public Text texte;
    public Button boutonBille;
    public Button boutonReset;
    public Transform pointApparition;

    Vector3[] positions;
    Quaternion[] rotations;
    readonly List<GameObject> billes = new List<GameObject>();

    void Start()
    {
        positions = instruments.Select(i => i.transform.position).ToArray();
        rotations = instruments.Select(i => i.transform.rotation).ToArray();
        boutonBille.onClick.AddListener(CreerBille);
        boutonReset.onClick.AddListener(Reinitialiser);
    }

    void Update()
    {
        int ranges = sockets.Count(s => s.hasSelection);
        texte.text = ranges == sockets.Length
            ? "Bravo ! Laboratoire rangé."
            : "Range chaque instrument sur son socle : " + ranges + " / " + sockets.Length;
    }

    void CreerBille()
    {
        var bille = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bille.transform.position = pointApparition.position;
        bille.transform.localScale = Vector3.one * 0.08f;
        bille.AddComponent<Rigidbody>();
        bille.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        billes.Add(bille);
    }

    void Reinitialiser()
    {
        foreach (var b in billes) Destroy(b);
        billes.Clear();
        StartCoroutine(Replacer());
    }

    System.Collections.IEnumerator Replacer()
    {
        // Les sockets sont coupés un court instant pour lâcher les instruments
        foreach (var s in sockets) s.socketActive = false;
        yield return null;
        for (int i = 0; i < instruments.Length; i++)
        {
            var corps = instruments[i].GetComponent<Rigidbody>();
            corps.position = positions[i];
            corps.rotation = rotations[i];
            instruments[i].transform.SetPositionAndRotation(positions[i], rotations[i]);
            if (!corps.isKinematic)
            {
                corps.linearVelocity = Vector3.zero;
                corps.angularVelocity = Vector3.zero;
            }
        }
        yield return new WaitForSeconds(0.2f);
        foreach (var s in sockets) s.socketActive = true;
    }
}
