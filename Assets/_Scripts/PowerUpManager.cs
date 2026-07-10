using UnityEngine;

public class PowerUpManager : MonoBehaviour
{
    public static PowerUpManager Instance { get; private set; }

    [Header("Prefabs")]
    [SerializeField] private GameObject powerUpPrefab; // Generic prefab or specific
    [SerializeField] private GameObject rocketPrefab; // Used to clone for spread shot

    [Header("Spawn Settings")]
    [Range(0f, 1f)] [SerializeField] private float spawnChance = 0.25f;
    [SerializeField] private float fallSpeed = 3f;

    private bool isSpreadShotQueued = false;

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
    public void ResetPowerUps()
    {
        isSpreadShotQueued = false;
    }
    public void TrySpawnPowerUp(Vector3 position)
    {
        if (Random.value <= spawnChance)
        {
            if (powerUpPrefab != null)
            {
                GameObject pObj = Instantiate(powerUpPrefab, position, Quaternion.identity);
                PowerUpItem pItem = pObj.GetComponent<PowerUpItem>();
                if (pItem != null)
                {
                    // Randomly pick a powerup type
                    PowerUpItem.PowerUpType randomType = (PowerUpItem.PowerUpType)Random.Range(0, 3);
                    pItem.Setup(randomType, fallSpeed);
                }
            }
        }
    }

    public void ActivateSpreadShot()
    {
        isSpreadShotQueued = true;
    }

    public void OnRocketLaunched(RocketController mainRocket)
    {
        if (!isSpreadShotQueued) return;
        isSpreadShotQueued = false;

        mainRocket.SetProtectedBySpread(true);

        // Spawn 2 helper rockets at angles
        if (rocketPrefab != null)
        {
            SpawnSubRocket(mainRocket.transform.position, -15f);
            SpawnSubRocket(mainRocket.transform.position, 15f);
        }
    }

    private void SpawnSubRocket(Vector3 position, float angle)
    {
        GameObject subObj = Instantiate(rocketPrefab, position, Quaternion.Euler(0f, 0f, angle));
        RocketController subRocket = subObj.GetComponent<RocketController>();
        if (subRocket != null)
        {
            subRocket.SetTemporary(true);

            // If main rocket is in fever mode, sub-rockets should be too
            RocketController mainRocket = FindAnyObjectByType<RocketController>();
            if (mainRocket != null && mainRocket.IsFeverMode())
            {
                subRocket.SetFeverMode(true);
            }
            
            // Also copy shield / piercing if desired, or keep them simple
        }
    }
}
