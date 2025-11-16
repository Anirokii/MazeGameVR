using UnityEngine;

public class KeyCubeReplacePrefab : MonoBehaviour
{
    [Header("Prefab à instancier à la place du mur")]
    public GameObject replacementPrefab;   // Par exemple : Cube_Door

    [Header("Paramètres")]
    public bool destroyAfterUse = true;   // Détruire le cube après utilisation

    private void OnCollisionEnter(Collision collision)
    {
        // Vérifier si le cube touche un mur
        if (collision.gameObject.CompareTag("Wall"))
        {
            GameObject oldWall = collision.gameObject;

            // Récupérer la position et rotation du mur
            Vector3 pos = oldWall.transform.position;
            Quaternion rot = oldWall.transform.rotation;
            Transform parent = oldWall.transform.parent;  // Important pour rester dans le labyrinthe

            // Détruire l'ancien mur
            Destroy(oldWall);

            // Instancier le nouveau prefab à la place
            if (replacementPrefab != null)
            {
                GameObject newObj = Instantiate(replacementPrefab, pos, rot);

                // Replacer dans la hiérarchie pour rester propre
                if (parent != null)
                    newObj.transform.SetParent(parent);
                
                // 🔥 APPEL POUR REPLACER L'UI
                var vrSetup = FindObjectOfType<VRMazeSetup>();
                if (vrSetup != null)
                    vrSetup.PositionUIAtDoor();

                Debug.Log("✔ Le mur a été remplacé par un nouveau prefab !");
            }
            else
            {
                Debug.LogError("❌ Aucun prefab assigné dans replacementPrefab !");
            }
            

            // Détruire le cube de clé si demandé
            if (destroyAfterUse)
                Destroy(this.gameObject);
        }
    }
}
