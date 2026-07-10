using UnityEngine;

public class Wall : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float descendSpeed = 1.0f;
    [SerializeField] private int maxLayers = 1;
    [SerializeField] private bool isDecoy = false;
    [SerializeField] private int crystalReward = 5;

    [Header("Visuals")]
    [SerializeField] private GameObject outerArmorVisual; // Active if maxLayers > 1
    [SerializeField] private SpriteRenderer wallRenderer;
    [SerializeField] private Color decoyColor = Color.red;
    [SerializeField] private Color normalColor = Color.blue;

    private int currentLayers;
    private WeakSpot weakSpot;
    private bool isDestroyed = false;

    public bool IsDecoy => isDecoy;

    private void Start()
    {
        currentLayers = maxLayers;
        weakSpot = GetComponentInChildren<WeakSpot>();

        if (isDecoy)
        {
            if (wallRenderer != null) wallRenderer.color = decoyColor;
            if (weakSpot != null) weakSpot.gameObject.SetActive(false); // Decoys don't have true weak spots
        }
        else
        {
            if (wallRenderer != null) wallRenderer.color = normalColor;
            UpdateVisuals();
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        // Descend wall
        float speed = descendSpeed * (TimeManager.Instance != null ? TimeManager.Instance.TimeScale : 1f);
        transform.Translate(Vector3.down * speed * Time.deltaTime);

        // Check if wall reached the bottom (crossed the rocket line)
        if (!isDestroyed && transform.position.y < -3.5f) // Adjust based on rocket start Y position
        {
            OnReachedBottom();
        }
    }

    public void Setup(float speed, int layers, bool decoy)
    {
        descendSpeed = speed;
        maxLayers = layers;
        currentLayers = layers;
        isDecoy = decoy;
    }

    public bool RegisterHit(float hitX, bool isFeverMode)
    {
        if (isDestroyed) return false;

        // Fever mode destroys the wall instantly regardless of layer count or decoy status
        if (isFeverMode)
        {
            BreakWall();
            return true;
        }

        if (isDecoy)
        {
            // Hitting a decoy is a failure
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoseLife();
            }
            return false;
        }

        if (weakSpot != null)
        {
            bool isPerfect = weakSpot.CheckIfPerfect(hitX);
            currentLayers--;

            if (currentLayers <= 0)
            {
                BreakWall();
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.RegisterHit(isPerfect);
                }
            }
            else
            {
                // Multi-layered wall: Damaged but not broken
                UpdateVisuals();
                // Play armor hit sound / effect
            }
            return true;
        }

        return false;
    }

    public bool HasWeakSpot() => weakSpot != null;

    public bool IsHitInWeakSpotRange(float hitX)
    {
        if (weakSpot == null) return false;
        Collider2D wsCollider = weakSpot.GetComponent<Collider2D>();
        if (wsCollider != null)
        {
            return hitX >= wsCollider.bounds.min.x && hitX <= wsCollider.bounds.max.x;
        }
        // Fallback if no collider is attached
        return Mathf.Abs(hitX - weakSpot.transform.position.x) < 0.5f; 
    }

    private void UpdateVisuals()
    {
        if (outerArmorVisual != null)
        {
            outerArmorVisual.SetActive(currentLayers > 1);
        }
    }

    private void BreakWall()
    {
        isDestroyed = true;
        
        // Spawn crystals
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddCrystal(crystalReward);
        }

        // Drop powerups (handled by PowerUpManager)
        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.TrySpawnPowerUp(transform.position);
        }

        // Register wall broken in spawner
        if (ObstacleSpawner.Instance != null)
        {
            ObstacleSpawner.Instance.OnWallBroken();
        }

        // Particle effects & Audio could go here
        
        Destroy(gameObject);
    }

    private void OnReachedBottom()
    {
        isDestroyed = true;
        
        // Firewalls reaching bottom deals damage (unless it's a decoy which just vanishes)
        if (!isDecoy && GameManager.Instance != null)
        {
            GameManager.Instance.LoseLife();
        }

        Destroy(gameObject);
    }
}
