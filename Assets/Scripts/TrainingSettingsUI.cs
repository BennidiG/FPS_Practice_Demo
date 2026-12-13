using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FpsPractice
{
    [DisallowMultipleComponent]
    public sealed class TrainingSettingsUI : MonoBehaviour
    {
        private sealed class SliderBinding
        {
            public string Name;
            public Slider Slider;
            public Text ValueText;
            public Func<float> Getter;
            public string Format;
        }

        [SerializeField] private Font font;
        private Initialization settings;
        private GameObject canvasRoot;
        private GameObject settingsPanel;
        private GameObject generalPanel;
        private GameObject keysPanel;
        private GameObject audioPanel;
        private bool keyTab;
        private bool audioTab;
        private bool lastVisible;
        private bool updating;
        private float refreshTimer;
        private InputAction? rebindAction;
        private readonly List<SliderBinding> sliderBindings = new List<SliderBinding>();
        private readonly List<Button> keyButtons = new List<Button>();
        private readonly List<InputAction> keyActions = new List<InputAction>();
        private Text colorButtonText;
        private Text frameRateButtonText;
        private Text qualityButtonText;
        private Text comfortButtonText;
        private Text handedButtonText;
        private Text keyHintText;
        private string bindingMessage = string.Empty;
        public Button GeneralTabButton { get; private set; }
        public Button AudioTabButton { get; private set; }
        public Button KeysTabButton { get; private set; }
        public Button FrameRateButton { get; private set; }
        public Button QualityButton { get; private set; }
        public Button ComfortButton { get; private set; }
        public Button HandedButton { get; private set; }

        public GameObject SettingsPanel { get { return settingsPanel; } }
        public int SliderCount { get { return sliderBindings.Count; } }
        public int KeyButtonCount { get { return keyButtons.Count; } }
        public GameObject AudioPanel { get { return audioPanel; } }
        public Slider GetSliderAt(int index)
        {
            return index >= 0 && index < sliderBindings.Count ? sliderBindings[index].Slider : null;
        }

        private static readonly InputAction[] Actions = {
            InputAction.Jump, InputAction.Sprint, InputAction.Crouch, InputAction.Reload,
            InputAction.Inspect, InputAction.NextScenario, InputAction.ResetTraining, InputAction.Summary,
            InputAction.Performance, InputAction.Settings, InputAction.NextWeapon, InputAction.PreviousWeapon,
            InputAction.QualityPreset, InputAction.ClearHistory, InputAction.UiPage
        };

        private void Awake()
        {
            settings = GetComponentInParent<Initialization>();
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCanvas();
            settingsPanel.SetActive(false);
        }

        private void Update()
        {
            if (settings == null || settingsPanel == null) return;
            bool visible = settings.SettingsVisible;
            if (visible != lastVisible)
            {
                lastVisible = visible;
                settingsPanel.SetActive(visible);
            }

            if (!visible) return;
            if (rebindAction.HasValue)
            {
                foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
                {
                    if (Input.GetKeyDown(key))
                    {
                        InputAction conflict;
                        if (InputBindings.TrySetKey(rebindAction.Value, key, out conflict))
                        {
                            rebindAction = null;
                            bindingMessage = "Binding saved.";
                            InputBindings.Save();
                        }
                        else
                        {
                            bindingMessage = key + " is already assigned to " + conflict + ".";
                        }
                        break;
                    }
                }
            }

            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer <= 0f)
            {
                refreshTimer = 0.2f;
                RefreshValues();
            }
        }

        private void BuildCanvas()
        {
            canvasRoot = new GameObject("Training Settings Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(transform, false);
            canvasRoot.hideFlags = HideFlags.DontSave;
            Canvas canvas = canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            settingsPanel = CreatePanel("Settings Panel", canvasRoot.transform, new Vector2(460f, 580f), Vector2.zero,
                new Color(0.025f, 0.04f, 0.065f, 0.96f));
            generalPanel = CreatePanel("General Tab", settingsPanel.transform, new Vector2(460f, 580f), Vector2.zero, Color.clear);
            keysPanel = CreatePanel("Keys Tab", settingsPanel.transform, new Vector2(460f, 580f), Vector2.zero, Color.clear);
            audioPanel = CreatePanel("Audio Tab", settingsPanel.transform, new Vector2(460f, 580f), Vector2.zero, Color.clear);
            CreateText(settingsPanel.transform, "Practice Settings", new Vector2(24f, -12f), new Vector2(410f, 28f), 22, true);
            GeneralTabButton = CreateButton(settingsPanel.transform, "General", new Vector2(24f, -48f), new Vector2(130f, 28f), delegate { audioTab = false; keyTab = false; RefreshTab(); });
            AudioTabButton = CreateButton(settingsPanel.transform, "Audio", new Vector2(166f, -48f), new Vector2(130f, 28f), delegate { audioTab = true; keyTab = false; RefreshTab(); });
            KeysTabButton = CreateButton(settingsPanel.transform, "Keys", new Vector2(308f, -48f), new Vector2(130f, 28f), delegate { audioTab = false; keyTab = true; RefreshTab(); });

            CreateSlider("cm per 360", 50f, AimSensitivity.MinimumCmPer360, AimSensitivity.MaximumCmPer360,
                () => settings.MouseCmPer360, value => settings.SetMouseCmPer360(value), "0.0");
            CreateSlider("counts/cm", 100f, AimSensitivity.MinimumCountsPerCentimeter, AimSensitivity.MaximumCountsPerCentimeter,
                () => settings.CountsPerCentimeter, value => settings.SetCountsPerCentimeter(value), "0");
            CreateSlider("Movement speed", 150f, GameSettings.MinimumMovementSpeed, GameSettings.MaximumMovementSpeed,
                () => settings.MovementSpeed, value => settings.SetMovementSpeed(value), "0.0");
            CreateSlider("Field of view", 200f, 45f, 100f,
                () => settings.FieldOfView, value => settings.SetFieldOfView(value), "0");
            CreateSlider("Master volume", 250f, 0f, 1f,
                () => settings.MasterVolume, value => settings.SetMasterVolume(value), "0%");
            CreateSlider("Crosshair size", 300f, 2f, 24f,
                () => settings.CrosshairSize, value => settings.SetCrosshairSize(value), "0");

            Button colorButton = CreateButton(generalPanel.transform, "Crosshair color", new Vector2(246f, -350f), new Vector2(190f, 28f), delegate
            {
                settings.CycleCrosshairColor();
                RefreshValues();
            });
            colorButtonText = colorButton.GetComponentInChildren<Text>();
            FrameRateButton = CreateButton(generalPanel.transform, "FPS", new Vector2(24f, -350f), new Vector2(190f, 28f), delegate
            {
                settings.CycleFrameRate();
                RefreshValues();
            });
            frameRateButtonText = FrameRateButton.GetComponentInChildren<Text>();
            QualityButton = CreateButton(generalPanel.transform, "QUALITY", new Vector2(24f, -400f), new Vector2(190f, 28f), delegate
            {
                settings.CycleQualityPreset();
                RefreshValues();
            });
            qualityButtonText = QualityButton.GetComponentInChildren<Text>();
            ComfortButton = CreateButton(generalPanel.transform, "Comfort", new Vector2(246f, -400f), new Vector2(190f, 28f), delegate
            {
                settings.SetComfortMode(!settings.ComfortMode);
                RefreshValues();
            });
            comfortButtonText = ComfortButton.GetComponentInChildren<Text>();
            HandedButton = CreateButton(generalPanel.transform, "Hand", new Vector2(246f, -456f), new Vector2(190f, 42f), delegate
            {
                settings.SetLeftHandedView(!settings.LeftHandedView);
                RefreshValues();
            });
            handedButtonText = HandedButton.GetComponentInChildren<Text>();
            CreateButton(generalPanel.transform, "Reset defaults", new Vector2(24f, -456f), new Vector2(190f, 42f), delegate
            {
                settings.ResetSettingsToDefaults();
                RefreshValues();
            });
            CreateButton(generalPanel.transform, "Resume", new Vector2(246f, -510f), new Vector2(190f, 42f), delegate { settings.Resume(); });

            CreateAudioControls();

            for (int i = 0; i < Actions.Length; i++)
            {
                InputAction action = Actions[i];
                int column = i % 2;
                int row = i / 2;
                Button button = CreateButton(keysPanel.transform, action.ToString(), new Vector2(24f + column * 222f, -52f - row * 45f), new Vector2(200f, 40f), delegate
                {
                    rebindAction = action;
                    bindingMessage = string.Empty;
                    RefreshValues();
                });
                keyButtons.Add(button);
                keyActions.Add(action);
            }

            keyHintText = CreateText(keysPanel.transform, "Select an action, then press a key.", new Vector2(24f, -400f), new Vector2(410f, 28f), 16, false);
            CreateButton(keysPanel.transform, "Reset keys", new Vector2(24f, -456f), new Vector2(190f, 42f), delegate
            {
                InputBindings.ResetToDefaults();
                InputBindings.Save();
                RefreshValues();
            });
            CreateButton(keysPanel.transform, "Resume", new Vector2(246f, -456f), new Vector2(190f, 42f), delegate { settings.Resume(); });
            RefreshTab();
            RefreshValues();
        }

        private void CreateAudioControls()
        {
            CreateSlider("Gun volume", 60f, 0f, 1f, () => settings.GunVolume, value => settings.SetVolume(AudioMixChannel.Gun, value), "0%", audioPanel.transform);
            CreateSlider("Hit volume", 110f, 0f, 1f, () => settings.HitVolume, value => settings.SetVolume(AudioMixChannel.Hit, value), "0%", audioPanel.transform);
            CreateSlider("Mechanical volume", 160f, 0f, 1f, () => settings.MechanicalVolume, value => settings.SetVolume(AudioMixChannel.Mechanical, value), "0%", audioPanel.transform);
            CreateSlider("Footstep volume", 210f, 0f, 1f, () => settings.FootstepVolume, value => settings.SetVolume(AudioMixChannel.Footstep, value), "0%", audioPanel.transform);
            CreateSlider("Environment volume", 260f, 0f, 1f, () => settings.EnvironmentVolume, value => settings.SetVolume(AudioMixChannel.Environment, value), "0%", audioPanel.transform);
            CreateText(audioPanel.transform, "Voice limits: gun 6 | mechanical/hit/environment 4 | footsteps 2", new Vector2(24f, -320f), new Vector2(410f, 50f), 16, false);
            CreateButton(audioPanel.transform, "Reset audio", new Vector2(24f, -456f), new Vector2(190f, 42f), delegate
            {
                settings.ResetAudioSettings();
                RefreshValues();
            });
            CreateButton(audioPanel.transform, "Resume", new Vector2(246f, -456f), new Vector2(190f, 42f), delegate { settings.Resume(); });
        }

        private void RefreshTab()
        {
            if (generalPanel == null || keysPanel == null || audioPanel == null) return;
            generalPanel.SetActive(!keyTab && !audioTab);
            keysPanel.SetActive(keyTab && !audioTab);
            audioPanel.SetActive(audioTab && !keyTab);
        }

        private void RefreshValues()
        {
            updating = true;
            for (int i = 0; i < sliderBindings.Count; i++)
            {
                SliderBinding binding = sliderBindings[i];
                float value = binding.Getter();
                if (Mathf.Abs(binding.Slider.value - value) > 0.0001f) binding.Slider.value = value;
                binding.ValueText.text = binding.Name + ": " + value.ToString(binding.Format);
            }
            updating = false;

            if (colorButtonText != null)
            {
                string colorName = settings.CrosshairColorIndex == 1 ? "Green" : settings.CrosshairColorIndex == 2 ? "Cyan" : settings.CrosshairColorIndex == 3 ? "White" : "Red";
                colorButtonText.text = "Crosshair: " + colorName;
            }

            if (frameRateButtonText != null) frameRateButtonText.text = "FPS " + settings.FrameRateLimit;
            if (qualityButtonText != null) qualityButtonText.text = "QUALITY " + settings.CurrentQuality;
            if (comfortButtonText != null) comfortButtonText.text = settings.ComfortMode ? "Comfort: On" : "Comfort: Off";
            if (handedButtonText != null) handedButtonText.text = settings.LeftHandedView ? "Hand: Left" : "Hand: Right";

            for (int i = 0; i < keyButtons.Count; i++)
            {
                Text text = keyButtons[i].GetComponentInChildren<Text>();
                text.text = rebindAction == keyActions[i] ? "Press key..." : keyActions[i] + ": " + InputBindings.GetKey(keyActions[i]);
            }

            if (keyHintText != null)
            {
                keyHintText.text = !string.IsNullOrEmpty(bindingMessage)
                    ? bindingMessage
                    : rebindAction.HasValue ? "Press a key to assign it." : "Select an action, then press a key.";
            }
        }

        private void CreateSlider(string label, float y, float minimum, float maximum, Func<float> getter, Action<float> setter, string format, Transform parent = null)
        {
            Transform targetParent = parent != null ? parent : generalPanel.transform;
            CreateText(targetParent, label, new Vector2(24f, -y), new Vector2(210f, 24f), 18, false);
            GameObject sliderObject = new GameObject(label + " Slider", typeof(RectTransform), typeof(Image), typeof(Slider));
            sliderObject.transform.SetParent(targetParent, false);
            SetRect(sliderObject.GetComponent<RectTransform>(), new Vector2(246f, -y - 6f), new Vector2(190f, 24f));
            Image background = sliderObject.GetComponent<Image>();
            background.color = new Color(0.07f, 0.13f, 0.19f, 1f);
            Slider slider = sliderObject.GetComponent<Slider>();
            slider.minValue = minimum;
            slider.maxValue = maximum;
            slider.value = getter();

            GameObject handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(sliderObject.transform, false);
            Image handleImage = handle.GetComponent<Image>();
            handleImage.color = new Color(0.2f, 0.85f, 0.9f, 1f);
            SetRect(handle.GetComponent<RectTransform>(), Vector2.zero, new Vector2(14f, 24f));
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handleImage;
            Text valueText = CreateText(targetParent, label, new Vector2(24f, -y - 24f), new Vector2(410f, 24f), 16, false);
            SliderBinding binding = new SliderBinding { Name = label, Slider = slider, ValueText = valueText, Getter = getter, Format = format };
            sliderBindings.Add(binding);
            slider.onValueChanged.AddListener(delegate(float value)
            {
                if (!updating)
                {
                    setter(value);
                    RefreshValues();
                }
            });
        }

        private Text CreateText(Transform parent, string content, Vector2 position, Vector2 size, int fontSize, bool bold)
        {
            GameObject textObject = new GameObject("Text " + content, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            SetRect(textObject.GetComponent<RectTransform>(), position, size);
            Text text = textObject.GetComponent<Text>();
            text.text = content;
            text.font = font;
            text.fontSize = fontSize;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = new Color(0.93f, 0.97f, 1f, 1f);
            text.alignment = TextAnchor.UpperLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private Button CreateButton(Transform parent, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            GameObject buttonObject = new GameObject("Button " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            SetRect(buttonObject.GetComponent<RectTransform>(), position, size);
            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(0.07f, 0.13f, 0.19f, 0.96f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            Text text = CreateText(buttonObject.transform, label, Vector2.zero, size, 16, false);
            text.alignment = TextAnchor.MiddleCenter;
            return button;
        }

        private GameObject CreatePanel(string name, Transform parent, Vector2 size, Vector2 position, Color color)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = panel.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;
            return panel;
        }

        private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void OnDestroy()
        {
            if (canvasRoot != null) Destroy(canvasRoot);
        }
    }
}
