using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;


[RequireComponent(typeof(XRGrabInteractable), typeof(Renderer))]
public class SeerEye : MonoBehaviour, IViewTrackable
{
    [Header("Settings")]
    [SerializeField] private float requiredStareTime = 4f;

    [Header("Events")]
    public UnityEvent onEnterEyeView;
    public UnityEvent onExitEyeView;

    private XRGrabInteractable grabInteractable;
    private Renderer _renderer;

    private float remainingStareTime;
    private bool isPlaced;
    private bool isMainCamera;

    public Bounds ViewBounds => new(_renderer.bounds.center, _renderer.bounds.size * 2f);

    private void Awake()
    {
        grabInteractable = GetComponent<XRGrabInteractable>();
        _renderer = GetComponent<Renderer>();
        remainingStareTime = requiredStareTime;
    }

    private void OnEnable()
    {
        InputManager.Instance.OnAnyTriggerStarted += ReturnFromEyeView;
        grabInteractable.selectEntered.AddListener(OnSelectEntered);
        grabInteractable.selectExited.AddListener(OnSelectExited);
        if (isPlaced)
        {
            InterfaceVisibilityManager.Instance.Register(this);
        }
    }

    private void OnDisable()
    {
        InputManager.Instance.OnAnyTriggerStarted -= ReturnFromEyeView;
        grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
        grabInteractable.selectExited.RemoveListener(OnSelectExited);
        InterfaceVisibilityManager.Instance.Unregister(this);
    }

    // Placed into pedestal
    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor)
        {
            isPlaced = true;
            remainingStareTime = requiredStareTime;
            InterfaceVisibilityManager.Instance.Register(this);
        }
    }

    // Removed from pedestal
    private void OnSelectExited(SelectExitEventArgs args)
    {
        if (args.interactorObject is XRSocketInteractor)
        {
            isPlaced = false;
            remainingStareTime = requiredStareTime;
            InterfaceVisibilityManager.Instance.Unregister(this);
        }
    }

    public void OnExitView()
    {
        remainingStareTime = requiredStareTime;
    }

    public void WhileInView()
    {
        remainingStareTime -= Time.deltaTime;

        if (remainingStareTime <= 0f)
        {
            EnterEyeView();
        }
    }

    private void EnterEyeView()
    {
        isMainCamera = true;
        remainingStareTime = requiredStareTime;

        InterfaceVisibilityManager.Instance.Unregister(this);
        onEnterEyeView?.Invoke();
    }

    public void ReturnFromEyeView()
    {
        isMainCamera = false;
        remainingStareTime = requiredStareTime;

        onExitEyeView?.Invoke();

        // The eye will always still be in the pedestal
        InterfaceVisibilityManager.Instance.Register(this);
    }
}
