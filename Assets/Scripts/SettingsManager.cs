using System.IO;
using UnityEngine;


namespace Swimotter.Seer.Global
{
    public class SettingsManager : MonoBehaviour
    {
        public static SettingsManager Instance { get; private set; }

        [Header("Editor Defaults")]
        [SerializeField]
        private DefaultSettingsSO defaultSettingsAsset;

        public GameSettingsData GlobalSettings { get; private set; }
        public GameSettingsData ActiveProfileSettings { get; private set; }

        private string currentProfileId;
        private string GlobalPath => Path.Combine(Application.persistentDataPath, "global_settings.json");

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            LoadGlobalSettings();
        }

        public void LoadGlobalSettings()
        {
            if (File.Exists(GlobalPath))
            {
                string json = File.ReadAllText(GlobalPath);
                GlobalSettings = JsonUtility.FromJson<GameSettingsData>(json);
            }
            else
            {
                GlobalSettings = defaultSettingsAsset.defaults.Clone();
                SaveGlobalSettings();
            }
        }

        public void SaveGlobalSettings()
        {
            string json = JsonUtility.ToJson(GlobalSettings, true);
            File.WriteAllText(GlobalPath, json);
        }

        public void LoadProfile(string profileId)
        {
            currentProfileId = profileId;
            string profilePath = GetProfilePath(profileId);

            if (File.Exists(profilePath))
            {
                string json = File.ReadAllText(profilePath);
                ActiveProfileSettings = JsonUtility.FromJson<GameSettingsData>(json);
            }
            else
            {
                ActiveProfileSettings = GlobalSettings.Clone();
                SaveActiveProfile();
            }
        }

        public void SaveActiveProfile()
        {
            if (string.IsNullOrEmpty(currentProfileId))
            {
                return;
            }

            string json = JsonUtility.ToJson(ActiveProfileSettings, true);
            File.WriteAllText(GetProfilePath(currentProfileId), json);
        }

        public void ResetProfileToGlobal()
        {
            ActiveProfileSettings = GlobalSettings.Clone();
            SaveActiveProfile();
        }

        private string GetProfilePath(string profileId)
        {
            return Path.Combine(Application.persistentDataPath, $"profile_{profileId}_settings.json");
        }
    }
}
