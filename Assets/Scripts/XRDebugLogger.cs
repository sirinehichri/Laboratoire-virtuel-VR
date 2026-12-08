using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Outil de diagnostic : écrit dans la Console chaque survol, saisie et dépôt des objets XR Grab Interactable
/// et des XR Socket Interactor de la scène. À mettre sur n'importe quel objet actif (par ex. ModeJeu) ;
/// à retirer avant la présentation si tu veux une Console propre.
/// </summary>
public class XRDebugLogger : MonoBehaviour
{
    private readonly List<XRGrabInteractable> objets = new List<XRGrabInteractable>();
    private readonly List<XRSocketInteractor> sockets = new List<XRSocketInteractor>();

    private void Start()
    {
        foreach (XRGrabInteractable g in FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Include))
        {
            g.hoverEntered.AddListener(OnObjetSurvole);
            g.selectEntered.AddListener(OnObjetSaisi);
            g.selectExited.AddListener(OnObjetLache);
            objets.Add(g);
        }

        foreach (XRSocketInteractor s in FindObjectsByType<XRSocketInteractor>(FindObjectsInactive.Include))
        {
            s.hoverEntered.AddListener(OnSocketSurvole);
            s.selectEntered.AddListener(OnSocketOccupe);
            s.selectExited.AddListener(OnSocketLibere);
            sockets.Add(s);
        }

        Debug.Log("[XR] " + objets.Count + " objet(s) saisissable(s) et " + sockets.Count + " socket(s) surveillés.");

        if (objets.Count == 0)
            Debug.LogWarning("[XR] Aucun XR Grab Interactable dans la scène : rien ne pourra être saisi.");

        if (FindObjectsByType<XRInteractionManager>(FindObjectsInactive.Exclude).Length == 0)
            Debug.LogWarning("[XR] Aucun XR Interaction Manager actif dans la scène.");
    }

    private void OnDestroy()
    {
        foreach (XRGrabInteractable g in objets)
        {
            if (g == null) continue;
            g.hoverEntered.RemoveListener(OnObjetSurvole);
            g.selectEntered.RemoveListener(OnObjetSaisi);
            g.selectExited.RemoveListener(OnObjetLache);
        }

        foreach (XRSocketInteractor s in sockets)
        {
            if (s == null) continue;
            s.hoverEntered.RemoveListener(OnSocketSurvole);
            s.selectEntered.RemoveListener(OnSocketOccupe);
            s.selectExited.RemoveListener(OnSocketLibere);
        }
    }

    private void OnObjetSurvole(HoverEnterEventArgs args)
    {
        Debug.Log("[Grab] « " + args.interactableObject.transform.name + " » survolé par « " + args.interactorObject.transform.name + " ».");
    }

    private void OnObjetSaisi(SelectEnterEventArgs args)
    {
        Debug.Log("[Grab] « " + args.interactableObject.transform.name + " » SAISI par « " + args.interactorObject.transform.name + " ».");
    }

    private void OnObjetLache(SelectExitEventArgs args)
    {
        Debug.Log("[Grab] « " + args.interactableObject.transform.name + " » relâché par « " + args.interactorObject.transform.name + " ».");
    }

    private void OnSocketSurvole(HoverEnterEventArgs args)
    {
        Debug.Log("[Socket] « " + args.interactableObject.transform.name + " » est dans la zone de « " + args.interactorObject.transform.name + " ».");
    }

    private void OnSocketOccupe(SelectEnterEventArgs args)
    {
        Debug.Log("[Socket] « " + args.interactableObject.transform.name + " » EMBOÎTÉ dans « " + args.interactorObject.transform.name + " ».");
    }

    private void OnSocketLibere(SelectExitEventArgs args)
    {
        Debug.Log("[Socket] « " + args.interactableObject.transform.name + " » retiré de « " + args.interactorObject.transform.name + " ».");
    }
}
