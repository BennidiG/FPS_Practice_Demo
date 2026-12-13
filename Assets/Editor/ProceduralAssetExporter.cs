using System.IO;
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using FpsPractice.Models;

namespace FpsPractice.EditorTools
{
    public static class ProceduralAssetExporter
    {
        private const string Root = "Assets/Generated/Models";

        [MenuItem("FPS Practice/Export Procedural Meshes")]
        public static void ExportMeshes()
        {
            EnsureFolders();
            SaveMesh(WeaponModelFactory.BuildRifle(), "VanguardRifle.asset");
            SaveMesh(WeaponModelFactory.BuildSidearm(), "PrecisionSidearm.asset");
            SaveMesh(TargetModelFactory.BuildTarget(), "TargetVisual.asset");
            SaveMesh(TargetModelFactory.BuildCollisionTarget(), "TargetCollision.asset");
            SaveMesh(RangeModelFactory.Build(), "ModernRange.asset");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Procedural meshes exported to " + Root);
        }

        [MenuItem("FPS Practice/Bake Range Lighting")]
        public static void BakeRangeLighting()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            if (Lightmapping.isRunning)
            {
                throw new InvalidOperationException("Lightmapping is already running.");
            }

            Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
            Lightmapping.Bake();
            EditorSceneManager.SaveScene(scene, scene.path);
            AssetDatabase.SaveAssets();
            Debug.Log("Range lighting bake completed. Lightmaps: " + LightmapSettings.lightmaps.Length);
        }

        [MenuItem("FPS Practice/Validate Range Lighting")]
        public static void ValidateRangeLighting()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            int lightmapCount = LightmapSettings.lightmaps.Length;
            if (lightmapCount == 0)
            {
                throw new InvalidOperationException("No baked lightmaps were produced.");
            }

            int bakedProbeCount = 0;
            ReflectionProbe[] probes = UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None);
            foreach (ReflectionProbe probe in probes)
            {
                if (probe.bakedTexture != null) bakedProbeCount++;
            }

            if (bakedProbeCount == 0)
            {
                throw new InvalidOperationException("No baked reflection probe was produced.");
            }

            Debug.Log("Range lighting validation passed. Lightmaps: " + lightmapCount + ", baked reflection probes: " + bakedProbeCount);
        }

        private static void SaveMesh(Mesh mesh, string fileName)
        {
            string path = Root + "/" + fileName;
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
            if (!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets/Generated", "Models");
        }
    }
}
