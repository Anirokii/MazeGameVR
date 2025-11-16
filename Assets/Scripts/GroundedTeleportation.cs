using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Script pour s'assurer que le joueur reste au niveau du sol après téléportation
/// Attacher sur "Teleportation Provider"
/// </summary>
public class GroundedTeleportation : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Hauteur du joueur au-dessus du sol")]
    public float playerHeight = 0.1f;
    
    [Tooltip("Tag des floors")]
    public string floorTag = "Floor";

    private TeleportationProvider teleportProvider;

    void Start()
    {
        teleportProvider = GetComponent<TeleportationProvider>();
        
        if (teleportProvider != null)
        {
            // S'abonner à l'événement de fin de téléportation
            teleportProvider.endLocomotion += OnTeleportEnd;
        }
    }

    void OnTeleportEnd(LocomotionSystem locomotionSystem)
    {
        // Récupérer le XR Origin
        GameObject xrOrigin = GameObject.Find("XR Origin");
        
        if (xrOrigin != null)
        {
            // Faire un raycast vers le bas pour trouver le sol
            RaycastHit hit;
            Vector3 position = xrOrigin.transform.position;
            
            if (Physics.Raycast(position + Vector3.up * 2f, Vector3.down, out hit, 10f))
            {
                // Si on a touché un floor, ajuster la position
                if (hit.collider.CompareTag(floorTag))
                {
                    Vector3 newPosition = hit.point;
                    newPosition.y += playerHeight;
                    xrOrigin.transform.position = newPosition;
                    
                    Debug.Log($"Position ajustée au sol : Y = {newPosition.y}");
                }
            }
        }
    }

    void OnDestroy()
    {
        if (teleportProvider != null)
        {
            teleportProvider.endLocomotion -= OnTeleportEnd;
        }
    }
}