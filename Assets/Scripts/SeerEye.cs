using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;


[RequireComponent(typeof(XRGrabInteractable), typeof(Renderer))]
public class SeerEye : MonoBehaviour, IViewTrackable
{
  [Header("Settings")]
  [SerializeField]
  private float maxViewDistance = 10;
  [SerializeField]
  private float requiredStareTime = 4f;
  [SerializeField]
  private float maxStareDist = 10f;
  [SerializeField]
  private PlayerController player;

  [Header("Recall")]
  [SerializeField]
  private XRBaseInteractor[] handInteractors;
  [SerializeField]
  private float socketCooldown = 0.5f;

  [Header("Events")]
  public UnityEvent onEnterEyeView;
  public UnityEvent onExitEyeView;

  private XRGrabInteractable grabInteractable;
  private Renderer _renderer;

  private float remainingStareTime;
  private bool isPlaced;
  private bool inEyeView;
  private bool listeningForRecall;
  private int returnFrame = -1;
  private XRSocketInteractor socket;

  public Bounds ViewBounds => new(_renderer.bounds.center, _renderer.bounds.size * 2f);
  public float MaxViewDistance => maxViewDistance;

  private void Awake()
  {
    grabInteractable = GetComponent<XRGrabInteractable>();
    _renderer = GetComponent<Renderer>();
    remainingStareTime = requiredStareTime;
  }

  private void OnEnable()
  {
    grabInteractable.selectEntered.AddListener(OnSelectEntered);
    grabInteractable.selectExited.AddListener(OnSelectExited);
    if (isPlaced)
    {
      InterfaceVisibilityManager.Instance.Register(this);
      SetRecallListening(!inEyeView);
    }
  }

  private void OnDisable()
  {
    grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
    grabInteractable.selectExited.RemoveListener(OnSelectExited);
    SetRecallListening(false);
    InputManager.Instance.OnAnyTriggerStarted -= ReturnFromEyeView;
    InterfaceVisibilityManager.Instance.Unregister(this);
  }

  // Placed into pedestal
  private void OnSelectEntered(SelectEnterEventArgs args)
  {
    if (args.interactorObject is XRSocketInteractor placedSocket)
    {
      socket = placedSocket;
      isPlaced = true;
      remainingStareTime = requiredStareTime;
      InterfaceVisibilityManager.Instance.Register(this);
      SetRecallListening(!inEyeView);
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
      SetRecallListening(false);
    }
  }

  public void OnExitView()
  {
    remainingStareTime = requiredStareTime;
  }

  public void WhileInView()
  {
    if (!isPlaced)
    {
      return;
    }

    remainingStareTime -= Time.deltaTime;

    if (remainingStareTime <= 0f)
    {
      EnterEyeView();
    }
  }

  private void EnterEyeView()
  {
    remainingStareTime = requiredStareTime;
    inEyeView = true;

    SetRecallListening(false);
    InputManager.Instance.OnAnyTriggerStarted += ReturnFromEyeView;
    InterfaceVisibilityManager.Instance.Unregister(this);
    onEnterEyeView?.Invoke();
  }

  public void ReturnFromEyeView()
  {
    remainingStareTime = requiredStareTime;
    inEyeView = false;
    returnFrame = Time.frameCount;

    onExitEyeView?.Invoke();

    // The eye will always still be in the pedestal
    InputManager.Instance.OnAnyTriggerStarted -= ReturnFromEyeView;
    InterfaceVisibilityManager.Instance.Register(this);
    SetRecallListening(true);
  }

  private void SetRecallListening(bool listen)
  {
    if (listen == listeningForRecall)
    {
      return;
    }

    listeningForRecall = listen;
    if (listen)
    {
      InputManager.Instance.OnAnyTriggerStarted += RecallToPlayer;
    }
    else
    {
      InputManager.Instance.OnAnyTriggerStarted -= RecallToPlayer;
    }
  }

  // Empty-handed trigger press while the eye sits in the pedestal
  private void RecallToPlayer()
  {
    if (!isPlaced || inEyeView || Time.frameCount == returnFrame)
    {
      return;
    }

    XRBaseInteractor hand = null;
    float bestSqrDist = float.MaxValue;
    foreach (XRBaseInteractor candidate in handInteractors)
    {
      if (candidate == null)
      {
        continue;
      }
      // Check if something is held
      if (candidate.hasSelection)
      {
        return;
      }

      Transform candidateAttach = candidate.GetAttachTransform(grabInteractable);
      float sqrDist = (candidateAttach.position - transform.position).sqrMagnitude;
      if (sqrDist < bestSqrDist)
      {
        bestSqrDist = sqrDist;
        hand = candidate;
      }
    }

    if (hand == null)
    {
      return;
    }

    Transform attach = hand.GetAttachTransform(grabInteractable);
    attach.GetPositionAndRotation(out Vector3 position, out Quaternion rotation);
    XRSocketInteractor releasedSocket = socket;
    XRInteractionManager manager = grabInteractable.interactionManager;
    if (releasedSocket != null && manager != null && grabInteractable.isSelected)
    {
      // NOTE: this cast is to prevent a linter warning
      manager.SelectExit((IXRSelectInteractor)releasedSocket, grabInteractable);
    }

    transform.SetPositionAndRotation(position, rotation);
    if (TryGetComponent(out Rigidbody body) && !body.isKinematic)
    {
      body.linearVelocity = Vector3.zero;
      body.angularVelocity = Vector3.zero;
    }
    Physics.SyncTransforms();

    if (releasedSocket != null)
    {
      StartCoroutine(PauseSocket(releasedSocket));
    }
  }

  private IEnumerator PauseSocket(XRSocketInteractor target)
  {
    target.socketActive = false;
    yield return new WaitForSeconds(socketCooldown);
    target.socketActive = true;
  }
}