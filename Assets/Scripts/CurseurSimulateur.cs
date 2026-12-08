using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Aide pour le XR Device Simulator : verrouille / libère le curseur avec F3, sans dépendre de la touche ².
/// Écrit aussi dans la Console si Unity reçoit bien la touche ² (diagnostic).
/// Actif seulement en mode VR (ModeJeu). À mettre sur l'objet ModeJeu.
/// </summary>
public class CurseurSimulateur : MonoBehaviour
{
    [SerializeField] private Key toucheBascule = Key.F3;
    [SerializeField] private bool verrouillerAuDemarrage;

    private void Start()
    {
        ModeJeu mode = FindAnyObjectByType<ModeJeu>();
        if (mode != null && mode.ModeActuel != ModeJeu.Mode.VR)
        {
            enabled = false;
            return;
        }

        if (verrouillerAuDemarrage)
            Verrouiller(true);
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.backquoteKey.wasPressedThisFrame)
            Debug.Log("[Curseur] Unity reçoit bien la touche ² (position « backquote »).");

        if (Keyboard.current[toucheBascule].wasPressedThisFrame)
            Verrouiller(Cursor.lockState != CursorLockMode.Locked);
    }

    private void OnDisable()
    {
        if (Cursor.lockState == CursorLockMode.Locked)
            Verrouiller(false);
    }

    private static void Verrouiller(bool actif)
    {
        Cursor.lockState = actif ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !actif;
        Debug.Log("[Curseur] " + (actif ? "Verrouillé : la souris pilote le casque." : "Libre : tu peux cliquer sur l'interface."));
    }
}
