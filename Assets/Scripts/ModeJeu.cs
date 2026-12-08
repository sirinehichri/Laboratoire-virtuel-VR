using UnityEngine;

/// <summary>
/// Sélecteur de mode : VR (XR Origin, manettes ou XR Device Simulator) ou PC (Doctor joueur au clavier).
/// Un seul mode est actif à la fois : les objets et composants de l'autre mode sont désactivés au démarrage.
/// À mettre sur un objet actif ; les listes sont remplies par le menu « Laboratoire VR > 1 - Installer le sélecteur ».
/// </summary>
[DefaultExecutionOrder(-1000)]
public class ModeJeu : MonoBehaviour
{
    public enum Mode
    {
        PC,
        VR
    }

    [SerializeField] private Mode mode = Mode.VR;

    [Header("Actifs seulement en VR")]
    [SerializeField] private GameObject[] objetsVR;
    [SerializeField] private Behaviour[] composantsVR;

    [Header("Actifs seulement en PC (Doctor joueur)")]
    [SerializeField] private GameObject[] objetsPC;
    [SerializeField] private Behaviour[] composantsPC;

    public Mode ModeActuel
    {
        get { return mode; }
    }

    private void Awake()
    {
        Appliquer(mode);
    }

    public void Appliquer(Mode nouveauMode)
    {
        mode = nouveauMode;
        bool vr = nouveauMode == Mode.VR;

        // D'abord les composants, ensuite les objets : un objet réactivé exécute son Awake tout de suite,
        // les scripts de l'autre mode doivent déjà être désactivés à ce moment-là.
        ActiverComposants(composantsVR, vr);
        ActiverComposants(composantsPC, !vr);
        ActiverObjets(objetsVR, vr);
        ActiverObjets(objetsPC, !vr);

        Debug.Log("[ModeJeu] Mode " + nouveauMode + " actif.");
    }

    private static void ActiverObjets(GameObject[] objets, bool actif)
    {
        if (objets == null) return;

        foreach (GameObject objet in objets)
        {
            if (objet != null)
                objet.SetActive(actif);
        }
    }

    private static void ActiverComposants(Behaviour[] composants, bool actif)
    {
        if (composants == null) return;

        foreach (Behaviour composant in composants)
        {
            if (composant != null)
                composant.enabled = actif;
        }
    }
}
