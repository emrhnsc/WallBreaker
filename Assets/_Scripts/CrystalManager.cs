using System;
using UnityEngine;

public class CrystalManager : MonoBehaviour
{
    public static CrystalManager Instance { get; private set; }

    [Header("Upgrade Values")]
    [SerializeField] private float agilityUpgradeMultiplier = 1.0f; // Speed added per level
    [SerializeField] private int batteryUpgradeBonus = 1; // Extra lives per level
    [SerializeField] private float focusDurationUpgradeBonus = 0.25f; // Extra focus time per level

    [Header("Max Levels")]
    [SerializeField] private int maxAgilityLevel = 5;
    [SerializeField] private int maxBatteryLevel = 2; // +2 battery max (total 5 lives)
    [SerializeField] private int maxFocusLevel = 5;

    // Keys
    private const string CRYSTALS_KEY = "Player_Crystals";
    private const string AGILITY_KEY = "Upgrade_Agility";
    private const string BATTERY_KEY = "Upgrade_Battery";
    private const string FOCUS_KEY = "Upgrade_Focus";

    public event Action OnCrystalsChanged;
    public event Action OnUpgradesChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public int GetCrystals()
    {
        return PlayerPrefs.GetInt(CRYSTALS_KEY, 0);
    }

    public void AddCrystals(int amount)
    {
        int current = GetCrystals();
        PlayerPrefs.SetInt(CRYSTALS_KEY, current + amount);
        PlayerPrefs.Save();
        OnCrystalsChanged?.Invoke();
    }

    public bool SpendCrystals(int amount)
    {
        int current = GetCrystals();
        if (current >= amount)
        {
            PlayerPrefs.SetInt(CRYSTALS_KEY, current - amount);
            PlayerPrefs.Save();
            OnCrystalsChanged?.Invoke();
            return true;
        }
        return false;
    }

    // Upgrade Levels
    public int GetAgilityLevel() => PlayerPrefs.GetInt(AGILITY_KEY, 0);
    public int GetBatteryLevel() => PlayerPrefs.GetInt(BATTERY_KEY, 0);
    public int GetFocusLevel() => PlayerPrefs.GetInt(FOCUS_KEY, 0);

    // Upgrade Values
    public float GetAgilityUpgradeValue() => GetAgilityLevel() * agilityUpgradeMultiplier;
    public int GetBatteryUpgradeLevel() => GetBatteryLevel() * batteryUpgradeBonus;
    public float GetFocusDurationUpgradeValue() => GetFocusLevel() * focusDurationUpgradeBonus;

    // Upgrade Costs
    public int GetAgilityCost() => 100 * (GetAgilityLevel() + 1);
    public int GetBatteryCost() => 300 * (GetBatteryLevel() + 1);
    public int GetFocusCost() => 150 * (GetFocusLevel() + 1);

    // Buy Upgrades
    public bool BuyAgility()
    {
        int lvl = GetAgilityLevel();
        if (lvl < maxAgilityLevel)
        {
            int cost = GetAgilityCost();
            if (SpendCrystals(cost))
            {
                PlayerPrefs.SetInt(AGILITY_KEY, lvl + 1);
                PlayerPrefs.Save();
                OnUpgradesChanged?.Invoke();
                if (GameManager.Instance != null) GameManager.Instance.LoadUpgrades();
                return true;
            }
        }
        return false;
    }

    public bool BuyBattery()
    {
        int lvl = GetBatteryLevel();
        if (lvl < maxBatteryLevel)
        {
            int cost = GetBatteryCost();
            if (SpendCrystals(cost))
            {
                PlayerPrefs.SetInt(BATTERY_KEY, lvl + 1);
                PlayerPrefs.Save();
                OnUpgradesChanged?.Invoke();
                if (GameManager.Instance != null) GameManager.Instance.LoadUpgrades();
                return true;
            }
        }
        return false;
    }

    public bool BuyFocus()
    {
        int lvl = GetFocusLevel();
        if (lvl < maxFocusLevel)
        {
            int cost = GetFocusCost();
            if (SpendCrystals(cost))
            {
                PlayerPrefs.SetInt(FOCUS_KEY, lvl + 1);
                PlayerPrefs.Save();
                OnUpgradesChanged?.Invoke();
                if (GameManager.Instance != null) GameManager.Instance.LoadUpgrades();
                return true;
            }
        }
        return false;
    }

    public bool CanUpgradeAgility() => GetAgilityLevel() < maxAgilityLevel && GetCrystals() >= GetAgilityCost();
    public bool CanUpgradeBattery() => GetBatteryLevel() < maxBatteryLevel && GetCrystals() >= GetBatteryCost();
    public bool CanUpgradeFocus() => GetFocusLevel() < maxFocusLevel && GetCrystals() >= GetFocusCost();
}
