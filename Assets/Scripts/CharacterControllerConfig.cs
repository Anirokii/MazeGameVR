using UnityEngine;
using Unity.XR.CoreUtils;

/// <summary>
/// Script pour configurer automatiquement le CharacterController sur le XR Origin
/// À attacher sur le XR Origin
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(XROrigin))]
public class CharacterControllerConfig : MonoBehaviour
{
    [Header("Configuration CharacterController")]
    [Tooltip("Rayon de la capsule du CharacterController")]
    public float radius = 0.3f;
    
    [Tooltip("Hauteur minimale de la capsule")]
    public float minHeight = 1.5f;
    
    [Tooltip("Hauteur maximale de la capsule")]
    public float maxHeight = 2.5f;

    [Header("Configuration Collisions")]
    [Tooltip("Épaisseur de la peau pour les collisions (plus petit = collisions plus précises)")]
    public float skinWidth = 0.01f;
    
    [Tooltip("Distance minimale de mouvement (0 = permet les très petits mouvements)")]
    public float minMoveDistance = 0f;
    
    [Tooltip("Hauteur de marche (escaliers)")]
    public float stepOffset = 0.1f;

    private CharacterController characterController;
    private XROrigin xrOrigin;

    void Awake()
    {
        characterController = GetComponent<CharacterController>();
        xrOrigin = GetComponent<XROrigin>();
        
        if (characterController == null)
        {
            Debug.LogError("CharacterController manquant ! Le script RequireComponent devrait l'ajouter automatiquement.");
            return;
        }
        
        ConfigureCharacterController();
    }

    void Update()
    {
        // Ajuster la taille et la position du Character Controller selon la hauteur de la caméra
        if (xrOrigin != null && xrOrigin.CameraInOriginSpaceHeight > 0)
        {
            float height = Mathf.Clamp(xrOrigin.CameraInOriginSpaceHeight, minHeight, maxHeight);
            characterController.height = height;

            Vector3 center = xrOrigin.CameraInOriginSpacePos;
            center.y = height / 2f;
            characterController.center = center;
        }
    }

    void ConfigureCharacterController()
    {
        if (characterController == null)
            return;

        // Configuration de base
        characterController.radius = radius;
        characterController.skinWidth = skinWidth;
        characterController.minMoveDistance = minMoveDistance;
        characterController.stepOffset = stepOffset;
        
        // S'assurer que le CharacterController est bien configuré pour les collisions
        if (characterController.height < minHeight)
        {
            characterController.height = minHeight;
        }

        Debug.Log($"✓ CharacterController configuré - Radius: {characterController.radius}, Height: {characterController.height}, SkinWidth: {characterController.skinWidth}");
    }

    [ContextMenu("Réappliquer la configuration")]
    public void ReapplyConfiguration()
    {
        ConfigureCharacterController();
        Debug.Log("✓ Configuration CharacterController réappliquée !");
    }
}

