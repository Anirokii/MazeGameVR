using UnityEngine;

public class KeyCube : MonoBehaviour
{
    [Header("Materials")]
    public Material newWallMaterial;   // le matériel que va prendre le mur

    private void OnCollisionEnter(Collision collision)
    {
        // Check if the object hit is a wall
        if (collision.gameObject.CompareTag("Wall"))
        {
            Renderer r = collision.gameObject.GetComponent<Renderer>();
            if (r != null && newWallMaterial != null)
            {
                r.material = newWallMaterial;
            }

            // destroy the key cube after use
            Destroy(this.gameObject);
        }
    }
}
