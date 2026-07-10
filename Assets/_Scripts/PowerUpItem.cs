using UnityEngine;

public class PowerUpItem : MonoBehaviour
{
    public enum PowerUpType { Shield, Piercing, Spread }

    [Header("Settings")]
    [SerializeField] private PowerUpType type;
    [SerializeField] private float fallSpeed = 3f;
    [SerializeField] private SpriteRenderer spriteRenderer;
    
    [Header("Colors")]
    [SerializeField] private Color shieldColor = Color.cyan;
    [SerializeField] private Color piercingColor = Color.magenta;
    [SerializeField] private Color spreadColor = Color.yellow;

    private void Start()
    {
        // Set color based on type
        if (spriteRenderer != null)
        {
            switch (type)
            {
                case PowerUpType.Shield:
                    spriteRenderer.color = shieldColor;
                    break;
                case PowerUpType.Piercing:
                    spriteRenderer.color = piercingColor;
                    break;
                case PowerUpType.Spread:
                    spriteRenderer.color = spreadColor;
                    break;
            }
        }
    }

    private void Update()
    {
        float speed = fallSpeed * (TimeManager.Instance != null ? TimeManager.Instance.TimeScale : 1f);
        transform.Translate(Vector3.down * speed * Time.deltaTime);

        // Destroy if off-screen bottom
        if (transform.position.y < -5f)
        {
            Destroy(gameObject);
        }
    }

    public void Setup(PowerUpType powerUpType, float speed)
    {
        type = powerUpType;
        fallSpeed = speed;
    }

    public void Collect()
    {
        RocketController rocket = FindAnyObjectByType<RocketController>();
        if (rocket != null)
        {
            switch (type)
            {
                case PowerUpType.Shield:
                    rocket.SetShield(true);
                    break;
                case PowerUpType.Piercing:
                    rocket.SetPiercing(3); // Pierce up to 3 walls
                    break;
                case PowerUpType.Spread:
                    if (PowerUpManager.Instance != null)
                    {
                        PowerUpManager.Instance.ActivateSpreadShot();
                    }
                    break;
            }
        }

        // Particle effect & Sound could go here
        
        Destroy(gameObject);
    }
}
