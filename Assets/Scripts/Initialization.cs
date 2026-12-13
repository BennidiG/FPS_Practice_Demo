using System;
using UnityEngine;

namespace FpsPractice
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class Initialization : MonoBehaviour
    {
        private const string MouseSensitivityKey = "FpsPractice.MouseCmPer360";
        private const string CountsPerCentimeterKey = "FpsPractice.CountsPerCentimeter";
        private const string MovementSpeedKey = "FpsPractice.MovementSpeed";
        private const string FieldOfViewKey = "FpsPractice.FieldOfView";
        private const string MasterVolumeKey = "FpsPractice.MasterVolume";
        private const string CrosshairSizeKey = "FpsPractice.CrosshairSize";
        private const string CrosshairColorKey = "FpsPractice.CrosshairColor";
        private const string SettingsVersionKey = "FpsPractice.SettingsVersion";
        private const string QualityPresetKey = "FpsPractice.QualityPreset";
        private const string FrameRateKey = "FpsPractice.FrameRateLimit";
        private const string GunVolumeKey = "FpsPractice.GunVolume";
        private const string HitVolumeKey = "FpsPractice.HitVolume";
        private const string MechanicalVolumeKey = "FpsPractice.MechanicalVolume";
        private const string FootstepVolumeKey = "FpsPractice.FootstepVolume";
        private const string EnvironmentVolumeKey = "FpsPractice.EnvironmentVolume";
        private const string ReducedFlashesKey = "FpsPractice.ReducedFlashes";
        private const string ReducedSwayKey = "FpsPractice.ReducedSway";
        private const string ReducedRecoilKey = "FpsPractice.ReducedRecoil";
        private const string LeftHandedKey = "FpsPractice.LeftHandedView";

        [SerializeField] private bool captureCursor = true;
        [SerializeField] private bool showSettings;
        [SerializeField] private int targetFrameRate = 120;

        private bool initialized;

        public float MouseCmPer360 { get; private set; }
        public float CountsPerCentimeter { get; private set; }
        public float DegreesPerCount { get { return AimSensitivity.DegreesPerCount(MouseCmPer360, CountsPerCentimeter); } }
        public float MovementSpeed { get; private set; }
        public float FieldOfView { get; private set; }
        public float MasterVolume { get; private set; }
        public float CrosshairSize { get; private set; }
        public int CrosshairColorIndex { get; private set; }
        public int SettingsVersion { get; private set; }
        public QualityPreset CurrentQuality { get; private set; }
        public int FrameRateLimit { get { return targetFrameRate; } }
        public float GunVolume { get; private set; }
        public float HitVolume { get; private set; }
        public float MechanicalVolume { get; private set; }
        public float FootstepVolume { get; private set; }
        public float EnvironmentVolume { get; private set; }
        public bool ReducedFlashes { get; private set; }
        public bool ReducedSway { get; private set; }
        public bool ReducedRecoilVisual { get; private set; }
        public bool LeftHandedView { get; private set; }
        public bool ComfortMode { get { return ReducedFlashes && ReducedSway && ReducedRecoilVisual; } }
        public Color CrosshairColor
        {
            get
            {
                switch (CrosshairColorIndex)
                {
                    case 1: return new Color(0.2f, 1f, 0.35f, 0.95f);
                    case 2: return new Color(0.15f, 0.85f, 1f, 0.95f);
                    case 3: return new Color(1f, 1f, 1f, 0.95f);
                    default: return new Color(1f, 0.2f, 0.2f, 0.9f);
                }
            }
        }
        private bool keyTab;
        private InputAction? rebindAction;
        private TrainingSettingsUI settingsUI;
        private static readonly InputAction[] RebindableActions = {
            InputAction.Jump, InputAction.Sprint, InputAction.Crouch, InputAction.Reload,
            InputAction.Inspect, InputAction.NextScenario, InputAction.ResetTraining, InputAction.Summary,
            InputAction.Performance, InputAction.Settings, InputAction.NextWeapon, InputAction.PreviousWeapon,
            InputAction.QualityPreset, InputAction.ClearHistory, InputAction.UiPage
        };
        public void SetMouseCmPer360(float value) { MouseCmPer360 = AimSensitivity.SanitizeCmPer360(value); }
        public void SetCountsPerCentimeter(float value) { CountsPerCentimeter = AimSensitivity.SanitizeCountsPerCentimeter(value); }
        public void SetMovementSpeed(float value) { MovementSpeed = GameSettings.SanitizeMovementSpeed(value); }
        public void SetFieldOfView(float value) { FieldOfView = Mathf.Clamp(value, 45f, 100f); }
        public void SetMasterVolume(float value) { MasterVolume = Mathf.Clamp01(value); }
        public void SetCrosshairSize(float value) { CrosshairSize = Mathf.Clamp(value, 2f, 24f); }
        public void SetVolume(AudioMixChannel channel, float value)
        {
            value = Mathf.Clamp01(value);
            switch (channel)
            {
                case AudioMixChannel.Gun: GunVolume = value; break;
                case AudioMixChannel.Hit: HitVolume = value; break;
                case AudioMixChannel.Mechanical: MechanicalVolume = value; break;
                case AudioMixChannel.Footstep: FootstepVolume = value; break;
                default: EnvironmentVolume = value; break;
            }
        }

        public float GetVolume(AudioMixChannel channel)
        {
            switch (channel)
            {
                case AudioMixChannel.Gun: return GunVolume;
                case AudioMixChannel.Hit: return HitVolume;
                case AudioMixChannel.Mechanical: return MechanicalVolume;
                case AudioMixChannel.Footstep: return FootstepVolume;
                default: return EnvironmentVolume;
            }
        }

        public void SetQualityPreset(QualityPreset preset)
        {
            CurrentQuality = preset;
            QualityPresetController.Apply(CurrentQuality, targetFrameRate);
        }

        public void CycleQualityPreset()
        {
            SetQualityPreset(QualityPresetController.NextPreset(CurrentQuality));
            SaveSettings();
        }

        public void CycleFrameRate()
        {
            SetFrameRateLimit(QualityPresetController.NextFrameRate(targetFrameRate));
        }

        public void SetFrameRateLimit(int value)
        {
            targetFrameRate = QualityPresetController.SanitizeFrameRate(value);
            QualityPresetController.Apply(CurrentQuality, targetFrameRate);
            SaveSettings();
        }

        public void SetReducedFlashes(bool value) { ReducedFlashes = value; }
        public void SetReducedSway(bool value) { ReducedSway = value; }
        public void SetReducedRecoilVisual(bool value) { ReducedRecoilVisual = value; }
        public void SetLeftHandedView(bool value) { LeftHandedView = value; }
        public void ResetAudioSettings()
        {
            GunVolume = 1f;
            HitVolume = 1f;
            MechanicalVolume = 1f;
            FootstepVolume = 1f;
            EnvironmentVolume = 1f;
            SaveSettings();
        }

        public void SetComfortMode(bool value)
        {
            ReducedFlashes = value;
            ReducedSway = value;
            ReducedRecoilVisual = value;
            SaveSettings();
        }
        public void CycleCrosshairColor()
        {
            CrosshairColorIndex = (CrosshairColorIndex + 1) % 4;
            SaveSettings();
        }

        public void ResetSettingsToDefaults()
        {
            MouseCmPer360 = AimSensitivity.DefaultCmPer360;
            CountsPerCentimeter = AimSensitivity.CountsPerCentimeter;
            MovementSpeed = GameSettings.DefaultMovementSpeed;
            FieldOfView = 60f;
            MasterVolume = 1f;
            CrosshairSize = 8f;
            CrosshairColorIndex = 0;
            CurrentQuality = QualityPreset.High;
            targetFrameRate = 120;
            GunVolume = 1f;
            HitVolume = 1f;
            MechanicalVolume = 1f;
            FootstepVolume = 1f;
            EnvironmentVolume = 1f;
            ReducedFlashes = false;
            ReducedSway = false;
            ReducedRecoilVisual = false;
            LeftHandedView = false;
            QualityPresetController.Apply(CurrentQuality, targetFrameRate);
            InputBindings.ResetToDefaults();
            SaveSettings();
        }

        public bool IsPaused { get; private set; }
        public bool SettingsVisible { get { return showSettings; } }
        public bool CapturedCursorThisFrame { get; private set; }
        public bool CanUseGameplayInput
        {
            get
            {
                return captureCursor && !IsPaused && Cursor.lockState == CursorLockMode.Locked && !CapturedCursorThisFrame;
            }
        }

        public event Action<bool> PauseChanged;

        private void Awake()
        {
            settingsUI = GetComponentInChildren<TrainingSettingsUI>();
            InputBindings.Load();
            MouseCmPer360 = AimSensitivity.SanitizeCmPer360(
                PlayerPrefs.GetFloat(MouseSensitivityKey, AimSensitivity.DefaultCmPer360));
            MovementSpeed = GameSettings.SanitizeMovementSpeed(
                PlayerPrefs.GetFloat(MovementSpeedKey, GameSettings.DefaultMovementSpeed));
            CountsPerCentimeter = AimSensitivity.SanitizeCountsPerCentimeter(
                PlayerPrefs.GetFloat(CountsPerCentimeterKey, AimSensitivity.CountsPerCentimeter));
            FieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(FieldOfViewKey, 60f), 45f, 100f);
            MasterVolume = Mathf.Clamp(PlayerPrefs.GetFloat(MasterVolumeKey, 1f), 0f, 1f);
            CrosshairSize = Mathf.Clamp(PlayerPrefs.GetFloat(CrosshairSizeKey, 8f), 2f, 24f);
            CrosshairColorIndex = Mathf.Clamp(PlayerPrefs.GetInt(CrosshairColorKey, 0), 0, 3);
            SettingsVersion = PlayerPrefs.GetInt(SettingsVersionKey, 1);
            CurrentQuality = (QualityPreset)Mathf.Clamp(PlayerPrefs.GetInt(QualityPresetKey, (int)QualityPreset.High), 0, 2);
            targetFrameRate = QualityPresetController.SanitizeFrameRate(PlayerPrefs.GetInt(FrameRateKey, targetFrameRate));
            GunVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(GunVolumeKey, 1f));
            HitVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(HitVolumeKey, 1f));
            MechanicalVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MechanicalVolumeKey, 1f));
            FootstepVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(FootstepVolumeKey, 1f));
            EnvironmentVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EnvironmentVolumeKey, 1f));
            ReducedFlashes = PlayerPrefs.GetInt(ReducedFlashesKey, 0) != 0;
            ReducedSway = PlayerPrefs.GetInt(ReducedSwayKey, 0) != 0;
            ReducedRecoilVisual = PlayerPrefs.GetInt(ReducedRecoilKey, 0) != 0;
            LeftHandedView = PlayerPrefs.GetInt(LeftHandedKey, 0) != 0;
            QualityPresetController.Apply(CurrentQuality, targetFrameRate);
            SettingsVersion = 2;
            Application.targetFrameRate = Mathf.Max(30, targetFrameRate);
            initialized = true;

            if (captureCursor)
            {
                SetPaused(false);
            }
            else
            {
                IsPaused = false;
                ReleaseCursor();
            }
        }

        private void Update()
        {
            CapturedCursorThisFrame = false;
            if (!captureCursor)
            {
                return;
            }

            if (Input.GetKeyDown(InputBindings.GetKey(InputAction.Settings)))
            {
                if (showSettings)
                {
                    Resume();
                }
                else
                {
                    PauseAndShowSettings();
                }
            }

            if (!IsPaused && Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
            {
                CaptureCursor();
                CapturedCursorThisFrame = true;
            }
        }

        public void ToggleSettings()
        {
            if (showSettings)
            {
                Resume();
            }
            else
            {
                PauseAndShowSettings();
            }
        }

        public void Resume()
        {
            showSettings = false;
            SetPaused(false);
            SaveSettings();
        }

        public void SaveSettings()
        {
            if (!initialized)
            {
                return;
            }

            PlayerPrefs.SetFloat(MouseSensitivityKey, MouseCmPer360);
            PlayerPrefs.SetFloat(CountsPerCentimeterKey, CountsPerCentimeter);
            PlayerPrefs.SetFloat(MovementSpeedKey, MovementSpeed);
            PlayerPrefs.SetFloat(FieldOfViewKey, FieldOfView);
            PlayerPrefs.SetFloat(MasterVolumeKey, MasterVolume);
            PlayerPrefs.SetFloat(CrosshairSizeKey, CrosshairSize);
            PlayerPrefs.SetInt(CrosshairColorKey, CrosshairColorIndex);
            PlayerPrefs.SetInt(SettingsVersionKey, 2);
            PlayerPrefs.SetInt(QualityPresetKey, (int)CurrentQuality);
            PlayerPrefs.SetInt(FrameRateKey, targetFrameRate);
            PlayerPrefs.SetFloat(GunVolumeKey, GunVolume);
            PlayerPrefs.SetFloat(HitVolumeKey, HitVolume);
            PlayerPrefs.SetFloat(MechanicalVolumeKey, MechanicalVolume);
            PlayerPrefs.SetFloat(FootstepVolumeKey, FootstepVolume);
            PlayerPrefs.SetFloat(EnvironmentVolumeKey, EnvironmentVolume);
            PlayerPrefs.SetInt(ReducedFlashesKey, ReducedFlashes ? 1 : 0);
            PlayerPrefs.SetInt(ReducedSwayKey, ReducedSway ? 1 : 0);
            PlayerPrefs.SetInt(ReducedRecoilKey, ReducedRecoilVisual ? 1 : 0);
            PlayerPrefs.SetInt(LeftHandedKey, LeftHandedView ? 1 : 0);
            PlayerPrefs.Save();
            InputBindings.Save();
        }

        private void PauseAndShowSettings()
        {
            showSettings = true;
            SetPaused(captureCursor);
            SaveSettings();
        }

        public void SetPaused(bool paused)
        {
            if (!captureCursor)
            {
                IsPaused = false;
                ReleaseCursor();
                return;
            }

            bool changed = IsPaused != paused;
            IsPaused = paused;
            if (paused)
            {
                ReleaseCursor();
            }
            else
            {
                CaptureCursor();
            }

            if (changed && PauseChanged != null)
            {
                PauseChanged(paused);
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && captureCursor)
            {
                PauseAndShowSettings();
            }
        }

        private void OnDisable()
        {
            SaveSettings();
            if (captureCursor)
            {
                ReleaseCursor();
            }
        }

        private void OnGUI()
        {
            if (settingsUI != null || !showSettings)
            {
                return;
            }

            const float width = 460f;
            const float height = 520f;
            GUI.BeginGroup(new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height));
            GUI.Box(new Rect(0f, 0f, width, height), "Practice Settings");
            if (GUI.Button(new Rect(24f, 10f, 190f, 26f), "General")) keyTab = false;
            if (GUI.Button(new Rect(246f, 10f, 190f, 26f), "Keys")) keyTab = true;
            if (keyTab) DrawKeySettings();
            else DrawGeneralSettings();
            GUI.EndGroup();
        }

        private void DrawGeneralSettings()
        {
            DrawSlider("cm per 360", MouseCmPer360, AimSensitivity.MinimumCmPer360, AimSensitivity.MaximumCmPer360, 50f, "0.0");
            MouseCmPer360 = ReadSliderValue;
            DrawSlider("counts/cm", CountsPerCentimeter, AimSensitivity.MinimumCountsPerCentimeter, AimSensitivity.MaximumCountsPerCentimeter, 100f, "0");
            CountsPerCentimeter = ReadSliderValue;
            DrawSlider("Movement speed", MovementSpeed, GameSettings.MinimumMovementSpeed, GameSettings.MaximumMovementSpeed, 150f, "0.0");
            MovementSpeed = ReadSliderValue;
            DrawSlider("Field of view", FieldOfView, 45f, 100f, 200f, "0");
            FieldOfView = ReadSliderValue;
            DrawSlider("Master volume", MasterVolume, 0f, 1f, 250f, "0%");
            MasterVolume = ReadSliderValue;
            DrawSlider("Crosshair size", CrosshairSize, 2f, 24f, 300f, "0");
            CrosshairSize = ReadSliderValue;
            string colorName = CrosshairColorIndex == 1 ? "Green" : CrosshairColorIndex == 2 ? "Cyan" : CrosshairColorIndex == 3 ? "White" : "Red";
            if (GUI.Button(new Rect(246f, 350f, 190f, 28f), "Crosshair: " + colorName))
            {
                CrosshairColorIndex = (CrosshairColorIndex + 1) % 4;
                SaveSettings();
            }

            if (GUI.Button(new Rect(24f, 456f, 190f, 42f), "Reset defaults"))
            {
                MouseCmPer360 = AimSensitivity.DefaultCmPer360;
                CountsPerCentimeter = AimSensitivity.CountsPerCentimeter;
                MovementSpeed = GameSettings.DefaultMovementSpeed;
                FieldOfView = 60f;
                MasterVolume = 1f;
                CrosshairSize = 8f;
                CrosshairColorIndex = 0;
                InputBindings.ResetToDefaults();
                SaveSettings();
            }

            if (GUI.Button(new Rect(246f, 456f, 190f, 42f), captureCursor ? "Resume" : "Close"))
            {
                Resume();
            }
        }

        private float ReadSliderValue;

        private void DrawSlider(string label, float value, float minimum, float maximum, float y, string format)
        {
            GUI.Label(new Rect(24f, y, 210f, 24f), label);
            ReadSliderValue = GUI.HorizontalSlider(new Rect(246f, y + 6f, 190f, 24f), value, minimum, maximum);
            GUI.Label(new Rect(24f, y + 24f, 410f, 24f), label + ": " + ReadSliderValue.ToString(format));
        }

        private void DrawKeySettings()
        {
            if (rebindAction.HasValue && Event.current.type == EventType.KeyDown)
            {
                InputBindings.SetKey(rebindAction.Value, Event.current.keyCode);
                rebindAction = null;
                InputBindings.Save();
                Event.current.Use();
            }

            for (int i = 0; i < RebindableActions.Length; i++)
            {
                InputAction action = RebindableActions[i];
                int column = i % 2;
                int row = i / 2;
                string label = rebindAction == action ? "Press key..." : action + ": " + InputBindings.GetKey(action);
                if (GUI.Button(new Rect(24f + column * 222f, 52f + row * 45f, 200f, 40f), label))
                {
                    rebindAction = action;
                }
            }

            GUI.Label(new Rect(24f, 400f, 410f, 28f), rebindAction.HasValue
                ? "Press a key to assign it."
                : "Select an action, then press a key.");
            if (GUI.Button(new Rect(24f, 456f, 190f, 42f), "Reset keys"))
            {
                InputBindings.ResetToDefaults();
                InputBindings.Save();
            }

            if (GUI.Button(new Rect(246f, 456f, 190f, 42f), captureCursor ? "Resume" : "Close"))
            {
                Resume();
            }
        }

        private static void CaptureCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void ReleaseCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
