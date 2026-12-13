using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine;

namespace FpsPractice.Tests.PlayMode
{
    public sealed class TrainingHistoryTests
    {
        private GameObject host;

        [TearDown]
        public void TearDown()
        {
            if (host != null) Object.DestroyImmediate(host);
            TrainingHistoryStore.Clear();
        }

        [UnityTest]
        public IEnumerator RepeatedSummary_UpdatesRecordWithoutDuplicating()
        {
            TrainingHistoryStore.Clear();
            host = new GameObject("Training History Test");
            host.SetActive(false);
            PracticeSession session = host.AddComponent<PracticeSession>();
            session.PersistenceEnabled = false;
            host.SetActive(true);
            yield return null;
            Assert.AreEqual(0, TrainingHistoryStore.Records.Count);

            session.RegisterShot(true);
            session.ToggleSummary();
            session.ToggleSummary();
            session.RegisterShot(true);
            session.ToggleSummary();

            Assert.AreEqual(1, TrainingHistoryStore.Records.Count);
            Assert.AreEqual(2, TrainingHistoryStore.Records[0].shots);
            Assert.AreEqual(2, TrainingHistoryStore.Records[0].hits);
            session.ClearHistory();
            Assert.AreEqual(0, TrainingHistoryStore.Records.Count);
        }
    }
}
