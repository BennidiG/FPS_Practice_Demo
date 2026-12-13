using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine;

namespace FpsPractice.Tests.PlayMode
{
    public sealed class FirstPersonRigTests
    {
        private GameObject host;
        private WeaponView view;
        private Material[] materials;

        [SetUp]
        public void SetUp()
        {
            host = new GameObject("First Person Rig Test");
            host.SetActive(false);
            view = host.AddComponent<WeaponView>();
            materials = new Material[5];
            for (int i = 0; i < materials.Length; i++) materials[i] = new Material(Shader.Find("Standard"));
            view.ConfigureMaterials(materials);
            view.ConfigureArmMaterials(new[] { materials[0], materials[1], materials[2] });
            host.SetActive(true);
            view.SwitchTo(WeaponModelKind.Rifle);
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) Object.DestroyImmediate(host);
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] != null) Object.DestroyImmediate(materials[i]);
            }
        }

        [UnityTest]
        public IEnumerator Rig_CreatesHandsAndSynchronizesState()
        {
            yield return null;
            Assert.NotNull(view.ActiveRig);
            Assert.AreEqual(2, view.ActiveRig.HandCount);
            Assert.AreEqual(view.ActiveRig.transform, view.ActiveRig.transform.GetChild(0).parent);

            view.ActiveRig.UpdatePose(WeaponAnimationState.Reload, 0.5f, 1f, 0f, 1f, 0.02f);
            Assert.AreEqual(WeaponAnimationState.Reload, view.ActiveRig.CurrentState);
            view.ActiveRig.UpdatePose(WeaponAnimationState.ADS, 0f, 1f, 1f, 1f, 0.02f);
            Assert.AreEqual(WeaponAnimationState.ADS, view.ActiveRig.CurrentState);
        }
    }
}
