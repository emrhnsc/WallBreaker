using UnityEngine;

public class RocketController : MonoBehaviour
{
    public enum RocketState { Moving, Launching, Returning }

    [Header("Movement Settings")]
    [SerializeField] private float baseHorizontalSpeed = 5f;
    [SerializeField] private float launchSpeed = 15f;
    [SerializeField] private float returnSpeed = 20f;
    
    [Header("State")]
    public RocketState currentState = RocketState.Moving;
    
    private float currentHorizontalSpeed;
    private int moveDirection = 1; // 1 = Right, -1 = Left
    private Vector3 startPosition;
    private float screenOrthoWidth;
    
    private float targetYPosition;
    private bool hasShield = false;
    private bool isPiercing = false;
    private int pierceCountRemaining = 0;
    private bool hasPiercedFirstWall = false;
    private bool isProtectedBySpread = false;
    
    [Header("Fever mode states")]
    private bool isFeverMode = false;
    private Vector3 originalScale;
    
    [Header("Powerup helpers")]
    [SerializeField] private bool isTemporary = false;

    private void Awake()
    {
        originalScale = transform.localScale;
    }

    private void Start()
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.simulated = true;
            rb.useFullKinematicContacts = true;
            rb.gravityScale = 0f;
        }

        startPosition = transform.position;
        targetYPosition = startPosition.y;
        currentHorizontalSpeed = baseHorizontalSpeed;
        
        CalculateScreenBounds();
    }

    private void Update()
    {
        CalculateScreenBounds();

        switch (currentState)
        {
            case RocketState.Moving:
                HandleHorizontalMovement();
                break;
            case RocketState.Launching:
                HandleVerticalLaunch();
                break;
            case RocketState.Returning:
                HandleReturn();
                break;
        }
    }

    private void CalculateScreenBounds()
    {
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            // Calculate screen bounds based on Orthographic size and aspect ratio
            float orthoSize = mainCam.orthographicSize;
            float aspect = mainCam.aspect;
            
            // Adjust bounds slightly so the rocket doesn't go off-screen completely
            float spriteWidthOffset = 0.5f; 
            screenOrthoWidth = (orthoSize * aspect) - spriteWidthOffset;
        }
        else
        {
            screenOrthoWidth = 2.5f; // Fallback
        }
    }

    private void HandleHorizontalMovement()
    {
        if (GameManager.Instance.CurrentState != GameManager.GameState.GameOver)
        {
            // Move horizontally
            float speed = currentHorizontalSpeed * (TimeManager.Instance != null ? TimeManager.Instance.TimeScale : 1f);
            transform.Translate(Vector3.right * moveDirection * speed * Time.deltaTime); 
        }

        // Ping-pong boundary check
        if (transform.position.x >= screenOrthoWidth)
        {
            transform.position = new Vector3(screenOrthoWidth, transform.position.y, transform.position.z);
            moveDirection = -1;
        }
        else if (transform.position.x <= -screenOrthoWidth)
        {
            transform.position = new Vector3(-screenOrthoWidth, transform.position.y, transform.position.z);
            moveDirection = 1;
        }
    }

    private void HandleVerticalLaunch()
    {
        // Move vertically in the direction the rocket is facing (handles rotated spread shots!)
        float speed = launchSpeed * (isFeverMode ? 1.5f : 1f);
        transform.Translate(Vector3.up * speed * Time.deltaTime, Space.Self);

        // Max height boundary check (if it misses)
        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            float topBound = mainCam.orthographicSize + 1f;
            if (transform.position.y >= topBound)
            {
                OnMiss();
            }
        }
    }

    private void HandleReturn()
    {
        if (isTemporary)
        {
            Destroy(gameObject);
            return;
        }

        // Move back to starting Y position
        float step = returnSpeed * Time.deltaTime;
        Vector3 targetPos = new Vector3(transform.position.x, targetYPosition, transform.position.z);
        transform.position = Vector3.MoveTowards(transform.position, targetPos, step);

        if (Mathf.Abs(transform.position.y - targetYPosition) < 0.05f)
        {
            transform.position = targetPos;
            currentState = RocketState.Moving;

            SetProtectedBySpread(false);
            
            // Reset temporary powerup visual flags if not piercing anymore
            if (!isPiercing)
            {
                ResetPowerUps();
            }
        }
    }

    public void Launch()
    {
        if (currentState == RocketState.Moving)
        {
            currentState = RocketState.Launching;
            if (PowerUpManager.Instance != null)
            {
                PowerUpManager.Instance.OnRocketLaunched(this);
            }
        }
    }

    public void OnHitWeakSpot()
    {
        hasPiercedFirstWall = true;

        if (isPiercing && pierceCountRemaining > 1)
        {
            pierceCountRemaining--;
            // Keep launching to hit next wall
        }
        else
        {
            if (isTemporary)
            {
                Destroy(gameObject);
            }
            else
            {
                // Regular hit, return to bottom
                isPiercing = false;
                pierceCountRemaining = 0;
                currentState = RocketState.Returning;
            }
        }
    }

    public void OnHitWallHardPart()
    {
        if (isFeverMode)
        {
            // Fever mode pierces through anything
            return;
        }

        if (isProtectedBySpread)
        {
            // Protected by spread shot: just return safely
            ReturnToBottom();
            return;
        }

        if (hasShield)
        {
            // Shield protects the rocket and returns it
            hasShield = false;
            currentState = RocketState.Returning;
            
            if (UIManager.Instance != null)
                UIManager.Instance.UpdateShieldIndicator(false);
        }
        else
        {
            if (isTemporary)
            {
                Destroy(gameObject);
            }
            else
            {
                // Explode / Lose life
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.LoseLife();
                }
                ResetRocket();
            }
        }
    }

    public void OnMiss()
    {
        if (!isTemporary && !isProtectedBySpread && GameManager.Instance != null && !isFeverMode)
        {
            GameManager.Instance.LoseLife();
        }

        if (isTemporary)
        {
            Destroy(gameObject);
        }
        else
        {
            ResetRocket();
        }
    }

    public void SetTemporary(bool temp)
    {
        isTemporary = temp;
        // Temporary rockets don't ping-pong, they launch immediately
        if (temp)
        {
            currentState = RocketState.Launching;
        }
    }


    public void ResetRocket()
    {
        currentState = RocketState.Returning;
        isPiercing = false;
        pierceCountRemaining = 0;
        hasPiercedFirstWall = false;
        isProtectedBySpread = false;
        SetShield(false);
    }

    public void ReturnToBottom()
    {
        currentState = RocketState.Returning;
    }

    private void ResetPowerUps()
    {
        // Keep shield visual indicator sync, etc.
    }

    // Power-Up triggers
    public void SetShield(bool active)
    {
        hasShield = active;
        if (UIManager.Instance != null)
            UIManager.Instance.UpdateShieldIndicator(active);
    }

    public void SetPiercing(int count)
    {
        isPiercing = true;
        pierceCountRemaining = count;
        hasPiercedFirstWall = false;
    }

    // Upgrades
    public void UpdateSpeed(float speedUpgradeValue)
    {
        currentHorizontalSpeed = baseHorizontalSpeed + speedUpgradeValue;
    }

    // Fever mode logic
    public void SetFeverMode(bool active)
    {
        isFeverMode = active;
        if (active)
        {
            transform.localScale = originalScale * 1.5f;
            // Visual feedback (change color/particles) handled by visual components
        }
        else
        {
            transform.localScale = originalScale;
        }
    }

    public bool IsFeverMode() => isFeverMode;
    public bool HasShield() => hasShield;
    public bool IsPiercing() => isPiercing;
    public bool HasPiercedFirstWall() => hasPiercedFirstWall;
    public void SetProtectedBySpread(bool value)
    {
        isProtectedBySpread = value;
    }
}
