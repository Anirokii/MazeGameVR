using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Contrôle l'UI 3D près de la porte pour régénérer le labyrinthe
/// Attacher sur "DoorUICanvas"
/// </summary>
public class DoorUIController : MonoBehaviour
{
    [Header("Références UI")]
    public Slider widthSlider;
    public Slider depthSlider;
    public Slider fakePathsSlider;
    public TextMeshProUGUI widthLabel;
    public TextMeshProUGUI depthLabel;
    public TextMeshProUGUI fakePathsLabel;
    public Button rebuildButton;
    
    [Header("Références Jeu")]
    public GameObject mazeGenerator;
    public GameObject xrOrigin;
    public GameObject vrManager;
    
    [Header("Configuration")]
    public float distanceActivation = 2f; // Distance pour activer l'UI
    public bool alwaysVisible = true; // DEBUG : toujours visible pour tester
    
    private Canvas canvas;
    private MazeGeneratorController mazeController;
    private bool isRebuilding = false;

    void Start()
    {
        canvas = GetComponent<Canvas>();
        
        // DEBUG : Forcer l'activation pour tester
        if (alwaysVisible)
        {
            canvas.enabled = true;
            Debug.Log($"🎨 Canvas FORCÉ visible. Position : {transform.position}");
        }
        else
        {
            canvas.enabled = false;
            Debug.Log("🎨 Canvas en mode distance (sera activé près de la porte)");
        }
        
        // Récupérer le MazeGeneratorController
        if (mazeGenerator != null)
        {
            mazeController = mazeGenerator.GetComponent<MazeGeneratorController>();
        }
        else
        {
            Debug.LogError("❌ MazeGenerator non assigné dans DoorUIController !");
        }
        
        // Vérifier XR Origin
        if (xrOrigin == null)
        {
            Debug.LogError("❌ XR Origin non assigné dans DoorUIController !");
        }
        
        // Configurer les sliders
        if (widthSlider != null)
        {
            widthSlider.onValueChanged.AddListener(OnWidthChanged);
            OnWidthChanged(widthSlider.value);
        }
        
        if (depthSlider != null)
        {
            depthSlider.onValueChanged.AddListener(OnDepthChanged);
            OnDepthChanged(depthSlider.value);
        }
        
        if (fakePathsSlider != null)
        {
            fakePathsSlider.onValueChanged.AddListener(OnFakePathsChanged);
            OnFakePathsChanged(fakePathsSlider.value);
        }
        
        // Configurer le bouton
        if (rebuildButton != null)
        {
            rebuildButton.onClick.AddListener(OnRebuildClicked);
        }
        
        Debug.Log("✓ Door UI Controller initialisé");
    }

    void Update()
    {
        // Mode debug : toujours visible
        if (alwaysVisible)
        {
            canvas.enabled = true;
            if (xrOrigin != null)
            {
                FacePlayer();
            }
            return;
        }
        
        // Vérifier la distance du joueur avec la porte
        CheckPlayerDistance();
        
        // Faire tourner l'UI vers le joueur
        if (canvas.enabled && xrOrigin != null)
        {
            FacePlayer();
        }
    }

    void CheckPlayerDistance()
    {
        if (xrOrigin == null)
        {
            Debug.LogWarning("⚠️ XR Origin non assigné dans DoorUIController !");
            return;
        }
        
        float distance = Vector3.Distance(
            transform.position,
            Camera.main.transform.position
        );        
        // DEBUG : Afficher la distance en continu
        if (Time.frameCount % 60 == 0) // Une fois par seconde
        {
            Debug.Log($"📏 Distance de la porte : {distance:F2}m (activation < {distanceActivation}m)");
        }
        
        // Activer/désactiver l'UI selon la distance
        if (distance <= distanceActivation && !isRebuilding)
        {
            if (!canvas.enabled)
            {
                canvas.enabled = true;
                Debug.Log($"🚪 UI de la porte ACTIVÉE ! Distance : {distance:F2}m");
            }
        }
        else
        {
            if (canvas.enabled && !isRebuilding)
            {
                canvas.enabled = false;
                Debug.Log($"🚪 UI de la porte DÉSACTIVÉE. Distance : {distance:F2}m");
            }
        }
    }

    void FacePlayer()
    {
        // Faire face au joueur
        Vector3 direction =transform.position - xrOrigin.transform.position;
        direction.y = 0; // Garder l'UI verticale
        
        if (direction != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }
        
    }

    void OnWidthChanged(float value)
    {
        if (widthLabel != null)
        {
            widthLabel.text = $"Width: {(int)value}";
        }
    }

    void OnDepthChanged(float value)
    {
        if (depthLabel != null)
        {
            depthLabel.text = $"Depth: {(int)value}";
        }
    }

    void OnFakePathsChanged(float value)
    {
        if (fakePathsLabel != null)
        {
            fakePathsLabel.text = $"Fake Paths: {(int)value}";
        }
    }

    public void OnRebuildClicked()
    {
        if (isRebuilding)
        {
            Debug.LogWarning("⚠️ Reconstruction déjà en cours...");
            return;
        }
        
        Debug.Log("🔨 RECONSTRUCTION DU LABYRINTHE !");
        
        StartCoroutine(RebuildMaze());
    }

    System.Collections.IEnumerator RebuildMaze()
    {
        isRebuilding = true;
        
        // Désactiver le bouton
        if (rebuildButton != null)
        {
            rebuildButton.interactable = false;
        }
        
        // Récupérer les valeurs
        int newWidth = (int)widthSlider.value;
        int newDepth = (int)depthSlider.value;
        int newFakePaths = (int)fakePathsSlider.value;
        
        Debug.Log($"Nouveaux paramètres : {newWidth}x{newDepth}, Fake Paths: {newFakePaths}");
        
        // Appliquer les paramètres au MazeGeneratorController
        if (mazeController != null)
        {
            mazeController.width = newWidth;
            mazeController.depth = newDepth;
            mazeController.minFakePaths = newFakePaths;
            mazeController.maxFakePaths = newFakePaths + 10;

            if (mazeController.outputRoot != null)
            {
                foreach (Transform child in mazeController.outputRoot)
                {
                    Destroy(child.gameObject);
                }
            }

            mazeController.ClearInternalGroup();
            yield return new WaitForSeconds(0.5f);           
            
            // GÉNÉRER
            mazeController.GenerateAndFix();
            
            Debug.Log("✓ Génération terminée");
        }
        
        // Attendre que Unity instancie les obje    ts
        yield return new WaitForSeconds(1.5f);
        
        // Reconfigurer le VR (tags + téléportation + placement joueur)
        if (vrManager != null)
        {
            var vrSetup = vrManager.GetComponent<VRMazeSetup>();
            if (vrSetup != null)
            {
                vrSetup.SetupVR();
                vrSetup.PlacePlayerSafely();
            }
        }
        
        yield return new WaitForSeconds(0.5f);
        
        // Réactiver le bouton
        if (rebuildButton != null)
        {
            rebuildButton.interactable = true;
        }
        
        isRebuilding = false;
        
        Debug.Log("✅ LABYRINTHE RECONSTRUIT !");
    }
}