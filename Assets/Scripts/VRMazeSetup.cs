using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using System.Collections.Generic;

/// <summary>
/// Script SIMPLIFIÉ pour configurer le VR après génération
/// Attacher sur "VR Manager"
/// </summary>
public class VRMazeSetup : MonoBehaviour
{
    [Header("Références VR")]
    public TeleportationProvider teleportationProvider;
    public GameObject xrOrigin;
    
    [Header("Références Maze")]
    public GameObject mazeGenerator; // Pour trouver où sont les cubes
    
    [Header("Configuration")]
    public float spawnHeight = 0.5f;

    public void SetupVR()
    {
        Debug.Log("=== CONFIGURATION VR SIMPLIFIÉE ===");
        
        // 1. Trouver les cubes directement dans le MazeGenerator
        AssignTagsAndLinkTeleportation();
        
        // 2. Placer le joueur
        PlacePlayerOnRandomFloor();

        var doorPositioner = GetComponent<UIDoorPositioner>();
        if (doorPositioner != null)
        {
            doorPositioner.PositionUIAtDoor(xrOrigin.transform);
        }

        // 4. NOUVEAU : Spawner le cube magique
        var cubeSpawner = GetComponent<MagicCubeSpawner>();
        if (cubeSpawner != null)
        {
            cubeSpawner.SpawnAfterDelay();  
            Debug.Log("✨ Spawner de cube magique appelé !");
        }
        else
        {
            Debug.LogWarning("⚠️ MagicCubeSpawner non trouvé sur VR Manager");
        }
            
            Debug.Log("✓ Configuration VR terminée !");
    }

    void AssignTagsAndLinkTeleportation()
    {
        if (mazeGenerator == null)
        {
            Debug.LogError("❌ MazeGenerator non assigné !");
            return;
        }

        // Chercher dans TOUS les enfants du MazeGenerator
        Transform[] allChildren = mazeGenerator.GetComponentsInChildren<Transform>(true);
        
        Debug.Log($"🔍 Recherche dans {allChildren.Length} objets...");
        
        int floorsLinked = 0;
        int wallsTagged = 0;
        int doorsTagged = 0;
        
        foreach (Transform child in allChildren)
        {
            if (child == null) continue;
            
            string name = child.name.Replace("(Clone)", "").Trim();
            GameObject obj = child.gameObject;
            
            // FLOORS
            if (name.Contains("Cube_Floor") || name.Contains("Floor"))
            {
                // Assigner tag
                try { obj.tag = "Floor"; } catch { }
                
                // Ajouter TeleportationArea
                TeleportationArea area = obj.GetComponent<TeleportationArea>();
                if (area == null)
                {
                    area = obj.AddComponent<TeleportationArea>();
                }
                
                // Configurer
                area.teleportationProvider = teleportationProvider;
                area.matchOrientation = MatchOrientation.WorldSpaceUp;
                area.teleportTrigger = BaseTeleportationInteractable.TeleportTrigger.OnSelectExited;
                
                // Vérifier collider
                BoxCollider collider = obj.GetComponent<BoxCollider>();
                if (collider != null)
                {
                    collider.isTrigger = false;
                }
                
                floorsLinked++;
            }
            // WALLS
            else if (name.Contains("Cube_Wall") || name.Contains("Wall"))
            {
                try { obj.tag = "Wall"; wallsTagged++; } catch { }
            }
            // DOORS
            else if (name.Contains("Cube_Door") || name.Contains("Door"))
            {
                try { obj.tag = "Door"; doorsTagged++; } catch { }
            }
        }
        
        Debug.Log($"✅ {floorsLinked} floors configurés, {wallsTagged} walls, {doorsTagged} doors");
    }

    void PlacePlayerOnRandomFloor()
    {
        if (xrOrigin == null)
        {
            Debug.LogError("❌ XR Origin non assigné !");
            return;
        }

        // Chercher les floors taggés
        GameObject[] floors = GameObject.FindGameObjectsWithTag("Floor");
        
        if (floors.Length == 0)
        {
            Debug.LogWarning("⚠️ Aucun floor trouvé. Tentative de recherche manuelle...");
            
            // Recherche manuelle dans MazeGenerator si aucun tag trouvé
            if (mazeGenerator != null)
            {
                Transform[] children = mazeGenerator.GetComponentsInChildren<Transform>(true);
                foreach (Transform child in children)
                {
                    if (child.name.Contains("Cube_Floor") || child.name.Contains("Floor"))
                    {
                        PlacePlayerOn(child.gameObject);
                        return;
                    }
                }
            }
            
            Debug.LogError("❌ Impossible de trouver un floor !");
            return;
        }

        // Placer sur un floor aléatoire
        GameObject randomFloor = floors[Random.Range(0, floors.Length)];
        PlacePlayerOn(randomFloor);
    }
    
    void PlacePlayerOn(GameObject floor)
    {
        Renderer renderer = floor.GetComponent<Renderer>();
        Vector3 spawnPosition = floor.transform.position;
        
        if (renderer != null)
        {
            spawnPosition.y = renderer.bounds.max.y + spawnHeight;
        }
        else
        {
            spawnPosition.y += spawnHeight;
        }
        
        xrOrigin.transform.position = spawnPosition;
        
        Debug.Log($"✅ Joueur placé sur {floor.name} à {spawnPosition}");
    }

    public void PlacePlayerSafely()
    {
        GameObject[] floors = GameObject.FindGameObjectsWithTag("Floor");
        if (floors.Length == 0)
        {
            Debug.LogError("❌ Aucun floor trouvé pour placer le joueur !");
            return;
        }

        // FILTRER : garder les floors ayant AU MOINS 2 espaces libres autour
        List<GameObject> safeFloors = new List<GameObject>();

        foreach (var floor in floors)
        {
            bool safe = true;

            Collider[] hits = Physics.OverlapSphere(floor.transform.position, 0.6f);
            foreach (var hit in hits)
            {
                if (hit.CompareTag("Wall"))
                {
                    safe = false;
                    break;
                }
            }

            if (safe)
                safeFloors.Add(floor);
        }

        // Si aucun safe, utiliser n'importe lequel
        GameObject chosen = safeFloors.Count > 0
            ? safeFloors[Random.Range(0, safeFloors.Count)]
            : floors[Random.Range(0, floors.Length)];

        PlacePlayerOn(chosen);
    }

    public void PositionUIAtDoor()
    {
        var positioner = GetComponent<UIDoorPositioner>();
        if (positioner != null)
        {
            positioner.PositionUIAtDoor(xrOrigin.transform);
        }
    }


}