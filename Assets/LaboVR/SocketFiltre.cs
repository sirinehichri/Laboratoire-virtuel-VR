using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

// Socket qui n'accepte qu'un seul type d'instrument.
public class SocketFiltre : XRSocketInteractor
{
    public string idAccepte;

    bool Accepte(UnityEngine.XR.Interaction.Toolkit.Interactables.IXRInteractable objet)
    {
        var instrument = objet.transform.GetComponent<InstrumentLabo>();
        return instrument != null && instrument.id == idAccepte;
    }

    public override bool CanHover(IXRHoverInteractable objet) =>
        base.CanHover(objet) && Accepte(objet);

    public override bool CanSelect(IXRSelectInteractable objet) =>
        base.CanSelect(objet) && Accepte(objet);
}
