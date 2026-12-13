using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FpsPractice.Tests.PlayMode
{
    public sealed class TrainingSettingsUITests
    {
        private GameObject host;
        private Initialization settings;
        private TrainingSettingsUI ui;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Training Settings UI Test");
            settings = host.AddComponent<Initialization>();
            ui = host.AddComponent<TrainingSettingsUI>();
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) Object.DestroyImmediate(host);
        }

        [UnityTest]
        public IEnumerator SettingsUI_BuildsControlsAndTogglesVisibility()
        {
            Assert.NotNull(ui.SettingsPanel);
            Assert.AreEqual(11, ui.SliderCount);
            Assert.AreEqual(15, ui.KeyButtonCount);
            Assert.IsFalse(ui.SettingsPanel.activeSelf);

            settings.ToggleSettings();
            yield return null;
            Assert.IsTrue(ui.SettingsPanel.activeSelf);
            settings.Resume();
            yield return null;
            Assert.IsFalse(ui.SettingsPanel.activeSelf);
        }
        [UnityTest]
        public IEnumerator SettingsUI_ButtonClicksAndSliderEvents()
        {
            settings.ToggleSettings();
            yield return null;
            Click(ui.AudioTabButton);
            Assert.IsTrue(ui.AudioPanel.activeSelf);
            Slider gun = ui.GetSliderAt(6);
            gun.value = 0.35f;
            gun.onValueChanged.Invoke(gun.value);
            Assert.AreEqual(0.35f, settings.GunVolume, 0.001f);

            Click(ui.GeneralTabButton);
            Slider fov = ui.GetSliderAt(3);
            fov.value = 77f;
            fov.onValueChanged.Invoke(fov.value);
            Assert.AreEqual(77f, settings.FieldOfView, 0.001f);
            QualityPreset previousQuality = settings.CurrentQuality;
            Click(ui.QualityButton);
            Assert.AreNotEqual(previousQuality, settings.CurrentQuality);
            int previousFps = settings.FrameRateLimit;
            Click(ui.FrameRateButton);
            Assert.AreNotEqual(previousFps, settings.FrameRateLimit);
            Click(ui.ComfortButton);
            Assert.IsTrue(settings.ComfortMode);
            Click(ui.HandedButton);
            Assert.IsTrue(settings.LeftHandedView);
            Click(ui.KeysTabButton);
            Assert.IsFalse(ui.AudioPanel.activeSelf);
            settings.ResetSettingsToDefaults();
        }

        private static void Click(Button button)
        {
            PointerEventData data = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerClickHandler);
        }
    }
}
