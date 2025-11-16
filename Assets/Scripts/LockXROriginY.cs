using UnityEngine;

public class LockXROriginY : MonoBehaviour
{
    public float fixedY = 0f;

    void LateUpdate()
    {
        Vector3 p = transform.position;
        p.y = fixedY;
        transform.position = p;
    }
}
