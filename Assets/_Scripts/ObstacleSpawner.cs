using UnityEngine;

public class ObstacleSpawner : MonoBehaviour
{
    public static ObstacleSpawner Instance { get; private set; }

    [Header("Prefabs")]
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private GameObject decoyPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private float baseSpawnInterval = 4.0f;
    [SerializeField] private float spawnY = 6.0f;
    
    [Header("Difficulty Curves")]
    [SerializeField] private float minSpawnInterval = 2.0f;
    [SerializeField] private float speedIncreasePerLevel = 0.2f;
    [SerializeField] private float baseWallSpeed = 1.0f;

    private float currentSpawnInterval;
    private float spawnTimer;
    private int currentLevel = 1;
    private int wallsDestroyedThisLevel = 0;
    private const int WALLS_TO_LEVEL_UP = 10;

    private float screenOrthoWidth;
    private float screenOrthoHeight;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void CalculateCameraBounds()
    {
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            screenOrthoHeight = mainCam.orthographicSize;
            screenOrthoWidth = screenOrthoHeight * mainCam.aspect;
            spawnY = screenOrthoHeight + 1.0f; // Spawn exactly 1 unit above top edge
        }
        else
        {
            screenOrthoHeight = 5f;
            screenOrthoWidth = 2.3f;
            spawnY = 6.0f;
        }
    }

    private void Start()
    {
        CalculateCameraBounds();
        ResetSpawner();
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        // Tick spawn timer
        float timeScale = TimeManager.Instance != null ? TimeManager.Instance.TimeScale : 1f;
        spawnTimer -= Time.deltaTime * timeScale;

        if (spawnTimer <= 0f)
        {
            SpawnObstacle();
            spawnTimer = currentSpawnInterval;
        }
    }

    public void ResetSpawner()
    {
        currentLevel = 1;
        wallsDestroyedThisLevel = 0;
        currentSpawnInterval = baseSpawnInterval;
        spawnTimer = 1f; // Spawn the first obstacle quickly

        // Clear all active walls in the scene
        Wall[] activeWalls = FindObjectsByType<Wall>();
        foreach (Wall wall in activeWalls)
        {
            Destroy(wall.gameObject);
        }

        // Clear all active falling powerups in the scene
        PowerUpItem[] activePowerUps = FindObjectsByType<PowerUpItem>();
        foreach (PowerUpItem powerUp in activePowerUps)
        {
            Destroy(powerUp.gameObject);
        }

        // Clear all cloned sub-rockets (e.g. from spread shot) in the scene
        RocketController[] activeRockets = FindObjectsByType<RocketController>();
        foreach (RocketController r in activeRockets)
        {
            if (GameManager.Instance != null && r != GameManager.Instance.MainRocket)
            {
                Destroy(r.gameObject);
            }
        }
    }

    private void SpawnObstacle()
    {
        if (wallPrefab == null) return;

        CalculateCameraBounds();

        // Calculate difficulty parameters based on current level
        float speed = baseWallSpeed + (currentLevel - 1) * speedIncreasePerLevel;
        
        // Adjust spawn interval based on level
        currentSpawnInterval = Mathf.Max(minSpawnInterval, baseSpawnInterval - (currentLevel - 1) * 0.15f);

        // Decide wall type
        // 1. Decoy chance
        float decoyChance = Mathf.Min(0.3f, 0.05f * (currentLevel - 1));
        bool isDecoy = Random.value < decoyChance;

        GameObject spawnedObj;
        if (isDecoy && decoyPrefab != null)
        {
            spawnedObj = Instantiate(decoyPrefab, new Vector3(0f, spawnY, 0f), Quaternion.identity);
        }
        else
        {
            spawnedObj = Instantiate(wallPrefab, new Vector3(0f, spawnY, 0f), Quaternion.identity);
        }

        Wall wall = spawnedObj.GetComponent<Wall>();
        if (wall != null && !isDecoy)
        {
            // 2. Layer count (Multi-layered wall)
            int layers = 1;
            if (currentLevel >= 3)
            {
                float multiLayerChance = Mathf.Min(0.4f, 0.1f * (currentLevel - 2));
                if (Random.value < multiLayerChance)
                {
                    layers = Random.value < 0.2f && currentLevel >= 6 ? 3 : 2;
                }
            }

            wall.Setup(speed, layers, false);

            // 3. Moving Weak Spot
            WeakSpot weakSpot = spawnedObj.GetComponentInChildren<WeakSpot>();
            if (weakSpot != null)
            {
                bool isMoving = false;
                float moveSpeed = 0f;
                float moveRange = 0f;

                // Clamp weak spot offset and movement range based on screen width
                float maxWSLimit = screenOrthoWidth - 0.6f; // Safe margin so it doesn't go off-screen
                
                // Randomize starting X position of weak spot slightly
                float randomOffset = Random.Range(-maxWSLimit * 0.4f, maxWSLimit * 0.4f);

                if (currentLevel >= 2)
                {
                    float movingChance = Mathf.Min(0.5f, 0.15f * (currentLevel - 1));
                    if (Random.value < movingChance)
                    {
                        isMoving = true;
                        moveSpeed = Random.Range(1f, 1.5f + (currentLevel * 0.1f));
                        float maxRangeAllowed = maxWSLimit - Mathf.Abs(randomOffset);
                        moveRange = Random.Range(0.3f, Mathf.Max(0.3f, maxRangeAllowed));
                    }
                }
                
                weakSpot.transform.localPosition = new Vector3(randomOffset, weakSpot.transform.localPosition.y, weakSpot.transform.localPosition.z);
                weakSpot.Setup(isMoving, moveSpeed, moveRange);
            }
        }
        else if (wall != null && isDecoy)
        {
            wall.Setup(speed, 1, true);
        }
    }

    public void OnWallBroken()
    {
        wallsDestroyedThisLevel++;
        if (wallsDestroyedThisLevel >= WALLS_TO_LEVEL_UP)
        {
            LevelUp();
        }
    }

    private void LevelUp()
    {
        currentLevel++;
        wallsDestroyedThisLevel = 0;
        
        // Show Level Up text in UI or play sound
    }

    public int GetCurrentLevel() => currentLevel;
}
