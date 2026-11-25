using UnityEngine;


namespace Swimotter.Seer.Global
{
    [CreateAssetMenu(fileName = "DefaultGameSettings", menuName = "Settings/Default Game Settings")]
    public class DefaultSettingsSO : ScriptableObject
    {
        [SerializeField]
        private GameSettingsData defaults = new();

        public GameSettingsData Defaults => defaults;
    }
}
