using System;
using UnityEngine;


namespace Swimotter.Seer.Global
{
    [Serializable]
    public class GameSettingsData
    {
        public enum MovementType
        {
            Continuous,
            Teleport
        }
        public enum TurnType
        {
            Snap,
            Smooth
        }

        [Header("Audio")]
        [SerializeField, Range(0f, 1f)]
        private float masterVolume = 1.0f;
        [SerializeField, Range(0f, 1f)]
        private float musicVolume = 1.0f;
        [SerializeField, Range(0f, 1f)]
        private float sfxVolume = 1.0f;


        [Header("VR Comfort & Locomotion")]
        [SerializeField]
        private bool seatedMode = false;
        [SerializeField]
        private bool turnVignette = true;
        [SerializeField, Range(0f, 1f)]
        private float vignetteStrength = 0.6f;
        [SerializeField]
        private MovementType currentMovementType = MovementType.Teleport;
        [SerializeField]
        private TurnType currentTurnType = TurnType.Snap;
        [SerializeField]
        private int snapAngleDeg = 45;

        public float MasterVolume => masterVolume;
        public float MusicVolume => musicVolume;
        public float SFXVolume => sfxVolume;
        public bool SeatedMode => seatedMode;
        public bool TurnVignette => turnVignette;
        public float VignetteStrength => vignetteStrength;
        public MovementType CurrentMovementType => currentMovementType;
        public TurnType CurrentTurnType => currentTurnType;
        public int SnapAngleDeg => snapAngleDeg;

        public GameSettingsData Clone()
        {
            return JsonUtility.FromJson<GameSettingsData>(JsonUtility.ToJson(this));
        }
    }
}
