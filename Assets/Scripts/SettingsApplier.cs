using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Comfort;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;


namespace Swimotter.Seer.Global
{
  [RequireComponent(typeof(PlayerController), typeof(XROrigin))]
  public class SettingsApplier : MonoBehaviour
  {
    [Header("Seated Mode")]
    [SerializeField]
    private float seatedCameraYOffset = 1.36f;

    [Header("Vignette")]
    [SerializeField]
    private float minApertureSize = 0.3f;

    private PlayerController player;
    private XROrigin xrOrigin;
    private ContinuousMoveProvider moveProvider;
    private TeleportationProvider teleportationProvider;
    private SnapTurnProvider snapTurnProvider;
    private ContinuousTurnProvider continuousTurnProvider;
    private TunnelingVignetteController vignetteController;
    private ControllerInputActionManager[] inputManagers;
    private bool[] ownsMovement;
    private float floorCameraYOffset;
    private bool wasInRemoteView;
    private bool subscribed;

    private void Awake()
    {
      player = GetComponent<PlayerController>();
      xrOrigin = GetComponent<XROrigin>();
      floorCameraYOffset = xrOrigin.CameraYOffset;

      moveProvider = GetComponentInChildren<ContinuousMoveProvider>(true);
      teleportationProvider = GetComponentInChildren<TeleportationProvider>(true);
      snapTurnProvider = GetComponentInChildren<SnapTurnProvider>(true);
      continuousTurnProvider = GetComponentInChildren<ContinuousTurnProvider>(true);
      vignetteController = GetComponentInChildren<TunnelingVignetteController>(true);
      inputManagers = GetComponentsInChildren<ControllerInputActionManager>(true);

      // The rig starts with smooth motion on the hand that owns the movement stick.
      ownsMovement = new bool[inputManagers.Length];
      for (int i = 0; i < inputManagers.Length; i++)
      {
        ownsMovement[i] = inputManagers[i].smoothMotionEnabled;
      }
    }

    private void Start()
    {
      if (SettingsManager.Instance == null)
      {
        return;
      }

      SettingsManager.Instance.SettingsChanged += Apply;
      subscribed = true;
      Apply();
    }

    private void OnDestroy()
    {
      if (subscribed && SettingsManager.Instance != null)
      {
        SettingsManager.Instance.SettingsChanged -= Apply;
      }
    }

    private void Update()
    {
      // The controllers are switched off during remote view, so their input is applied again afterwards.
      if (wasInRemoteView && !player.IsInRemoteView)
      {
        Apply();
      }
      wasInRemoteView = player.IsInRemoteView;
    }

    private void Apply()
    {
      GameSettingsData settings = SettingsManager.Instance.GlobalSettings;

      ApplyMovement(settings);
      ApplyTurning(settings);
      ApplyVignette(settings);
      ApplySeated(settings);
      AudioListener.volume = settings.MasterVolume * settings.SFXVolume;
    }

    private void ApplyMovement(GameSettingsData settings)
    {
      bool continuous = settings.CurrentMovementType == GameSettingsData.MovementType.Continuous;

      if (moveProvider != null)
      {
        moveProvider.enabled = continuous;
      }
      if (teleportationProvider != null)
      {
        teleportationProvider.enabled = !continuous;
      }
    }

    private void ApplyTurning(GameSettingsData settings)
    {
      bool smooth = settings.CurrentTurnType == GameSettingsData.TurnType.Smooth;

      if (snapTurnProvider != null)
      {
        snapTurnProvider.enabled = !smooth;
        snapTurnProvider.turnAmount = settings.SnapAngleDeg;
      }
      if (continuousTurnProvider != null)
      {
        continuousTurnProvider.enabled = smooth;
      }

      // Switching the input actions would enable them while the controllers are off in remote view.
      if (player.IsInRemoteView)
      {
        return;
      }

      bool continuous = settings.CurrentMovementType == GameSettingsData.MovementType.Continuous;
      for (int i = 0; i < inputManagers.Length; i++)
      {
        inputManagers[i].smoothTurnEnabled = smooth;
        inputManagers[i].smoothMotionEnabled = continuous && ownsMovement[i];
      }
    }

    private void ApplyVignette(GameSettingsData settings)
    {
      if (vignetteController == null)
      {
        return;
      }

      vignetteController.defaultParameters.apertureSize = Mathf.Lerp(1f, minApertureSize, settings.VignetteStrength);

      List<LocomotionVignetteProvider> providers = vignetteController.locomotionVignetteProviders;
      if (providers.Count == 0)
      {
        AddVignetteProvider(providers, moveProvider);
        AddVignetteProvider(providers, snapTurnProvider);
        AddVignetteProvider(providers, continuousTurnProvider);
      }

      foreach (LocomotionVignetteProvider provider in providers)
      {
        provider.enabled = settings.TurnVignette;
      }
    }

    private void AddVignetteProvider(List<LocomotionVignetteProvider> providers, LocomotionProvider locomotionProvider)
    {
      if (locomotionProvider == null)
      {
        return;
      }

      LocomotionVignetteProvider provider = new LocomotionVignetteProvider();
      provider.locomotionProvider = locomotionProvider;
      providers.Add(provider);
    }

    private void ApplySeated(GameSettingsData settings)
    {
      if (settings.SeatedMode)
      {
        xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
        xrOrigin.CameraYOffset = seatedCameraYOffset;
      }
      else
      {
        xrOrigin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
        xrOrigin.CameraYOffset = floorCameraYOffset;
      }
    }
  }
}
