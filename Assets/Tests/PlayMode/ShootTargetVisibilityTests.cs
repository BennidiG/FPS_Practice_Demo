using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace FpsPractice.Tests.PlayMode
{
    public sealed class ShootTargetVisibilityTests
    {
        private GameObject targetObject;
        private GameObject cameraObject;

        [TearDown]
        public void TearDown()
        {
            if (targetObject != null) Object.DestroyImmediate(targetObject);
            if (cameraObject != null) Object.DestroyImmediate(cameraObject);
        }

        [UnityTest]
        public IEnumerator RenderedTarget_AssignsVisibleTimeOnce()
        {
            if (Application.isBatchMode)
            {
                Assert.Ignore("This assertion requires a rendering frame and is covered by graphical simulation.");
            }

            cameraObject = new GameObject("Visibility Test Camera");
            cameraObject.transform.position = new Vector3(0f, 0f, -5f);
            cameraObject.AddComponent<Camera>();
            targetObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            targetObject.transform.position = Vector3.zero;
            ShootTarget target = targetObject.AddComponent<ShootTarget>();
            target.ConfigureForSpawn(100f, 0f);

            yield return null;
            yield return null;
            Assert.IsTrue(target.MarkVisibleIfRendered(0.25f));
            Assert.IsTrue(target.HasVisibleTime);
            Assert.AreEqual(0.25f, target.SpawnTime, 0.0001f);
            target.MarkVisibleIfRendered(1f);
            Assert.AreEqual(0.25f, target.SpawnTime, 0.0001f);
        }
    }
}
