using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FpsPractice
{
    public sealed class GameplaySimulationBootstrap : MonoBehaviour
    {
        private void Start()
        {
            if (Environment.CommandLine.IndexOf("-simulate", StringComparison.OrdinalIgnoreCase) < 0 &&
                Environment.CommandLine.IndexOf("-input-sim", StringComparison.OrdinalIgnoreCase) < 0 &&
                Environment.CommandLine.IndexOf("-stress", StringComparison.OrdinalIgnoreCase) < 0)
            {
                enabled = false;
                return;
            }

            SceneManager.LoadScene("SampleScene");
        }
    }
}
