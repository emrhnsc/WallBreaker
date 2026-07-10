using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    public delegate void InputEvent();
    public event InputEvent OnPressStarted;
    public event InputEvent OnPressReleased;

    private bool wasPressedLastFrame = false;
    private bool inputsEnabled = true;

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

    private void Update()
    {
        if (!inputsEnabled) return;
        if (Pointer.current == null) return;

        bool isPressed = Pointer.current.press.isPressed;

        if (isPressed && !wasPressedLastFrame)
        {
            OnPressStarted?.Invoke();
        }
        else if (!isPressed && wasPressedLastFrame)
        {
            OnPressReleased?.Invoke();
        }

        wasPressedLastFrame = isPressed;
    }

    public void SetInputsEnabled(bool enabled)
    {
        inputsEnabled = enabled;
        if (!enabled)
        {
            wasPressedLastFrame = false;
        }
    }
}
