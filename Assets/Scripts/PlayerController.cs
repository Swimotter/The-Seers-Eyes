using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;


[RequireComponent(typeof(XROrigin), typeof(CharacterController))]
public class PlayerController : MonoBehaviour, IAttackable
{
  [Header("Controllers")]
  [SerializeField]
  private GameObject[] controllers;

  [Header("Stats")]
  [SerializeField]
  private int health;

  private int startHealth;
  private Vector3 startPosition;
  private Quaternion startRotation;
  private bool respawning;

  private XROrigin xrOrigin;
  private CharacterController characterController;
  private GameObject locomotionRoot;
  private TrackedPoseDriver headPoseDriver;

  private Vector3 storedCameraForward;
  private Vector3 storedCameraPosition;
  private Vector3 lockedRigPosition;
  private Vector3 storedRigUp;

  public bool IsInRemoteView { get; private set; }

  public Vector3 BodyPosition => IsInRemoteView ? storedCameraPosition : xrOrigin.Camera.transform.position;

  private void Awake()
  {
    xrOrigin = GetComponent<XROrigin>();
    startHealth = health;
    startPosition = xrOrigin.transform.position;
    startRotation = xrOrigin.transform.rotation;
    characterController = GetComponent<CharacterController>();
    headPoseDriver = xrOrigin.Camera.GetComponent<TrackedPoseDriver>();

    LocomotionMediator mediator = GetComponentInChildren<LocomotionMediator>(true);
    if (mediator != null)
    {
      locomotionRoot = mediator.gameObject;
    }
  }
  private void LateUpdate()
  {
    if (IsInRemoteView)
    {
      xrOrigin.transform.position = lockedRigPosition;
    }
  }

  public void EnterRemoteView(Transform viewPoint)
  {
    if (IsInRemoteView || viewPoint == null)
    {
      return;
    }

    IsInRemoteView = true;

    // Store original positions
    Transform cam = xrOrigin.Camera.transform;
    storedCameraPosition = cam.position;
    storedCameraForward = cam.forward;
    storedRigUp = xrOrigin.transform.up;

    SetMovementEnabled(false);

    // Prevent room-scale movement
    if (headPoseDriver != null)
    {
      headPoseDriver.trackingType = TrackedPoseDriver.TrackingType.RotationOnly;
    }

    // Move camera to view
    xrOrigin.MoveCameraToWorldLocation(viewPoint.position);
    xrOrigin.MatchOriginUpCameraForward(viewPoint.up, viewPoint.forward);
    lockedRigPosition = xrOrigin.transform.position;
  }

  public void ExitRemoteView()
  {
    if (!IsInRemoteView)
    {
      return;
    }

    IsInRemoteView = false;

    // Enable room-scale movement and apply current headset position
    if (headPoseDriver != null)
    {
      headPoseDriver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;

      if (headPoseDriver.positionAction != null && headPoseDriver.positionAction != null)
      {
        xrOrigin.Camera.transform.localPosition = headPoseDriver.positionAction.ReadValue<Vector3>();
      }
    }

    // Move to stored positions
    xrOrigin.MatchOriginUpCameraForward(storedRigUp, storedCameraForward);
    xrOrigin.MoveCameraToWorldLocation(storedCameraPosition);
    Physics.SyncTransforms();

    SetMovementEnabled(true);
  }

  public void TeleportPlayer(Vector3 position, Quaternion rotation)
  {
    // Move player body, don't change camera
    if (IsInRemoteView)
    {
      Vector3 headOffset = storedCameraPosition - xrOrigin.transform.position;
      storedCameraPosition = position + headOffset;
      storedCameraForward = rotation * Vector3.forward;
      return;
    }

    bool wasControllerEnabled = characterController.enabled;
    characterController.enabled = false;

    xrOrigin.transform.SetPositionAndRotation(position, rotation);

    if (wasControllerEnabled)
    {
      characterController.enabled = true;
    }
  }

  private void SetMovementEnabled(bool isEnabled)
  {
    characterController.enabled = isEnabled;
    if (locomotionRoot != null)
    {
      locomotionRoot.SetActive(isEnabled);
    }
    foreach (GameObject controller in controllers)
    {
      if (controller != null)
      {
        controller.SetActive(isEnabled);
      }
    }
  }

  public void Attack(int damage)
  {
    if (respawning)
    {
      return;
    }

    health -= damage;
    if (health <= 0)
    {
      StartCoroutine(Respawn());
    }
  }

  private IEnumerator Respawn()
  {
    respawning = true;
    ScreenFade fade = ScreenFade.GetOrCreate(xrOrigin.Camera);
    yield return fade.FadeOut(0.3f);

    ExitRemoteView();
    health = startHealth;

    if (SpawnPoint.Current != null)
    {
      TeleportPlayer(SpawnPoint.Current.Position, SpawnPoint.Current.Rotation);
    }
    else
    {
      TeleportPlayer(startPosition, startRotation);
    }
    Physics.SyncTransforms();

    SwordEnemy.ResetAll();
    foreach (RoomEncounter encounter in FindObjectsByType<RoomEncounter>(FindObjectsSortMode.None))
    {
      encounter.ResetIfActive();
    }

    yield return fade.FadeIn(0.3f);
    respawning = false;
  }
}