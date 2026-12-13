using UnityEngine;
using FpsPractice.Models;

namespace FpsPractice
{
    public enum WeaponAnimationState
    {
        Idle,
        Move,
        ADS,
        Fire,
        Reload,
        Equip,
        Inspect
    }

    [DisallowMultipleComponent]
    public sealed class FirstPersonRig : MonoBehaviour
    {
        private Transform leftHand;
        private Transform rightHand;
        private WeaponModelKind kind;

        public int HandCount { get; private set; }
        public bool IsBuilt { get; private set; }
        public WeaponAnimationState CurrentState { get; private set; }

        public void Build(WeaponModelKind weaponKind, Material[] materials)
        {
            if (IsBuilt || materials == null || materials.Length < 3)
            {
                return;
            }

            kind = weaponKind;
            leftHand = CreateHand("Left Hand", true, materials);
            rightHand = CreateHand("Right Hand", false, materials);
            HandCount = 2;
            IsBuilt = true;
        }

        public void UpdatePose(WeaponAnimationState state, float reloadProgress, float equipProgress,
            float adsBlend, float time, float deltaTime)
        {
            if (!IsBuilt)
            {
                return;
            }

            CurrentState = state;
            Vector3 right = kind == WeaponModelKind.Rifle
                ? new Vector3(0.035f, -0.105f, -0.13f)
                : new Vector3(0.025f, -0.135f, -0.08f);
            Vector3 left = kind == WeaponModelKind.Rifle
                ? new Vector3(-0.035f, -0.065f, 0.22f)
                : new Vector3(-0.035f, -0.135f, -0.035f);

            float reload = state == WeaponAnimationState.Reload ? Mathf.Sin(reloadProgress * Mathf.PI) : 0f;
            float equip = state == WeaponAnimationState.Equip ? 1f - equipProgress : 0f;
            float fire = state == WeaponAnimationState.Fire ? 1f : 0f;
            float inspect = state == WeaponAnimationState.Inspect ? 1f : 0f;
            float move = state == WeaponAnimationState.Move ? 1f : 0f;

            right += Vector3.down * (reload * 0.035f + equip * 0.12f) + Vector3.back * (reload * 0.025f + fire * 0.008f);
            left += new Vector3(-0.015f * reload, -0.055f * reload - equip * 0.12f, -0.06f * reload);
            right.y += adsBlend * 0.018f + inspect * 0.035f + Mathf.Sin(time * 8f) * 0.004f * move;
            left.y += adsBlend * 0.014f + inspect * 0.02f + Mathf.Cos(time * 8f) * 0.004f * move;
            right.z += inspect * -0.035f;
            left.z += inspect * -0.025f;

            float blend = 1f - Mathf.Exp(-18f * deltaTime);
            rightHand.localPosition = Vector3.Lerp(rightHand.localPosition, right, blend);
            leftHand.localPosition = Vector3.Lerp(leftHand.localPosition, left, blend);
            rightHand.localRotation = Quaternion.Euler(-reload * 12f - inspect * 10f, -inspect * 15f, -reload * 18f);
            leftHand.localRotation = Quaternion.Euler(reload * 18f + inspect * 8f, inspect * 12f, reload * 14f);
        }

        private Transform CreateHand(string name, bool left, Material[] materials)
        {
            GameObject hand = new GameObject(name);
            hand.layer = 8;
            hand.transform.SetParent(transform, false);
            MeshFilter filter = hand.AddComponent<MeshFilter>();
            filter.sharedMesh = BuildHandMesh(left);
            MeshRenderer renderer = hand.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return hand.transform;
        }

        private static Mesh BuildHandMesh(bool left)
        {
            MeshBuilder builder = new MeshBuilder(3);
            float side = left ? -1f : 1f;
            builder.AddChamferBox(Vector3.zero, new Vector3(0.042f, 0.065f, 0.07f), 0.008f, 0);
            builder.AddChamferBox(new Vector3(0f, -0.065f, -0.005f), new Vector3(0.045f, 0.055f, 0.055f), 0.008f, 1);
            builder.AddChamferBox(new Vector3(0f, -0.11f, -0.01f), new Vector3(0.048f, 0.06f, 0.058f), 0.008f, 1);

            for (int i = 0; i < 4; i++)
            {
                float x = -0.017f + i * 0.011f;
                builder.AddChamferBox(new Vector3(x, 0.003f, 0.052f), new Vector3(0.008f, 0.032f, 0.014f), 0.003f, 0);
                builder.AddChamferBox(new Vector3(x, 0.004f, 0.060f), new Vector3(0.006f, 0.018f, 0.006f), 0.002f, 2);
            }

            builder.AddChamferBox(new Vector3(side * 0.028f, -0.008f, 0.012f), new Vector3(0.014f, 0.035f, 0.02f), 0.004f, 0);
            return builder.Build(left ? "LeftGlove" : "RightGlove");
        }
    }
}
