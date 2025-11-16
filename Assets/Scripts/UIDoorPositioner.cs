using UnityEngine;

/// <summary>
/// Positionne automatiquement l'UI au-dessus de la porte après génération
/// Attacher sur "VR Manager" ou un objet de gestion
/// </summary>
public class UIDoorPositioner : MonoBehaviour
{
    [Header("Références")]
    public GameObject doorUICanvas;
    public GameObject mazeGenerator;
    
    [Header("Configuration")]
    public float heightAboveDoor = 1.5f;
    public float distanceFromDoor = 0.5f;

    /*public void PositionUIAtDoor()
    {
        if (doorUICanvas == null || mazeGenerator == null)
        {
            Debug.LogError("❌ Références manquantes !");
            return;
        }
        
        // Chercher le Cube_Door dans le labyrinthe
        Transform[] children = mazeGenerator.GetComponentsInChildren<Transform>(true);
        
        foreach (Transform child in children)
        {
            if (child.name.Contains("Cube_Door") || child.name.Contains("Door"))
            {
                // Trouver la porte !
                Vector3 doorPosition = child.position;
                
                // Positionner l'UI au-dessus
                Vector3 uiPosition = doorPosition;
                uiPosition.y += heightAboveDoor;
                
                // Légèrement en avant de la porte (vers l'intérieur du labyrinthe)
                uiPosition += child.forward * distanceFromDoor;
                Debug.Log("Canvas placé à : " + uiPosition);
                //doorUICanvas.SetActive(true);
                
                doorUICanvas.transform.position = uiPosition;
                
                // Orienter vers l'intérieur
                doorUICanvas.transform.rotation = Quaternion.LookRotation(-child.forward);
                
                Debug.Log($"✓ UI positionnée à la porte : {uiPosition}");
                return;
            }
        }
        
        Debug.LogWarning("⚠️ Aucune porte trouvée !");
    }*/
    public void PositionUIAtDoor(Transform player)
    {
        if (doorUICanvas == null || mazeGenerator == null || player == null)
        {
            Debug.LogError("❌ Références manquantes !");
            return;
        }

        Transform closestDoor = null;
        float closestDistance = Mathf.Infinity;

        Transform[] children = mazeGenerator.GetComponentsInChildren<Transform>(true);

        foreach (Transform child in children)
        {
            if (child.name.Contains("Door"))
            {
                float dist = Vector3.Distance(player.position, child.position);

                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    closestDoor = child;
                }
            }
        }

        if (closestDoor == null)
        {
            Debug.LogWarning("⚠️ Aucune porte trouvée !");
            return;
        }

        // Positionnement UI
        Vector3 uiPos = closestDoor.position
            + Vector3.up * heightAboveDoor
            + closestDoor.forward * distanceFromDoor;

        doorUICanvas.transform.position = uiPos;
        doorUICanvas.transform.rotation = Quaternion.LookRotation(-closestDoor.forward);

        Debug.Log($"📌 UI placé sur la porte la plus proche : {closestDoor.name}");
    }

}