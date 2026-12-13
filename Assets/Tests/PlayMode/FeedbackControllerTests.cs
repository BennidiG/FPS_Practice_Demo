using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FpsPractice.Tests.PlayMode
{
    public sealed class FeedbackControllerTests
    {
        private GameObject host;
        private Initialization settings;
        private FeedbackController feedback;
        private readonly List<AudioClip> clips = new List<AudioClip>();

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("Feedback Voice Pool Test");
            settings = host.AddComponent<Initialization>();
            feedback = host.AddComponent<FeedbackController>();
            AssignClip("rifleShot");
            AssignClip("sidearmShot");
            AssignClip("footstep");
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) Object.DestroyImmediate(host);
            for (int i = 0; i < clips.Count; i++) if (clips[i] != null) Object.DestroyImmediate(clips[i]);
            clips.Clear();
        }

        [UnityTest]
        public IEnumerator VoicePool_LimitsChannelsAndPausesAudio()
        {
            Assert.AreEqual(8, feedback.VoicePoolSize);
            for (int i = 0; i < 20; i++) feedback.PlayShot(WeaponModelKind.Rifle);
            Assert.LessOrEqual(feedback.GetActiveVoiceCount(AudioMixChannel.Gun), 6);
            for (int i = 0; i < 8; i++) feedback.PlayFootstep();
            Assert.LessOrEqual(feedback.GetActiveVoiceCount(AudioMixChannel.Footstep), 2);
            Assert.LessOrEqual(feedback.ActiveVoiceCount, feedback.VoicePoolSize);

            settings.SetPaused(true);
            yield return null;
            Assert.AreEqual(0, feedback.ActiveVoiceCount);
            settings.SetPaused(false);
            yield return null;
            Assert.Greater(feedback.ActiveVoiceCount, 0);
        }

        private void AssignClip(string fieldName)
        {
            AudioClip clip = AudioClip.Create(fieldName, 44100, 1, 44100, false);
            clips.Add(clip);
            FieldInfo field = typeof(FeedbackController).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(feedback, clip);
        }
    }
}
