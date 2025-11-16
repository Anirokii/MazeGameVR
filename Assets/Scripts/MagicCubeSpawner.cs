using UnityEngine;

/// <summary>
/// Spawn le cube magique après la génération du labyrinthe
/// Attacher sur "VR Manager"
/// </summary>
public class MagicCubeSpawner : MonoBehaviour
{
    [Header("Références")]
    public GameObject magicCubePrefab;
    public GameObject mazeGenerator;
    
    [Header("Configuration")]
    public float spawnDelay = 2f; // Délai après la génération du maze
    
    private GameObject currentCube;

    public void SpawnMagicCube()
    {
        if (magicCubePrefab == null)
        {
            Debug.LogError("❌ Magic Cube Prefab non assigné !");
            return;
        }
        
        // Détruire l'ancien cube s'il existe
        if (currentCube != null)
        {
            Destroy(currentCube);
        }
        
        // Créer le nouveau cube
        currentCube = Instantiate(magicCubePrefab);
        currentCube.name = "MagicDoorCube";
        
        // Configurer la référence au maze
        MagicDoorCube cubeScript = currentCube.GetComponent<MagicDoorCube>();
        if (cubeScript != null)
        {
            cubeScript.mazeGenerator = mazeGenerator;
        }
        
        Debug.Log("✨ Magic Cube spawné !");
    }

    // Appeler cette méthode depuis VRMazeSetup.SetupVR()
    public void SpawnAfterDelay()
    {
        Invoke(nameof(SpawnMagicCube), spawnDelay);
    }
}