using UnityEngine;
using UnityEngine.UIElements;


namespace Swimotter.Seer.Global
{
  [RequireComponent(typeof(UIDocument))]
  public class SettingsMenuController : MonoBehaviour
  {
    private static readonly int[] SnapAngles = { 30, 45, 90 };

    private UIDocument document;
    private VisualElement menuRoot;
    private VisualElement mainPanel;
    private VisualElement settingsInstance;
    private VisualElement snapAngleRow;
    private ToggleButtonGroup movementGroup;
    private ToggleButtonGroup turningGroup;
    private ToggleButtonGroup snapAngleGroup;
    private Toggle vignetteToggle;
    private Slider vignetteSlider;
    private Toggle seatedToggle;
    private Slider musicSlider;
    private Slider sfxSlider;
    private Label musicValue;
    private Label sfxValue;

    private void OnEnable()
    {
      document = GetComponent<UIDocument>();
      VisualElement root = document.rootVisualElement;

      menuRoot = root.Q<VisualElement>("menu-root");
      mainPanel = root.Q<VisualElement>("main-panel");
      settingsInstance = root.Q<VisualElement>("settings-instance");
      snapAngleRow = root.Q<VisualElement>("snap-angle-row");

      root.Q<Button>("resume-button").clicked += Hide;
      root.Q<Button>("settings-button").clicked += ShowSettings;
      root.Q<Button>("back-button").clicked += ShowMain;
      root.Q<Button>("quit-button").clicked += Quit;
      root.Q<Button>("save-button").SetEnabled(false);
      root.Q<Button>("load-button").SetEnabled(false);

      movementGroup = root.Q<ToggleButtonGroup>("movement-group");
      turningGroup = root.Q<ToggleButtonGroup>("turning-group");
      snapAngleGroup = root.Q<ToggleButtonGroup>("snap-angle-group");
      vignetteToggle = root.Q<Toggle>("vignette-toggle");
      vignetteSlider = root.Q<Slider>("vignette-slider");
      seatedToggle = root.Q<Toggle>("seated-toggle");
      musicSlider = root.Q<Slider>("music-slider");
      sfxSlider = root.Q<Slider>("sfx-slider");
      musicValue = root.Q<Label>("music-value");
      sfxValue = root.Q<Label>("sfx-value");

      LoadValues();

      movementGroup.RegisterValueChangedCallback(OnMovementChanged);
      turningGroup.RegisterValueChangedCallback(OnTurningChanged);
      snapAngleGroup.RegisterValueChangedCallback(OnSnapAngleChanged);
      vignetteToggle.RegisterValueChangedCallback(OnVignetteToggled);
      vignetteSlider.RegisterValueChangedCallback(OnVignetteStrengthChanged);
      seatedToggle.RegisterValueChangedCallback(OnSeatedToggled);
      musicSlider.RegisterValueChangedCallback(OnMusicChanged);
      sfxSlider.RegisterValueChangedCallback(OnSfxChanged);

      ShowMain();
    }

    private void OnDisable()
    {
      VisualElement root = document.rootVisualElement;
      if (root == null)
      {
        return;
      }

      root.Q<Button>("resume-button").clicked -= Hide;
      root.Q<Button>("settings-button").clicked -= ShowSettings;
      root.Q<Button>("back-button").clicked -= ShowMain;
      root.Q<Button>("quit-button").clicked -= Quit;

      movementGroup.UnregisterValueChangedCallback(OnMovementChanged);
      turningGroup.UnregisterValueChangedCallback(OnTurningChanged);
      snapAngleGroup.UnregisterValueChangedCallback(OnSnapAngleChanged);
      vignetteToggle.UnregisterValueChangedCallback(OnVignetteToggled);
      vignetteSlider.UnregisterValueChangedCallback(OnVignetteStrengthChanged);
      seatedToggle.UnregisterValueChangedCallback(OnSeatedToggled);
      musicSlider.UnregisterValueChangedCallback(OnMusicChanged);
      sfxSlider.UnregisterValueChangedCallback(OnSfxChanged);
    }

    public void Show()
    {
      ShowMain();
      menuRoot.style.display = DisplayStyle.Flex;
    }

    public void Hide()
    {
      menuRoot.style.display = DisplayStyle.None;
    }

    private void ShowMain()
    {
      settingsInstance.style.display = DisplayStyle.None;
      mainPanel.style.display = DisplayStyle.Flex;
    }

    private void ShowSettings()
    {
      LoadValues();
      mainPanel.style.display = DisplayStyle.None;
      settingsInstance.style.display = DisplayStyle.Flex;
    }

    private void Quit()
    {
#if UNITY_EDITOR
      UnityEditor.EditorApplication.isPlaying = false;
#else
      Application.Quit();
#endif
    }

    private void LoadValues()
    {
      if (SettingsManager.Instance == null)
      {
        return;
      }

      GameSettingsData settings = SettingsManager.Instance.GlobalSettings;

      SetGroupIndex(movementGroup, (int)settings.CurrentMovementType);
      SetGroupIndex(turningGroup, (int)settings.CurrentTurnType);
      SetGroupIndex(snapAngleGroup, System.Array.IndexOf(SnapAngles, settings.SnapAngleDeg));
      vignetteToggle.SetValueWithoutNotify(settings.TurnVignette);
      vignetteSlider.SetValueWithoutNotify(settings.VignetteStrength);
      seatedToggle.SetValueWithoutNotify(settings.SeatedMode);
      musicSlider.SetValueWithoutNotify(settings.MusicVolume * 100f);
      sfxSlider.SetValueWithoutNotify(settings.SFXVolume * 100f);
      musicValue.text = Mathf.RoundToInt(settings.MusicVolume * 100f).ToString();
      sfxValue.text = Mathf.RoundToInt(settings.SFXVolume * 100f).ToString();
      UpdateSnapAngleRow(settings.CurrentTurnType);
    }

    private void SetGroupIndex(ToggleButtonGroup group, int index)
    {
      ToggleButtonGroupState state = new ToggleButtonGroupState(0, group.childCount);
      if (index >= 0 && index < group.childCount)
      {
        state[index] = true;
      }
      group.SetValueWithoutNotify(state);
    }

    private int GetGroupIndex(ToggleButtonGroupState state, int length)
    {
      for (int i = 0; i < length; i++)
      {
        if (state[i])
        {
          return i;
        }
      }
      return -1;
    }

    private void UpdateSnapAngleRow(GameSettingsData.TurnType turnType)
    {
      snapAngleRow.style.display = turnType == GameSettingsData.TurnType.Smooth ? DisplayStyle.None : DisplayStyle.Flex;
    }

    private void OnMovementChanged(ChangeEvent<ToggleButtonGroupState> evt)
    {
      int index = GetGroupIndex(evt.newValue, movementGroup.childCount);
      if (index < 0)
      {
        return;
      }
      SettingsManager.Instance.GlobalSettings.SetMovementType((GameSettingsData.MovementType)index);
      SettingsManager.Instance.ApplyChange();
    }

    private void OnTurningChanged(ChangeEvent<ToggleButtonGroupState> evt)
    {
      int index = GetGroupIndex(evt.newValue, turningGroup.childCount);
      if (index < 0)
      {
        return;
      }
      GameSettingsData.TurnType turnType = (GameSettingsData.TurnType)index;
      SettingsManager.Instance.GlobalSettings.SetTurnType(turnType);
      UpdateSnapAngleRow(turnType);
      SettingsManager.Instance.ApplyChange();
    }

    private void OnSnapAngleChanged(ChangeEvent<ToggleButtonGroupState> evt)
    {
      int index = GetGroupIndex(evt.newValue, snapAngleGroup.childCount);
      if (index < 0 || index >= SnapAngles.Length)
      {
        return;
      }
      SettingsManager.Instance.GlobalSettings.SetSnapAngleDeg(SnapAngles[index]);
      SettingsManager.Instance.ApplyChange();
    }

    private void OnVignetteToggled(ChangeEvent<bool> evt)
    {
      SettingsManager.Instance.GlobalSettings.SetTurnVignette(evt.newValue);
      SettingsManager.Instance.ApplyChange();
    }

    private void OnVignetteStrengthChanged(ChangeEvent<float> evt)
    {
      SettingsManager.Instance.GlobalSettings.SetVignetteStrength(evt.newValue);
      SettingsManager.Instance.ApplyChange();
    }

    private void OnSeatedToggled(ChangeEvent<bool> evt)
    {
      SettingsManager.Instance.GlobalSettings.SetSeatedMode(evt.newValue);
      SettingsManager.Instance.ApplyChange();
    }

    private void OnMusicChanged(ChangeEvent<float> evt)
    {
      musicValue.text = Mathf.RoundToInt(evt.newValue).ToString();
      SettingsManager.Instance.GlobalSettings.SetMusicVolume(evt.newValue / 100f);
      SettingsManager.Instance.ApplyChange();
    }

    private void OnSfxChanged(ChangeEvent<float> evt)
    {
      sfxValue.text = Mathf.RoundToInt(evt.newValue).ToString();
      SettingsManager.Instance.GlobalSettings.SetSFXVolume(evt.newValue / 100f);
      SettingsManager.Instance.ApplyChange();
    }
  }
}
