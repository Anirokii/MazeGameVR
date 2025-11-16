using UnityEngine;

/// <summary>
/// Script pour tester les collisions du Character Controller
/// Attacher sur "XR Origin" (optionnel, pour debug)
/// </summary>
public class CollisionTest : MonoBehaviour
{
    private CharacterController controller;
    
    void Start()
    {
        controller = GetComponent<CharacterController>();
        Debug.Log("=== COLLISION TEST DÉMARRÉ ===");
        Debug.Log($"Character Controller détecté: {controller != null}");
        if (controller != null)
        {
            Debug.Log($"Radius: {controller.radius}");
            Debug.Log($"Height: {controller.height}");
            Debug.Log($"Center: {controller.center}");
            Debug.Log($"Skin Width: {controller.skinWidth}");
        }
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Debug.Log($"🔴 COLLISION DÉTECTÉE avec: {hit.gameObject.name}");
        Debug.Log($"   Tag: {hit.gameObject.tag}");
        Debug.Log($"   Layer: {LayerMask.LayerToName(hit.gameObject.layer)}");
        Debug.Log($"   Position du mur: {hit.point}");
        Debug.Log($"   Normal: {hit.normal}");
    }

    void Update()
    {
        // Afficher la position toutes les secondes
        if (Time.frameCount % 60 == 0)
        {
            Debug.Log($"Position joueur: {transform.position}");
        }
    }
}