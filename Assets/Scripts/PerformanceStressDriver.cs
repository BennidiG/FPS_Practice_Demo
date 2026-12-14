using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace FpsPractice
{
    public sealed class PerformanceStressDriver : MonoBehaviour
    {
        private readonly FrameTimeTracker steadyFrames = new FrameTimeTracker();
        private readonly StringBuilder report = new StringBuilder();
        private string resultsDirectory;
        private float startedAt;
        private long memoryStart;
        private int attemptedShots;
        private bool completed;
        private string phase = "Starting";

        private void Start()
        {
            if (Environment.CommandLine.IndexOf("-stress", StringComparison.OrdinalIgnoreCase) < 0)
            {
                enabled = false;
                return;
            }

            resultsDirectory = Path.Combine(Directory.GetCurrentDirectory(), "ValidationResults");
            Directory.CreateDirectory(resultsDirectory);
            StartCoroutine(Run());
        }

        private void Update()
        {
            if (startedAt > 0f && Time.realtimeSinceStartup - startedAt >= 2f)
            {
                steadyFrames.AddSample(Time.unscaledDeltaTime * 1000f);
            }
        }

        private IEnumerator Run()
        {
            IEnumerator steps = RunStress();
            while (true)
            {
                bool hasNext;
                object current;
                try
                {
                    hasNext = steps.MoveNext();
                    current = steps.Current;
                }
                catch (Exception exception)
                {
                    report.AppendLine("STRESS FAIL: " + phase + " | " + exception);
                    Complete(1);
                    yield break;
                }

                if (!hasNext) break;
                yield return current;
            }
        }

        private IEnumerator RunStress()
        {
            yield return null;
            yield return null;
            PracticeSession session = FindAny<PracticeSession>();
            TargetSpawner spawner = FindAny<TargetSpawner>();
            WeaponController weapon = FindAny<WeaponController>();
            Initialization settings = FindAny<Initialization>();
            Camera viewCamera = FindAny<Camera>();
            if (session == null || spawner == null || weapon == null || settings == null || viewCamera == null)
            {
                throw new InvalidOperationException("Stress scene references are missing.");
            }

            settings.Resume();
            settings.SetFrameRateLimit(120);
            startedAt = Time.realtimeSinceStartup;
            memoryStart = GC.GetTotalMemory(false);
            float duration = ReadStressSeconds();
            float endTime = startedAt + duration;
            phase = "Continuous fire";
            while (Time.realtimeSinceStartup < endTime)
            {
                ShootTarget target = spawner.Targets[0];
                Vector3 direction = (target.transform.position - viewCamera.transform.position).normalized;
                weapon.TryShoot(new Ray(viewCamera.transform.position, direction));
                attemptedShots++;
                yield return new WaitForSeconds(0.1f);
            }

            phase = "Completed";
            report.AppendLine("STRESS PASS");
            report.AppendLine("Duration seconds: " + duration.ToString("0.0"));
            report.AppendLine("Attempted shots: " + attemptedShots);
            report.AppendLine("Session shots / hits / kills: " + session.ShotsFired + " / " + session.TargetsHit + " / " + session.Kills);
            report.AppendLine("Accuracy: " + (session.Accuracy * 100f).ToString("0.0") + "%");
            report.AppendLine("Steady samples after 2s warmup: " + steadyFrames.SampleCount);
            report.AppendLine("Steady P50/P95/P99 ms: " + steadyFrames.GetPercentile(0.5f).ToString("0.00") + " / " + steadyFrames.GetPercentile(0.95f).ToString("0.00") + " / " + steadyFrames.GetPercentile(0.99f).ToString("0.00"));
            report.AppendLine("Steady worst frame ms: " + steadyFrames.GetWorst().ToString("0.00"));
            report.AppendLine("Frames over 16.67/33.33ms: " + steadyFrames.FramesOver16Ms + " / " + steadyFrames.FramesOver33Ms);
            report.AppendLine("Managed GC memory delta bytes: " + (GC.GetTotalMemory(false) - memoryStart));
            report.AppendLine("Weapon stats:\n" + session.WeaponStatsSummary);
            Complete(0);
        }

        private float ReadStressSeconds()
        {
            const string token = "-stressSeconds=";
            string commandLine = Environment.CommandLine;
            int start = commandLine.IndexOf(token, StringComparison.OrdinalIgnoreCase);
            if (start < 0) return 30f;
            string tail = commandLine.Substring(start + token.Length).Split(' ')[0];
            float seconds;
            return float.TryParse(tail, out seconds) ? Mathf.Clamp(seconds, 5f, 300f) : 30f;
        }

        private T FindAny<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindAnyObjectByType<T>();
        }

        private void Complete(int exitCode)
        {
            if (completed) return;
            completed = true;
            report.Insert(0, "STANDALONE STEADY PERFORMANCE | " + (exitCode == 0 ? "PASS" : "FAIL") + "\n");
            File.WriteAllText(Path.Combine(resultsDirectory, "steady-performance.txt"), report.ToString(), new UTF8Encoding(false));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(exitCode);
#endif
        }

        private void OnGUI()
        {
            if (completed) return;
            GUI.Box(new Rect(16f, 16f, 460f, 80f), "Steady Performance Stress");
            GUI.Label(new Rect(30f, 40f, 430f, 48f), phase + "\nAttempted shots: " + attemptedShots);
        }
    }
}
