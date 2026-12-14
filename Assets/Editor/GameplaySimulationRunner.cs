using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FpsPractice.EditorTools
{
    public static class GameplaySimulationRunner
    {
        [MenuItem("FPS Practice/Run Gameplay Simulation")]
        public static void RunGameplaySimulation()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            GameObject driverObject = new GameObject("Gameplay Simulation Driver");
            GameplaySimulationDriver driver = driverObject.AddComponent<GameplaySimulationDriver>();
            driver.RunOnStart = true;
            driver.ExitEditorWhenDone = Environment.CommandLine.IndexOf("RunGameplaySimulation", StringComparison.OrdinalIgnoreCase) >= 0;
            EditorApplication.isPlaying = true;
        }
    }
}
