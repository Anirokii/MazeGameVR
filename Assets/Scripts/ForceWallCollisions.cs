using UnityEngine;

/// <summary>
/// Script pour forcer la configuration correcte de tous les murs
/// Attacher sur "VR Manager"
/// </summary>
public class ForceWallCollisions : MonoBehaviour
{
    [Header("Configuration")]
    [Tooltip("Exécuter automatiquement au démarrage")]
    public bool autoExecute = true;
    
    [Tooltip("Délai avant exécution")]
    public float executionDelay = 1f;

    void Start()
    {
        if (autoExecute)
        {
            Invoke(nameof(ConfigureAllWalls), executionDelay);
        }
    }

    [ContextMenu("Configure All Walls")]
    public void ConfigureAllWalls()
    {
        Debug.Log("=== CONFIGURATION DES MURS ===");
        
        // Méthode 1 : Par tag
        GameObject[] taggedWalls = GameObject.FindGameObjectsWithTag("Wall");
        Debug.Log($"Trouvé {taggedWalls.Length} murs avec tag 'Wall'");
        
        foreach (GameObject wall in taggedWalls)
        {
            ConfigureWall(wall);
        }
        
        // Méthode 2 : Par nom (au cas où les tags ne sont pas assignés)
        GameObject[] allObjects = FindObjectsOfType<GameObject>();
        int extraWalls = 0;
        
        foreach (GameObject obj in allObjects)
        {
            if (obj.name.Contains("Cube_Wall") && !obj.CompareTag("Wall"))
            {
                ConfigureWall(obj);
                extraWalls++;
            }
        }
        
        Debug.Log($"✓ {taggedWalls.Length + extraWalls} murs configurés au total");
    }

    void ConfigureWall(GameObject wall)
    {
        // 1. Supprimer tout Rigidbody
        Rigidbody rb = wall.GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (Application.isPlaying)
                Destroy(rb);
            else
                DestroyImmediate(rb);
        }

        // 2. Configurer le Box Collider
        BoxCollider collider = wall.GetComponent<BoxCollider>();
        if (collider == null)
        {
            collider = wall.AddComponent<BoxCollider>();
        }
        
        collider.isTrigger = false;
        collider.material = null;
        
        // Augmenter légèrement la taille pour éviter les gaps
        Vector3 size = collider.size;
        if (size.x < 1f) size.x = 1f;
        if (size.y < 1f) size.y = 1f;
        if (size.z < 1f) size.z = 1f;
        collider.size = size;

        // 3. Tag et Static
        if (!wall.CompareTag("Wall"))
        {
            try { wall.tag = "Wall"; } catch { }
        }
        
        wall.isStatic = true;
        wall.layer = LayerMask.NameToLayer("Default");
    }
}