using System.IO;
using UnityEditor;
using UnityEngine;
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
            if (!Lightmapping.isRunning)
            {
                Lightmapping.Bake();
            }
        }

        private static void SaveMesh(Mesh mesh, string fileName)
        {
            string path = Root + "/" + fileName;
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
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
