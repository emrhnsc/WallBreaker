using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Panels")]
    [SerializeField] private GameObject gamePanel;
    [SerializeField] private GameObject gameOverPanel;

    [Header("Gameplay UI")]
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private Slider slowMoBar; // Focus time
    [SerializeField] private Image slowMoFill;
    [SerializeField] private Slider comboBar; // Combo visual
    [SerializeField] private Image shieldIndicator;
    [SerializeField] private Transform livesContainer;
    [SerializeField] private GameObject lifeIconPrefab;
    [SerializeField] private TextMeshProUGUI crystalText; // Crystal balance

    [Header("Game Over UI")]
    [SerializeField] private TextMeshProUGUI finalScoreText;

    [Header("Color Settings")]
    [SerializeField] private Color normalSlowMoColor = Color.cyan;
    [SerializeField] private Color cooldownSlowMoColor = Color.red;

    private List<GameObject> spawnedLifeIcons = new List<GameObject>();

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

    private void Start()
    {
        // Subscribe to GameManager events
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged += HandleStateChanged;
            GameManager.Instance.OnScoreChanged += HandleScoreChanged;
            GameManager.Instance.OnLivesChanged += HandleLivesChanged;
            GameManager.Instance.OnComboChanged += HandleComboChanged;
            GameManager.Instance.OnFeverModeChanged += HandleFeverModeChanged;

            // Initialize UI with current GameManager state directly to prevent race conditions
            HandleStateChanged();
            HandleScoreChanged(GameManager.Instance.Score);
            HandleLivesChanged(GameManager.Instance.CurrentLives);
            HandleComboChanged(GameManager.Instance.ComboCount);
            HandleFeverModeChanged(GameManager.Instance.IsFeverActive);
        }

        // Subscribe to CrystalManager events
        if (CrystalManager.Instance != null)
        {
            CrystalManager.Instance.OnCrystalsChanged += UpdateCrystalUI;
        }

        UpdateCrystalUI();
        UpdateShieldIndicator(false);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
            GameManager.Instance.OnScoreChanged -= HandleScoreChanged;
            GameManager.Instance.OnLivesChanged -= HandleLivesChanged;
            GameManager.Instance.OnComboChanged -= HandleComboChanged;
            GameManager.Instance.OnFeverModeChanged -= HandleFeverModeChanged;
        }

        if (CrystalManager.Instance != null)
        {
            CrystalManager.Instance.OnCrystalsChanged -= UpdateCrystalUI;
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameManager.GameState.Playing)
        {
            // Update Level text
            if (ObstacleSpawner.Instance != null && levelText != null)
            {
                levelText.text = "LEVEL: " + ObstacleSpawner.Instance.GetCurrentLevel();
            }

            // Update Slow-Mo Slider
            if (TimeManager.Instance != null && slowMoBar != null)
            {
                if (TimeManager.Instance.IsFocusActive)
                {
                    slowMoBar.value = TimeManager.Instance.FocusProgress;
                    if (slowMoFill != null) slowMoFill.color = normalSlowMoColor;
                }
                else
                {
                    // If cooldown is active, slider shows cooldown progress
                    slowMoBar.value = TimeManager.Instance.CooldownProgress;
                    if (slowMoFill != null)
                    {
                        slowMoFill.color = TimeManager.Instance.CooldownProgress < 1f ? cooldownSlowMoColor : normalSlowMoColor;
                    }
                }
            }
        }
    }

    private void HandleStateChanged()
    {
        if (GameManager.Instance == null) return;

        gamePanel.SetActive(false);
        gameOverPanel.SetActive(false);

        switch (GameManager.Instance.CurrentState)
        {
            case GameManager.GameState.Playing:
                gamePanel.SetActive(true);
                if (ObstacleSpawner.Instance != null) ObstacleSpawner.Instance.ResetSpawner();
                break;
            case GameManager.GameState.GameOver:
                gameOverPanel.SetActive(true);
                if (finalScoreText != null) finalScoreText.text = scoreText.text;
                break;
        }
    }

    private void HandleScoreChanged(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = "SCORE: " + score;
        }
    }

    private void HandleLivesChanged(int lives)
    {
        if (livesContainer == null || lifeIconPrefab == null) return;

        // Clear existing icons
        foreach (var icon in spawnedLifeIcons)
        {
            Destroy(icon);
        }
        spawnedLifeIcons.Clear();

        // Spawn new ones
        for (int i = 0; i < lives; i++)
        {
            GameObject newIcon = Instantiate(lifeIconPrefab, livesContainer);
            spawnedLifeIcons.Add(newIcon);
        }
    }

    private void HandleComboChanged(int combo)
    {
        if (comboBar != null)
        {
            comboBar.value = (float)combo / 3f;
        }
    }

    private void HandleFeverModeChanged(bool isFever)
    {
        if (isFever)
        {
            if (comboBar != null) comboBar.value = 1f;
        }
    }

    public void UpdateShieldIndicator(bool active)
    {
        if (shieldIndicator != null)
        {
            shieldIndicator.gameObject.SetActive(active);
        }
    }

    public void UpdateCrystalUI()
    {
        if (CrystalManager.Instance == null) return;

        int crystals = CrystalManager.Instance.GetCrystals();
        if (crystalText != null) crystalText.text = crystals.ToString();
    }

    // Button action called by UI Restart button
    public void OnRestartButtonPressed()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartGame();
        }
    }
}
