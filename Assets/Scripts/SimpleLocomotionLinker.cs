using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Script pour lier tous les floors au Locomotion System
/// Attacher sur "Locomotion System"
/// </summary>
public class SimpleLocomotionLinker : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Glisse ton Teleportation Provider ici")]
    public TeleportationProvider teleportationProvider;
    
    [Tooltip("Tag des floors à lier")]
    public string floorTag = "Floor";
    
    [Tooltip("Délai avant de lier (pour attendre la génération)")]
    public float linkDelay = 1f;

    void Start()
    {
        // Si pas assigné manuellement, chercher automatiquement
        if (teleportationProvider == null)
        {
            teleportationProvider = FindObjectOfType<TeleportationProvider>();
        }
        
        Invoke(nameof(LinkAllFloors), linkDelay);
    }

    void LinkAllFloors()
    {
        if (teleportationProvider == null)
        {
            Debug.LogError("Teleportation Provider non trouvé ! Assigne-le dans l'Inspector.");
            return;
        }
        
        GameObject[] floors = GameObject.FindGameObjectsWithTag(floorTag);
        
        Debug.Log($"Liaison de {floors.Length} floors au Teleportation Provider...");
        
        foreach (GameObject floor in floors)
        {
            TeleportationArea area = floor.GetComponent<TeleportationArea>();
            
            if (area != null)
            {
                area.teleportationProvider = teleportationProvider;
                Debug.Log($"Floor '{floor.name}' lié !");
            }
        }
        
        Debug.Log("✓ Tous les floors sont liés !");
    }

    public void RelinkFloors()
    {
        LinkAllFloors();
    }
}