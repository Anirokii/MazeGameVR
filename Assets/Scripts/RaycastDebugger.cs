using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Debug pour voir ce que le rayon détecte
/// Attacher sur "Right Controller"
/// </summary>
public class RaycastDebugger : MonoBehaviour
{
    private XRRayInteractor rayInteractor;
    
    void Start()
    {
        rayInteractor = GetComponent<XRRayInteractor>();
        
        if (rayInteractor != null)
        {
            Debug.Log("=== RAYCAST DEBUGGER ===");
            Debug.Log($"Enable UI Interaction: {rayInteractor.enableUIInteraction}");
            Debug.Log($"Interaction Layer Mask: {rayInteractor.interactionLayers.value}");
            
            // S'abonner aux événements
            rayInteractor.hoverEntered.AddListener(OnHoverEntered);
        }
    }
    
    void OnHoverEntered(HoverEnterEventArgs args)
    {
        Debug.Log($"🎯 RAYON DÉTECTE : {args.interactableObject.transform.name}");
        Debug.Log($"   Layer : {LayerMask.LayerToName(args.interactableObject.transform.gameObject.layer)}");
        Debug.Log($"   Tag : {args.interactableObject.transform.tag}");
    }
    
    void Update()
    {
        // Afficher ce que le rayon voit
        if (rayInteractor != null && Input.GetKeyDown(KeyCode.Space))
        {
            RaycastHit hit;
            if (Physics.Raycast(transform.position, transform.forward, out hit, 30f))
            {
                Debug.Log($"📍 Physique Raycast HIT : {hit.collider.gameObject.name}");
                Debug.Log($"   Layer : {LayerMask.LayerToName(hit.collider.gameObject.layer)}");
                Debug.Log($"   Distance : {hit.distance}");
            }
            else
            {
                Debug.Log("📍 Physique Raycast : RIEN");
            }
        }
    }
}