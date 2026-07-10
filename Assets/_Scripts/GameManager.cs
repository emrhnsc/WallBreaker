using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GameState { Playing, GameOver, Victory }

    [Header("References")]
    [SerializeField] private RocketController rocket;
    [SerializeField] private GameObject rocketPrefab;
    
    [Header("Gameplay Settings")]
    [SerializeField] private int baseMaxLives = 3;
    [SerializeField] private float feverDuration = 5.0f;

    // State Variables
    public GameState CurrentState { get; private set; } = GameState.Playing;
    private int currentLives;
    private int score;
    private int comboCount;
    
    private float feverTimeRemaining = 0f;
    private bool isFeverActive = false;
    private int maxLives;

    // Properties for UI Initialization
    public int Score => score;
    public int CurrentLives => currentLives;
    public int ComboCount => comboCount;
    public bool IsFeverActive => isFeverActive;
    public RocketController MainRocket => rocket;

    // Events
    public event Action OnStateChanged;
    public event Action<int> OnScoreChanged;
    public event Action<int> OnLivesChanged;
    public event Action<int> OnComboChanged;
    public event Action<bool> OnFeverModeChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            maxLives = baseMaxLives;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Bind inputs
        if (InputManager.Instance != null)
        {
            InputManager.Instance.OnPressStarted += HandlePressStarted;
            InputManager.Instance.OnPressReleased += HandlePressReleased;
        }

        // Check if the assigned rocket is a prefab asset rather than a scene instance
        if (rocket != null && !rocket.gameObject.scene.IsValid())
        {
            if (rocketPrefab == null)
            {
                rocketPrefab = rocket.gameObject;
            }
            rocket = null; // Clear so it falls back to spawning it
        }

        // Spawn rocket if not assigned in Inspector
        if (rocket == null)
        {
            if (rocketPrefab != null)
            {
                GameObject rObj = Instantiate(rocketPrefab, new Vector3(0f, -4f, 0f), Quaternion.identity);
                rObj.name = "Rocket"; // Strip "(Clone)" for easier references
                rocket = rObj.GetComponent<RocketController>();
                if (rocket == null)
                {
                    Debug.LogError("GameManager: Spawn edilen 'rocketPrefab' nesnesinde RocketController bileşeni bulunamadı!");
                }
                else
                {
                    Debug.Log("GameManager: Roket başarıyla spawn edildi.");
                }
            }
            else
            {
                Debug.LogWarning("GameManager: Sahneye yerleştirilmiş bir Rocket atanmadı ve RocketPrefab boş! Lütfen Inspector penceresinden en az birini atayın.");
            }
        }
        else
        {
            Debug.Log("GameManager: Sahnede önceden yerleştirilen Roket kullanılıyor.");
        }
        
        LoadUpgrades();
        StartGame();
    }

    private void OnDestroy()
    {
        if (InputManager.Instance != null)
        {
            InputManager.Instance.OnPressStarted -= HandlePressStarted;
            InputManager.Instance.OnPressReleased -= HandlePressReleased;
        }
    }

    private void Update()
    {
        if (isFeverActive)
        {
            feverTimeRemaining -= Time.deltaTime;
            if (feverTimeRemaining <= 0)
            {
                DeactivateFeverMode();
            }
        }
    }

    public void StartGame()
    {
        CurrentState = GameState.Playing;
        score = 0;
        comboCount = 0;
        currentLives = maxLives;
        isFeverActive = false;
        feverTimeRemaining = 0f;

        if (rocket != null)
        {
            rocket.ResetRocket();
            rocket.SetFeverMode(false);
            rocket.transform.position = new Vector3(0f, rocket.transform.position.y, rocket.transform.position.z);
        }

        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.ResetPowerUps();
        }

        if (InputManager.Instance != null) InputManager.Instance.SetInputsEnabled(true);
        
        OnStateChanged?.Invoke();
        OnScoreChanged?.Invoke(score);
        OnLivesChanged?.Invoke(currentLives);
        OnComboChanged?.Invoke(comboCount);
        OnFeverModeChanged?.Invoke(false);
    }

    private void HandlePressStarted()
    {
        if (CurrentState != GameState.Playing) return;
        if (rocket != null && rocket.currentState == RocketController.RocketState.Moving)
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.StartFocus();
            }
        }
    }

    private void HandlePressReleased()
    {
        if (CurrentState != GameState.Playing) return;
        if (rocket != null && rocket.currentState == RocketController.RocketState.Moving)
        {
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.StopFocus();
            }
            rocket.Launch();
        }
    }

    public void AddScore(int amount)
    {
        if (CurrentState != GameState.Playing) return;
        score += amount;
        OnScoreChanged?.Invoke(score);
    }

    public void AddCrystal(int amount)
    {
        if (CrystalManager.Instance != null)
        {
            CrystalManager.Instance.AddCrystals(amount);
        }
    }

    public void LoseLife()
    {
        if (CurrentState != GameState.Playing) return;
        if (isFeverActive) return; // Immune during fever mode

        currentLives--;
        comboCount = 0; // Break combo on failure
        OnComboChanged?.Invoke(comboCount);
        OnLivesChanged?.Invoke(currentLives);

        if (currentLives <= 0)
        {
            GameOver();
        }
    }

    public void RegisterHit(bool isPerfect)
    {
        if (CurrentState != GameState.Playing) return;

        if (isPerfect)
        {
            AddScore(15);
            comboCount++;
            OnComboChanged?.Invoke(comboCount);

            if (comboCount >= 3 && !isFeverActive)
            {
                ActivateFeverMode();
            }
        }
        else
        {
            AddScore(5);
            comboCount = 0; // Reset combo if hit is normal (non-perfect)
            OnComboChanged?.Invoke(comboCount);
        }
    }

    private void ActivateFeverMode()
    {
        isFeverActive = true;
        feverTimeRemaining = feverDuration;
        if (rocket != null)
        {
            rocket.SetFeverMode(true);
        }
        OnFeverModeChanged?.Invoke(true);
    }

    private void DeactivateFeverMode()
    {
        isFeverActive = false;
        comboCount = 0;
        if (rocket != null)
        {
            rocket.SetFeverMode(false);
            rocket.ResetRocket();
        }
        OnFeverModeChanged?.Invoke(false);
        OnComboChanged?.Invoke(comboCount);
    }

    private void GameOver()
    {
        CurrentState = GameState.GameOver;
        if (InputManager.Instance != null) InputManager.Instance.SetInputsEnabled(false);
        if (TimeManager.Instance != null) TimeManager.Instance.StopFocus(forceCooldown: false);
        OnStateChanged?.Invoke();
    }

    public void LoadUpgrades()
    {
        if (CrystalManager.Instance != null)
        {
            maxLives = baseMaxLives + CrystalManager.Instance.GetBatteryUpgradeLevel();
            if (rocket != null)
            {
                rocket.UpdateSpeed(CrystalManager.Instance.GetAgilityUpgradeValue());
            }
            if (TimeManager.Instance != null)
            {
                TimeManager.Instance.SetFocusDurationUpgrade(CrystalManager.Instance.GetFocusDurationUpgradeValue());
            }
        }
    }
}
