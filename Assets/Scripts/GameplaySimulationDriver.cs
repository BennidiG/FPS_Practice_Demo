using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace FpsPractice.EditorTools
{
    public sealed class GameplaySimulationDriver : MonoBehaviour
    {
        public bool ExitEditorWhenDone;
        private readonly StringBuilder report = new StringBuilder();
        private readonly List<float> frameTimes = new List<float>(8192);
        private string resultsDirectory;
        private string phase = "Waiting for scene";
        private int checks;
        private int framesOver16Ms;
        private int framesOver33Ms;
        private long managedStart;
        private bool completed;

        private void Start()
        {
            Begin();
        }

        public void Begin()
        {
            resultsDirectory = Path.Combine(Directory.GetCurrentDirectory(), "ValidationResults");
            Directory.CreateDirectory(resultsDirectory);
            managedStart = GC.GetTotalMemory(false);
            StartCoroutine(RunSimulation());
        }

        private void Update()
        {
            float frameMs = Time.unscaledDeltaTime * 1000f;
            if (frameMs > 0f && frameMs < 1000f)
            {
                frameTimes.Add(frameMs);
                if (frameMs > 16.667f) framesOver16Ms++;
                if (frameMs > 33.333f) framesOver33Ms++;
            }
        }

        private IEnumerator RunSimulation()
        {
            IEnumerator steps = SimulateSteps();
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
                    report.AppendLine("SIMULATION FAIL: " + phase + " | " + exception);
                    Debug.LogException(exception);
                    Complete(1);
                    yield break;
                }

                if (!hasNext) break;
                yield return current;
            }
        }

        private IEnumerator SimulateSteps()
        {
            yield return null;
            yield return null;
            PracticeSession session = FindAny<PracticeSession>();
            TargetSpawner spawner = FindAny<TargetSpawner>();
            WeaponController weapon = FindAny<WeaponController>();
            Initialization settings = FindAny<Initialization>();
            TrainingUIController ui = FindAny<TrainingUIController>();
            TrainingSettingsUI settingsUI = FindAny<TrainingSettingsUI>();
            Camera viewCamera = FindAny<Camera>();
            Check(session != null && spawner != null && weapon != null && settings != null && ui != null && settingsUI != null && viewCamera != null,
                "Scene references and runtime UI are present");
            Check(ui.PanelCount == 5 && ui.ButtonCount == 6, "Training UI has five pages and six buttons");
            Check(settingsUI.SliderCount == 6 && settingsUI.KeyButtonCount == 13, "Settings UI has six sliders and thirteen key bindings");
            Check(spawner.ActiveTargetCount == 6, "Initial target pool contains six active targets");

            yield return Capture("gameplay-simulation-start.png");

            phase = "Static flick shooting";
            ShootTarget target = spawner.Targets[0];
            float initialHealth = target.CurrentHealth;
            ShotResult firstShot = FireAt(viewCamera, weapon, target);
            Check(firstShot == ShotResult.FiredHit, "Real hitscan ray hits a pooled target");
            Check(target.CurrentHealth < initialHealth, "Target health decreases after a real hit");
            Check(session.ShotsFired == 1 && session.TargetsHit == 1, "Session records one shot and one hit");
            yield return new WaitForSeconds(0.35f);
            Check(session.LastReactionMs >= 0f, "First-hit reaction time is recorded");
            Check(spawner.ActiveTargetCount == 6, "Target pool preserves active target count after a hit");

            phase = "Weapon switching and reload";
            Check(weapon.SwitchWeapon(1), "Switch from rifle to sidearm");
            Check(weapon.IsSwitching, "Weapon switching blocks firing during equip");
            yield return new WaitForSeconds(0.3f);
            Check(!weapon.IsSwitching && weapon.CurrentIndex == 1, "Sidearm equip completes after switch duration");
            FireAt(viewCamera, weapon, spawner.Targets[0]);
            Check(weapon.CurrentAmmo == 11, "Sidearm shot consumes one round");
            weapon.BeginReload();
            Check(weapon.IsReloading, "Manual reload starts");
            float reloadDeadline = Time.realtimeSinceStartup + 2f;
            while (weapon.IsReloading && Time.realtimeSinceStartup < reloadDeadline)
            {
                yield return null;
            }
            Check(!weapon.IsReloading && weapon.CurrentAmmo == weapon.MagazineSize,
                "Reload completes and restores magazine (reloading=" + weapon.IsReloading + ", ammo=" + weapon.CurrentAmmo + ", time=" + session.TimeSeconds + ")");

            phase = "Pause and resume";
            settings.SetPaused(true);
            float pausedTime = session.TimeSeconds;
            Vector3 pausedPosition = spawner.Targets[0].transform.position;
            yield return new WaitForSeconds(0.25f);
            Check(Mathf.Abs(session.TimeSeconds - pausedTime) < 0.0001f, "Training clock stops while paused");
            Check(Vector3.Distance(pausedPosition, spawner.Targets[0].transform.position) < 0.0001f, "Targets remain still while paused");
            Check(weapon.TryShoot(new Ray(viewCamera.transform.position, viewCamera.transform.forward)) == ShotResult.NotReady, "Shooting is rejected while paused");
            settings.SetPaused(false);
            yield return new WaitForSeconds(0.1f);
            Check(session.TimeSeconds > pausedTime, "Training clock resumes after unpausing");

            phase = "Settings and summary UI";
            settings.ToggleSettings();
            yield return new WaitForSeconds(0.1f);
            Check(settings.SettingsVisible && settingsUI.SettingsPanel.activeSelf, "uGUI settings page opens");
            settings.Resume();
            yield return new WaitForSeconds(0.1f);
            Check(!settings.SettingsVisible && !settingsUI.SettingsPanel.activeSelf, "uGUI settings page closes on resume");
            session.ToggleSummary();
            yield return new WaitForSeconds(0.1f);
            Check(session.ShowSummary && ui.SummaryPanel.activeSelf, "Summary page opens with real training metrics");
            session.ToggleSummary();
            yield return new WaitForSeconds(0.1f);

            phase = "Dynamic target movement";
            session.NextScenario();
            yield return new WaitForSeconds(0.15f);
            Check(session.CurrentScenario.Mode == TrainingMode.DynamicFlick, "Dynamic flick scenario starts");
            Vector3 beforeMotion = spawner.Targets[0].transform.position;
            yield return new WaitForSeconds(0.35f);
            Check(Vector3.Distance(beforeMotion, spawner.Targets[0].transform.position) > 0.001f, "Dynamic target moves on real training time");
            float motionTime = session.TimeSeconds;
            settings.SetPaused(true);
            Vector3 frozenMotion = spawner.Targets[0].transform.position;
            yield return new WaitForSeconds(0.15f);
            Check(Vector3.Distance(frozenMotion, spawner.Targets[0].transform.position) < 0.0001f, "Dynamic target motion freezes while paused");
            Check(Mathf.Abs(session.TimeSeconds - motionTime) < 0.0001f, "Dynamic scenario clock remains paused");
            settings.SetPaused(false);

            phase = "Tracking scenario";
            session.StartScenario(2);
            yield return new WaitForSeconds(0.25f);
            Check(session.CurrentScenario.Mode == TrainingMode.Tracking, "Tracking scenario starts");
            Check(spawner.ActiveTargetCount == 3, "Tracking scenario uses three targets");

            phase = "Reaction scenario and export";
            session.StartScenario(3);
            yield return new WaitForSeconds(0.15f);
            Check(session.CurrentScenario.Mode == TrainingMode.Reaction && spawner.ActiveTargetCount == 1, "Reaction scenario starts with one target");
            FireAt(viewCamera, weapon, spawner.Targets[0]);
            Check(session.ShotsFired == 1 && session.TargetsHit == 1, "Reaction scenario records a real shot");
            string exportDirectory = session.ExportTrainingData();
            Check(!string.IsNullOrEmpty(exportDirectory), "Training history export returns a directory");
            Check(File.Exists(Path.Combine(exportDirectory, "training-history.json")), "History JSON exists on disk");
            Check(File.Exists(Path.Combine(exportDirectory, "training-history.csv")), "History CSV exists on disk");
            string json = File.ReadAllText(Path.Combine(exportDirectory, "training-history.json"));
            Check(json.Contains("records") && json.Contains("Reaction"), "Exported JSON contains the simulated reaction scenario");
            session.EndTraining();
            Check(!session.IsRunning && session.ShowSummary, "EndTraining produces final summary");
            Check(weapon.TryShoot(new Ray(viewCamera.transform.position, viewCamera.transform.forward)) == ShotResult.NotReady, "Shooting is rejected after training ends");

            phase = "Completed";
            yield return Capture("gameplay-simulation-final.png");
            AppendPerformanceReport(exportDirectory);
            Complete(0);
        }

        private T FindAny<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindAnyObjectByType<T>();
        }

        private static ShotResult FireAt(Camera viewCamera, WeaponController weapon, ShootTarget target)
        {
            Vector3 direction = (target.transform.position - viewCamera.transform.position).normalized;
            return weapon.TryShoot(new Ray(viewCamera.transform.position, direction));
        }

        private IEnumerator Capture(string filename)
        {
            if (Application.isBatchMode) yield break;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(resultsDirectory, filename));
            yield return new WaitForSeconds(0.15f);
            Check(File.Exists(Path.Combine(resultsDirectory, filename)), "Screenshot is written: " + filename);
        }

        private void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            checks++;
            report.AppendLine("PASS " + checks.ToString("00") + " | " + name);
            Debug.Log("SIMULATION PASS: " + name);
        }

        private void AppendPerformanceReport(string exportDirectory)
        {
            report.AppendLine();
            report.AppendLine("PERFORMANCE (Unity Editor PlayMode; includes scene startup)");
            report.AppendLine("Frames sampled: " + frameTimes.Count);
            report.AppendLine("Frame P50/P95/P99 ms: " + TrainingAnalytics.Percentile(frameTimes, 0.5f).ToString("0.00") + " / " + TrainingAnalytics.Percentile(frameTimes, 0.95f).ToString("0.00") + " / " + TrainingAnalytics.Percentile(frameTimes, 0.99f).ToString("0.00"));
            report.AppendLine("Worst frame ms: " + TrainingAnalytics.Percentile(frameTimes, 1f).ToString("0.00"));
            report.AppendLine("Frames >16.67ms / >33.33ms: " + framesOver16Ms + " / " + framesOver33Ms);
            report.AppendLine("Managed GC memory delta bytes: " + (GC.GetTotalMemory(false) - managedStart));
            report.AppendLine("History directory: " + exportDirectory);
        }

        private void Complete(int exitCode)
        {
            if (completed) return;
            completed = true;
            report.Insert(0, "UNITY GAMEPLAY SIMULATION | " + (exitCode == 0 ? "PASS" : "FAIL") + "\n");
            report.AppendLine("Checks passed: " + checks);
            File.WriteAllText(Path.Combine(resultsDirectory, "gameplay-simulation.txt"), report.ToString(), new UTF8Encoding(false));
            Debug.Log("Gameplay simulation finished: " + Path.Combine(resultsDirectory, "gameplay-simulation.txt"));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            if (ExitEditorWhenDone) UnityEditor.EditorApplication.Exit(exitCode);
#else
            Application.Quit();
#endif
        }

        private void OnGUI()
        {
            if (completed) return;
            GUI.Box(new Rect(16f, 16f, 540f, 92f), "Unity Gameplay Simulation");
            GUI.Label(new Rect(30f, 42f, 520f, 56f), phase + "\nChecks: " + checks + " | Frames: " + frameTimes.Count);
        }
    }
}
