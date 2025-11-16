using UnityEngine;
using Unity.XR.CoreUtils;

[RequireComponent(typeof(CharacterController))]
public class DynamicCharacterController : MonoBehaviour
{
    public XROrigin xrOrigin;
    private CharacterController character;

    void Awake()
    {
        character = GetComponent<CharacterController>();
    }

    void Update()
    {
        if (xrOrigin == null) return;

        // 1. Récupère la hauteur réelle de la caméra
        float height = xrOrigin.CameraInOriginSpaceHeight;
        character.height = height;

        // 2. Positionne le centre de la capsule
        Vector3 center = xrOrigin.CameraInOriginSpacePos;
        center.y = height / 2f;
        character.center = center;
    }
}
