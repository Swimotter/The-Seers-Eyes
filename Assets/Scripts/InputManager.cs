using System;
using UnityEngine;
using UnityEngine.InputSystem;


public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    [Header("Input Actions")]
    [SerializeField]
    private InputActionReference leftTriggerAction;
    [SerializeField]
    private InputActionReference rightTriggerAction;

    // Exposed events
    public event Action OnAnyTriggerStarted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        if (leftTriggerAction)
        {
            leftTriggerAction.action.started += HandleAnyTriggerStarted;
        }
        if (rightTriggerAction)
        {
            rightTriggerAction.action.started += HandleAnyTriggerStarted;
        }
    }

    private void OnDisable()
    {
        if (leftTriggerAction)
        {
            leftTriggerAction.action.started -= HandleAnyTriggerStarted;
        }
        if (rightTriggerAction)
        {
            rightTriggerAction.action.started -= HandleAnyTriggerStarted;
        }
    }

    private void HandleAnyTriggerStarted(InputAction.CallbackContext _)
    {
        OnAnyTriggerStarted?.Invoke();
    }
}
