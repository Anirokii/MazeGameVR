using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

/// <summary>
/// Script pour corriger le problème de collision avec le clavier AZERTY
/// Désactive la translation directe du XR Device Simulator et force l'utilisation du CharacterController
/// À attacher sur un GameObject dans la scène (ex: "VR Manager")
/// </summary>
public class KeyboardMovementFix : MonoBehaviour
{
    [Header("Références")]
    [Tooltip("Le XR Device Simulator (cherché automatiquement si vide)")]
    public XRDeviceSimulator deviceSimulator;
    
    [Tooltip("Le Continuous Move Provider (cherché automatiquement si vide)")]
    public ContinuousMoveProviderBase moveProvider;
    
    [Tooltip("Le XR Origin avec CharacterController")]
    public GameObject xrOrigin;

    [Header("Configuration Vitesses")]
    [Tooltip("Vitesse de marche normale (sans Shift)")]
    public float walkSpeed = 1.2f;
    
    [Tooltip("Vitesse de course (avec Shift)")]
    public float runSpeed = 3f;
    
    [Tooltip("Touche pour courir (par défaut LeftShift)")]
    public KeyCode runKey = KeyCode.LeftShift;

    [Header("Configuration XR Device Simulator")]
    [Tooltip("Désactiver complètement la translation clavier du simulateur")]
    public bool disableSimulatorTranslation = true;

    private CharacterController characterController;

    void Start()
    {
        // Chercher automatiquement les composants si non assignés
        if (deviceSimulator == null)
        {
            deviceSimulator = FindObjectOfType<XRDeviceSimulator>();
        }

        if (moveProvider == null)
        {
            moveProvider = FindObjectOfType<ContinuousMoveProviderBase>();
        }

        if (xrOrigin == null)
        {
            xrOrigin = GameObject.Find("XR Origin");
        }

        if (xrOrigin != null)
        {
            characterController = xrOrigin.GetComponent<CharacterController>();
        }

        // Configurer le XR Device Simulator
        ConfigureDeviceSimulator();

        // Configurer le CharacterController
        ConfigureCharacterController();

        // Configurer le Move Provider
        ConfigureMoveProvider();

        Debug.Log("✓ KeyboardMovementFix configuré !");
    }

    void Update()
    {
        // Gérer les vitesses de déplacement
        if (moveProvider != null)
        {
            bool isRunning = Input.GetKey(runKey);
            moveProvider.moveSpeed = isRunning ? runSpeed : walkSpeed;
        }
        
        // S'assurer que le XR Device Simulator ne permet pas de mouvement vertical
        // (au cas où il serait réactivé)
        if (deviceSimulator != null && disableSimulatorTranslation)
        {
            if (deviceSimulator.keyboardYTranslateSpeed != 0f)
            {
                deviceSimulator.keyboardYTranslateSpeed = 0f;
            }
        }
        
        // S'assurer que le joueur reste au sol si la gravité est activée
        if (characterController != null && moveProvider != null && moveProvider.useGravity)
        {
            // La gravité du CharacterController devrait déjà gérer ça,
            // mais on peut forcer une vérification si nécessaire
        }
    }

    void ConfigureDeviceSimulator()
    {
        if (deviceSimulator == null)
        {
            Debug.LogWarning("⚠️ XR Device Simulator non trouvé - la translation directe pourrait toujours être active");
            return;
        }

        if (disableSimulatorTranslation)
        {
            // Désactiver COMPLÈTEMENT les vitesses de translation du simulateur
            // Cela force l'utilisation du ContinuousMoveProvider au lieu de la translation directe
            deviceSimulator.keyboardXTranslateSpeed = 0f;
            deviceSimulator.keyboardYTranslateSpeed = 0f; // IMPORTANT : Désactiver le mouvement vertical
            deviceSimulator.keyboardZTranslateSpeed = 0f;
            deviceSimulator.keyboardBodyTranslateMultiplier = 0f; // Désactiver complètement le mode body
            
            Debug.Log("✓ Translation clavier du XR Device Simulator désactivée (Y=0 pour éviter la montée)");
        }
        else
        {
            // Réduire les vitesses si on veut garder une petite translation
            deviceSimulator.keyboardXTranslateSpeed = 0f;
            deviceSimulator.keyboardYTranslateSpeed = 0f; // Toujours désactiver Y pour éviter la montée
            deviceSimulator.keyboardZTranslateSpeed = 0f;
            deviceSimulator.keyboardBodyTranslateMultiplier = 1f; // Garder à 1 pour le mode body
        }
    }

    void ConfigureCharacterController()
    {
        if (characterController == null)
        {
            Debug.LogWarning("⚠️ CharacterController non trouvé sur XR Origin");
            return;
        }

        // Configuration optimale pour les collisions
        characterController.minMoveDistance = 0f; // Permet les petits mouvements
        characterController.skinWidth = 0.01f; // Épaisseur de la peau pour les collisions
        characterController.stepOffset = 0.1f; // Hauteur de marche
        
        // S'assurer que le CharacterController est bien configuré
        if (characterController.radius < 0.2f)
        {
            characterController.radius = 0.3f; // Rayon minimum pour éviter de passer à travers
        }

        Debug.Log($"✓ CharacterController configuré - Radius: {characterController.radius}, Height: {characterController.height}");
    }

    void ConfigureMoveProvider()
    {
        if (moveProvider == null)
        {
            Debug.LogWarning("⚠️ ContinuousMoveProvider non trouvé");
            return;
        }

        // S'assurer que le Move Provider utilise le CharacterController
        moveProvider.enableStrafe = true;
        moveProvider.useGravity = true; // IMPORTANT : La gravité ramène le joueur au sol
        moveProvider.enableFly = false; // Désactiver le vol pour forcer les collisions
        
        // S'assurer que le mode de gravité est "Immediately" pour qu'elle s'applique tout le temps
        if (moveProvider.gravityApplicationMode != ContinuousMoveProviderBase.GravityApplicationMode.Immediately)
        {
            moveProvider.gravityApplicationMode = ContinuousMoveProviderBase.GravityApplicationMode.Immediately;
        }
        
        // Vitesse initiale
        moveProvider.moveSpeed = walkSpeed;

        Debug.Log($"✓ ContinuousMoveProvider configuré - Speed: {moveProvider.moveSpeed}, Gravity: {moveProvider.useGravity}");
    }

    [ContextMenu("Réappliquer la configuration")]
    public void ReapplyConfiguration()
    {
        ConfigureDeviceSimulator();
        ConfigureCharacterController();
        ConfigureMoveProvider();
        Debug.Log("✓ Configuration réappliquée !");
    }
}

