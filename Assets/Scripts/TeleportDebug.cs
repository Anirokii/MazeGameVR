using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Script de debug pour voir les événements de téléportation
/// Attacher sur Left Controller et Right Controller (optionnel)
/// </summary>
public class TeleportDebug : MonoBehaviour
{
    private XRRayInteractor rayInteractor;

    void Start()
    {
        rayInteractor = GetComponent<XRRayInteractor>();
        
        if (rayInteractor != null)
        {
            rayInteractor.selectEntered.AddListener(OnSelectEntered);
            rayInteractor.selectExited.AddListener(OnSelectExited);
            rayInteractor.hoverEntered.AddListener(OnHoverEntered);
            Debug.Log($"TeleportDebug attaché à {gameObject.name}");
        }
    }

    void OnSelectEntered(SelectEnterEventArgs args)
    {
        Debug.Log($"SELECT ENTERED sur {args.interactableObject.transform.name}");
    }

    void OnSelectExited(SelectExitEventArgs args)
    {
        Debug.Log($"SELECT EXITED sur {args.interactableObject.transform.name} - TÉLÉPORTATION!");
    }

    void OnHoverEntered(HoverEnterEventArgs args)
    {
        Debug.Log($"HOVER sur {args.interactableObject.transform.name}");
    }
}