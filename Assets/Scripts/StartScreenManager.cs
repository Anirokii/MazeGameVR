using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Script ULTRA-SIMPLIFIÉ pour lancer le jeu
/// Attacher sur "StartScreen"
/// </summary>
public class StartScreenManager : MonoBehaviour
{
    [Header("UI")]
    public Button startButton;
    public GameObject startScreenPanel;
    public GameObject loadingPanel;
    public TMPro.TextMeshProUGUI loadingText;
    
    [Header("Jeu")]
    public GameObject mazeGenerator;
    public GameObject xrOrigin;
    public GameObject vrManager;

    void Start()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        
        if (loadingPanel != null) loadingPanel.SetActive(false);
        if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
        
        Debug.Log("✓ Prêt");
    }

    public void OnStartClicked()
    {
        Debug.Log("=== START ===");
        if (startButton != null) startButton.interactable = false;
        StartCoroutine(LaunchGame());
    }

    IEnumerator LaunchGame()
    {
        // 1. Afficher loading
        if (loadingPanel != null) loadingPanel.SetActive(true);
        if (loadingText != null) loadingText.text = "Génération...";
        yield return new WaitForSeconds(0.2f);
        
        // 2. GÉNÉRER
        Debug.Log("🎲 Génération du labyrinthe...");
        var controller = mazeGenerator.GetComponent<MazeGeneratorController>();
        if (controller != null)
        {
            controller.GenerateAndFix();
            Debug.Log("✅ Génération terminée");
        }
        else
        {
            Debug.LogError("❌ MazeGeneratorController non trouvé !");
            yield break;
        }
        
        // 3. ATTENDRE que Unity instancie (IMPORTANT !)
        if (loadingText != null) loadingText.text = "Chargement...";
        yield return new WaitForSeconds(1.5f);
        
        // 4. CONFIGURER VR
        if (loadingText != null) loadingText.text = "Configuration VR...";
        var vrSetup = vrManager.GetComponent<VRMazeSetup>();
        if (vrSetup != null)
        {
            vrSetup.SetupVR();
        }
        yield return new WaitForSeconds(0.3f);
        
        // 5. LANCER
        if (loadingPanel != null) loadingPanel.SetActive(false);
        if (startScreenPanel != null) startScreenPanel.SetActive(false);
        if (xrOrigin != null) xrOrigin.SetActive(true);
        
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        
        Debug.Log("✅ JEU DÉMARRÉ !");
    }
}