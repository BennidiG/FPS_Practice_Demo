using UnityEngine;

namespace FpsPractice
{
    public enum QualityPreset
    {
        Low,
        Medium,
        High
    }

    public static class QualityPresetController
    {
        public static int SanitizeFrameRate(int value)
        {
            int[] allowed = { 60, 120, 144, 240 };
            int closest = allowed[0];
            int distance = System.Math.Abs(value - closest);
            for (int i = 1; i < allowed.Length; i++)
            {
                int candidateDistance = System.Math.Abs(value - allowed[i]);
                if (candidateDistance < distance)
                {
                    closest = allowed[i];
                    distance = candidateDistance;
                }
            }

            return closest;
        }

        public static int NextFrameRate(int current)
        {
            if (current < 120) return 120;
            if (current < 144) return 144;
            if (current < 240) return 240;
            return 60;
        }

        public static QualityPreset NextPreset(QualityPreset current)
        {
            return current == QualityPreset.High ? QualityPreset.Low : current + 1;
        }

        public static void Apply(QualityPreset preset, int frameRate)
        {
            QualitySettings.SetQualityLevel(preset == QualityPreset.Low ? 1 : preset == QualityPreset.Medium ? 3 : 4, true);
            QualitySettings.vSyncCount = 0;
            switch (preset)
            {
                case QualityPreset.Low:
                    QualitySettings.pixelLightCount = 1;
                    QualitySettings.shadowDistance = 25f;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.globalTextureMipmapLimit = 1;
                    QualitySettings.realtimeReflectionProbes = false;
                    break;
                case QualityPreset.Medium:
                    QualitySettings.pixelLightCount = 2;
                    QualitySettings.shadowDistance = 40f;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.realtimeReflectionProbes = true;
                    break;
                default:
                    QualitySettings.pixelLightCount = 4;
                    QualitySettings.shadowDistance = 65f;
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    QualitySettings.realtimeReflectionProbes = true;
                    break;
            }

            Application.targetFrameRate = SanitizeFrameRate(frameRate);
        }
    }
}
