using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Script pour lier automatiquement le Character Controller au Continuous Move Provider
/// À attacher sur l'objet Continuous Move Provider
/// </summary>
public class LinkCharacterController : MonoBehaviour
{
    [Header("Références")]
    [Tooltip("Glisse ton objet XR Origin ici")]
    public GameObject xrOrigin;

    private ContinuousMoveProviderBase moveProvider;
    private CharacterController characterController;

    void Start()
    {
        // Chercher le Continuous Move Provider sur ce GameObject d'abord
        moveProvider = GetComponent<ContinuousMoveProviderBase>();
        
        // Si pas trouvé, chercher dans toute la scène
        if (moveProvider == null)
        {
            moveProvider = FindObjectOfType<ContinuousMoveProviderBase>();
        }
        
        // Chercher automatiquement le XR Origin si non assigné
        if (xrOrigin == null)
        {
            xrOrigin = GameObject.Find("XR Origin");
            if (xrOrigin == null)
            {
                // Chercher par composant XROrigin
                var xrOriginComponent = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
                if (xrOriginComponent != null)
                {
                    xrOrigin = xrOriginComponent.gameObject;
                }
            }
        }
        
        if (moveProvider == null)
        {
            Debug.LogWarning("⚠️ Continuous Move Provider non trouvé. Le script va réessayer dans quelques frames...");
            // Réessayer après un court délai au cas où le composant n'est pas encore initialisé
            Invoke(nameof(RetryLink), 0.5f);
            return;
        }
        
        if (xrOrigin != null)
        {
            // Récupère le Character Controller sur XR Origin
            characterController = xrOrigin.GetComponent<CharacterController>();
            
            if (characterController != null && moveProvider != null)
            {
                // Force l'utilisation du Character Controller
                moveProvider.enableStrafe = true;
                moveProvider.useGravity = true;
                moveProvider.enableFly = false; // Désactiver le vol pour forcer les collisions
                
                Debug.Log("✓ Character Controller lié avec succès !");
            }
            else
            {
                if (characterController == null)
                    Debug.LogWarning("⚠️ Character Controller manquant sur XR Origin !");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ XR Origin non trouvé ! Assigne-le dans l'Inspector ou nomme-le 'XR Origin'.");
        }
    }

    void RetryLink()
    {
        // Réessayer de trouver le Move Provider
        if (moveProvider == null)
        {
            moveProvider = FindObjectOfType<ContinuousMoveProviderBase>();
        }
        
        if (moveProvider != null && xrOrigin != null)
        {
            characterController = xrOrigin.GetComponent<CharacterController>();
            
            if (characterController != null)
            {
                moveProvider.enableStrafe = true;
                moveProvider.useGravity = true;
                moveProvider.enableFly = false;
                
                Debug.Log("✓ Character Controller lié avec succès (après retry) !");
            }
        }
        else if (moveProvider == null)
        {
            Debug.LogError("❌ Continuous Move Provider toujours manquant après retry ! Vérifie qu'il est présent dans la scène.");
        }
    }
}