using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

/// <summary>
/// Cube magique qui change de position et peut créer une porte
/// Attacher sur "MagicDoorCube"
/// </summary>
public class MagicDoorCube : MonoBehaviour
{
    [Header("Références")]
    public GameObject mazeGenerator;
    public GameObject doorPrefab; // Prefab de porte à créer
    
    [Header("Configuration Téléportation")]
    public float teleportInterval = 20f; // Secondes entre chaque téléportation
    public float minHeightAboveFloor = 0.5f;
    public float maxHeightAboveFloor = 1.5f;
    
    [Header("Configuration Porte")]
    public float throwForceThreshold = 2f; // Vitesse minimum pour créer une porte
    public float maxDistanceToWall = 1f; // Distance max du mur pour créer la porte
    
    [Header("Effets visuels")]
    public bool rotateWhenFloating = true;
    public float rotationSpeed = 50f;
    public Color glowColor = Color.yellow;
    
    private XRGrabInteractable grabInteractable;
    private Rigidbody rb;
    private bool isGrabbed = false;
    private float teleportTimer = 0f;
    private Vector3 currentTargetPosition;
    private Material cubeMaterial;
    private bool doorCreated = false;

    void Start()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        
        // Récupérer le material pour les effets
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            cubeMaterial = renderer.material;
            cubeMaterial.EnableKeyword("_EMISSION");
            cubeMaterial.SetColor("_EmissionColor", glowColor * 2f);
        }
        
        // S'abonner aux événements de grab
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener(OnGrabbed);
            grabInteractable.selectExited.AddListener(OnReleased);
        }
        
        // Téléporter au démarrage
        TeleportToRandomFloor();
        
        Debug.Log("✨ Magic Door Cube spawné !");
    }

    void Update()
    {
        // Ne se téléporte pas si grabé ou si porte déjà créée
        if (isGrabbed || doorCreated)
        {
            return;
        }
        
        // Rotation visuelle
        if (rotateWhenFloating)
        {
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
        }
        
        // Timer de téléportation
        teleportTimer += Time.deltaTime;
        
        if (teleportTimer >= teleportInterval)
        {
            TeleportToRandomFloor();
            teleportTimer = 0f;
        }
        
        // Effet de glow pulsant
        if (cubeMaterial != null)
        {
            float pulse = Mathf.PingPong(Time.time * 2f, 1f);
            cubeMaterial.SetColor("_EmissionColor", glowColor * (1f + pulse));
        }
    }

    void TeleportToRandomFloor()
    {
        if (mazeGenerator == null)
        {
            Debug.LogWarning("⚠️ MazeGenerator non assigné !");
            return;
        }
        
        // Chercher tous les floors
        GameObject[] floors = GameObject.FindGameObjectsWithTag("Floor");
        
        if (floors.Length == 0)
        {
            Debug.LogWarning("⚠️ Aucun floor trouvé !");
            return;
        }
        
        // Choisir un floor aléatoire
        GameObject randomFloor = floors[Random.Range(0, floors.Length)];
        
        // Calculer la position au-dessus du floor
        Vector3 floorPosition = randomFloor.transform.position;
        Renderer floorRenderer = randomFloor.GetComponent<Renderer>();
        
        if (floorRenderer != null)
        {
            floorPosition.y = floorRenderer.bounds.max.y + Random.Range(minHeightAboveFloor, maxHeightAboveFloor);
        }
        else
        {
            floorPosition.y += Random.Range(minHeightAboveFloor, maxHeightAboveFloor);
        }
        
        // Téléporter
        transform.position = floorPosition;
        
        // Reset la vélocité
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        
        Debug.Log($"✨ Cube téléporté à {floorPosition}");
    }

    void OnGrabbed(SelectEnterEventArgs args)
    {
        isGrabbed = true;
        teleportTimer = 0f; // Reset le timer
        
        Debug.Log("✋ Cube grabé ! Timer arrêté.");
    }

    void OnReleased(SelectExitEventArgs args)
    {
        isGrabbed = false;
        
        // Vérifier si le cube a été jeté avec assez de force
        if (rb != null && rb.velocity.magnitude >= throwForceThreshold)
        {
            Debug.Log($"🚀 Cube jeté avec force : {rb.velocity.magnitude:F2}");
            
            // Attendre un peu pour détecter la collision avec un mur
            StartCoroutine(CheckForWallCollision());
        }
        else
        {
            Debug.Log("Cube lâché doucement, timer reprend.");
        }
    }

    System.Collections.IEnumerator CheckForWallCollision()
    {
        // Attendre que le cube touche quelque chose
        yield return new WaitForSeconds(0.5f);
        
        // Faire un raycast dans toutes les directions pour trouver un mur proche
        Vector3[] directions = new Vector3[]
        {
            Vector3.forward, Vector3.back, Vector3.left, Vector3.right
        };
        
        RaycastHit closestWallHit = new RaycastHit();
        float closestDistance = float.MaxValue;
        bool wallFound = false;
        
        foreach (Vector3 direction in directions)
        {
            RaycastHit hit;
            if (Physics.Raycast(transform.position, direction, out hit, maxDistanceToWall))
            {
                // Vérifier si c'est un mur
                if (hit.collider.CompareTag("Wall"))
                {
                    if (hit.distance < closestDistance)
                    {
                        closestDistance = hit.distance;
                        closestWallHit = hit;
                        wallFound = true;
                    }
                }
            }
        }
        
        if (wallFound)
        {
            Debug.Log($"🎯 Mur trouvé à {closestDistance:F2}m !");
            CreateDoorAtWall(closestWallHit);
        }
        else
        {
            Debug.Log("❌ Aucun mur trouvé à proximité.");
        }
    }

    void CreateDoorAtWall(RaycastHit wallHit)
    {
        if (doorCreated)
        {
            Debug.LogWarning("⚠️ Une porte a déjà été créée !");
            return;
        }
        
        // Position de la porte (sur le mur)
        Vector3 doorPosition = wallHit.point;
        
        // Orientation de la porte (perpendiculaire au mur)
        Quaternion doorRotation = Quaternion.LookRotation(wallHit.normal);
        
        // Remplacer le mur par une porte
        GameObject wall = wallHit.collider.gameObject;
        
        if (doorPrefab != null)
        {
            // Créer la porte
            GameObject door = Instantiate(doorPrefab, wall.transform.position, wall.transform.rotation);
            door.name = "SecondDoor";
            
            Debug.Log($"🚪 PORTE CRÉÉE à {door.transform.position} !");
        }
        else
        {
            // Transformer le mur en porte (changer tag et material)
            wall.tag = "Door";
            
            // Changer la couleur
            Renderer wallRenderer = wall.GetComponent<Renderer>();
            if (wallRenderer != null)
            {
                wallRenderer.material.color = Color.green;
            }
            
            Debug.Log($"🚪 MUR TRANSFORMÉ EN PORTE !");
        }
        
        // Marquer la porte comme créée
        doorCreated = true;
        
        // Détruire le cube magique (ou le désactiver)
        StartCoroutine(DestroyWithEffect());
    }

    System.Collections.IEnumerator DestroyWithEffect()
    {
        // Effet de disparition
        float duration = 1f;
        float elapsed = 0f;
        Vector3 startScale = transform.localScale;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // Rétrécir
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            
            // Rotation rapide
            transform.Rotate(Vector3.up, 500f * Time.deltaTime);
            
            yield return null;
        }
        
        Debug.Log("✨ Cube disparu !");
        Destroy(gameObject);
    }

    void OnCollisionEnter(Collision collision)
    {
        // Debug pour voir avec quoi le cube entre en collision
        Debug.Log($"💥 Collision avec : {collision.gameObject.name} (Tag: {collision.gameObject.tag})");
    }
}