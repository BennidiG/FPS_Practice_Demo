using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FpsPractice.EditorTools
{
    public static class ProjectBuildPipeline
    {
        [MenuItem("FPS Practice/Build Windows 64-bit")]
        public static void BuildWindows64()
        {
            UpgradeSerializedSettings();
            SaveBuildScenes();
            string outputPath = Path.GetFullPath("Build/FPS_Practice_Demo/FPS_Practice_Demo.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = GetEnabledScenePaths(),
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException("Windows build failed: " + report.summary.result);
            }

            Debug.Log("Windows build succeeded: " + outputPath + " | " + report.summary.totalSize + " bytes");
        }

        private static string[] GetEnabledScenePaths()
        {
            EditorBuildSettingsScene[] configured = EditorBuildSettings.scenes;
            int count = 0;
            for (int i = 0; i < configured.Length; i++) if (configured[i].enabled) count++;
            string[] paths = new string[count];
            int index = 0;
            for (int i = 0; i < configured.Length; i++)
            {
                if (configured[i].enabled) paths[index++] = configured[i].path;
            }

            return paths;
        }

        private static void SaveBuildScenes()
        {
            Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
            foreach (EditorBuildSettingsScene configured in EditorBuildSettings.scenes)
            {
                if (!configured.enabled) continue;
                Scene scene = EditorSceneManager.OpenScene(configured.path, OpenSceneMode.Single);
                EditorSceneManager.SaveScene(scene, configured.path);
            }

            AssetDatabase.SaveAssets();
        }

        private static void UpgradeSerializedSettings()
        {
            string[] settingsPaths = {
                "ProjectSettings/DynamicsManager.asset",
                "ProjectSettings/Physics2DSettings.asset",
                "ProjectSettings/ProjectSettings.asset",
                "ProjectSettings/QualitySettings.asset",
                "ProjectSettings/TagManager.asset",
                "ProjectSettings/TimeManager.asset"
            };
            foreach (string path in settingsPaths)
            {
                UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
                if (assets == null) continue;
                foreach (UnityEngine.Object asset in assets)
                {
                    if (asset != null) EditorUtility.SetDirty(asset);
                }
            }

            AssetDatabase.SaveAssets();
            string[] textureGuids = AssetDatabase.FindAssets("t:Texture", new[] { "Assets/tiankonghe" });
            foreach (string guid in textureGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null)
                {
                    EditorUtility.SetDirty(importer);
                    AssetDatabase.WriteImportSettingsIfDirty(path);
                    importer.SaveAndReimport();
                }
            }

            AssetDatabase.Refresh();
        }
    }
}
