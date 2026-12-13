using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine;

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
            Assert.AreEqual(6, ui.SliderCount);
            Assert.AreEqual(13, ui.KeyButtonCount);
            Assert.IsFalse(ui.SettingsPanel.activeSelf);

            settings.ToggleSettings();
            yield return null;
            Assert.IsTrue(ui.SettingsPanel.activeSelf);
            settings.Resume();
            yield return null;
            Assert.IsFalse(ui.SettingsPanel.activeSelf);
        }
    }
}
