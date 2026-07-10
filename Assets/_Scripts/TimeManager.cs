using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    [Header("Focus Settings")]
    [SerializeField] private float slowMotionFactor = 0.25f;
    [SerializeField] private float baseMaxFocusDuration = 1.0f;
    [SerializeField] private float baseCooldownDuration = 2.0f;

    private float maxFocusDuration;
    private float cooldownDuration;
    
    private float currentFocusDurationLeft;
    private float currentCooldownTimeLeft;
    
    private bool isFocusActive = false;
    private bool isCooldownActive = false;

    public float TimeScale => isFocusActive ? slowMotionFactor : 1.0f;
    public bool IsFocusActive => isFocusActive;
    
    public float FocusProgress => maxFocusDuration > 0 ? Mathf.Clamp01(currentFocusDurationLeft / maxFocusDuration) : 0f;
    public float CooldownProgress => cooldownDuration > 0 ? Mathf.Clamp01(1f - (currentCooldownTimeLeft / cooldownDuration)) : 1f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            maxFocusDuration = baseMaxFocusDuration;
            cooldownDuration = baseCooldownDuration;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (isFocusActive)
        {
            currentFocusDurationLeft -= Time.unscaledDeltaTime; // Use unscaled to not slow down focus duration countdown
            if (currentFocusDurationLeft <= 0f)
            {
                StopFocus(forceCooldown: true);
            }
        }
        else if (isCooldownActive)
        {
            currentCooldownTimeLeft -= Time.deltaTime;
            if (currentCooldownTimeLeft <= 0f)
            {
                isCooldownActive = false;
            }
        }
    }

    public bool StartFocus()
    {
        // Can only focus if we are not cooling down, and not already in focus
        if (isCooldownActive || isFocusActive) return false;

        isFocusActive = true;
        currentFocusDurationLeft = maxFocusDuration;
        
        // Pitch bend or other audio effects can be hooked here
        return true;
    }

    public void StopFocus(bool forceCooldown = true)
    {
        if (!isFocusActive) return;

        isFocusActive = false;
        
        if (forceCooldown)
        {
            isCooldownActive = true;
            currentCooldownTimeLeft = cooldownDuration;
        }
    }

    public void SetFocusDurationUpgrade(float bonusDuration)
    {
        maxFocusDuration = baseMaxFocusDuration + bonusDuration;
    }

    public void SetCooldownUpgrade(float reducedCooldown)
    {
        cooldownDuration = Mathf.Max(0.5f, baseCooldownDuration - reducedCooldown);
    }
}
