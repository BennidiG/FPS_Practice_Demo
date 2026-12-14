using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace FpsPractice
{
    public sealed class InputAcceptanceDriver : MonoBehaviour
    {
        private const ushort VkW = 0x57;
        private const ushort VkR = 0x52;
        private const ushort VkQ = 0x51;
        private const ushort VkE = 0x45;
        private const ushort VkSpace = 0x20;
        private const ushort VkControl = 0xA2;
        private const ushort VkEscape = 0x1B;
        private const ushort VkF6 = 0x75;
        private const ushort VkF7 = 0x76;
        private const ushort VkF9 = 0x78;

        private readonly StringBuilder report = new StringBuilder();
        private string resultsDirectory;
        private string phase = "Starting";
        private int checks;
        private bool completed;

        private void Start()
        {
            if (Environment.CommandLine.IndexOf("-input-sim", StringComparison.OrdinalIgnoreCase) < 0)
            {
                enabled = false;
                return;
            }

            resultsDirectory = Path.Combine(Directory.GetCurrentDirectory(), "ValidationResults");
            Directory.CreateDirectory(resultsDirectory);
            StartCoroutine(RunSimulation());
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
                    report.AppendLine("INPUT ACCEPTANCE FAIL: " + phase + " | " + exception);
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
            MoveCamera player = FindAny<MoveCamera>();
            Initialization settings = FindAny<Initialization>();
            FeedbackController feedback = FindAny<FeedbackController>();
            TrainingUIController ui = FindAny<TrainingUIController>();
            if (session == null || spawner == null || weapon == null || player == null || settings == null || feedback == null || ui == null)
            {
                throw new InvalidOperationException("Input acceptance scene references are missing.");
            }

            string foreground = NativeMethods.GetForegroundDescription();
            if (foreground.IndexOf("锁屏", StringComparison.OrdinalIgnoreCase) >= 0 ||
                foreground.IndexOf("LockApp", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                report.AppendLine("BLOCKED: Windows lock screen prevents synthetic mouse/keyboard input. Unlock the desktop and rerun -input-sim.");
                Complete(2);
                yield break;
            }

            settings.Resume();
            settings.SetFrameRateLimit(120);
            yield return new WaitForSeconds(2f);
            NativeMethods.Focus();
            yield return new WaitForSeconds(0.2f);
            Check(Cursor.lockState == CursorLockMode.Locked, "Cursor is captured for gameplay");

            phase = "Real mouse look";
            float yaw = player.Yaw;
            NativeMethods.MoveMouse(40, 0);
            yield return null;
            yield return null;
            Check(Mathf.Abs(player.Yaw - yaw) > 0.01f,
                "Windows mouse movement changes player yaw (yaw=" + player.Yaw + ", rawX=" + Input.GetAxisRaw("Mouse X") + ", axisX=" + Input.GetAxis("Mouse X") + ", pos=" + Input.mousePosition + ", canUse=" + settings.CanUseGameplayInput + ")");

            phase = "Right mouse ADS";
            NativeMethods.MouseButton(true, true);
            yield return new WaitForSeconds(0.35f);
            Check(weapon.IsAimingDownSights, "Right mouse button enters ADS");
            yield return Capture("input-acceptance-ads.png");
            NativeMethods.MouseButton(true, false);
            yield return new WaitForSeconds(0.1f);

            phase = "Left mouse fire and audio";
            int shotsBefore = session.ShotsFired;
            NativeMethods.MouseButton(false, true);
            yield return null;
            NativeMethods.MouseButton(false, false);
            yield return new WaitForSeconds(0.15f);
            Check(session.ShotsFired > shotsBefore, "Left mouse button fires a real shot");
            Check(weapon.CurrentAmmo < weapon.MagazineSize, "Real input shot consumes ammunition");
            Check(feedback.ActiveVoiceCount > 0, "Shot creates an active audio voice");

            phase = "Keyboard reload";
            yield return TapKey(VkR);
            float reloadDeadline = Time.realtimeSinceStartup + 2.5f;
            while (weapon.IsReloading && Time.realtimeSinceStartup < reloadDeadline) yield return null;
            Check(!weapon.IsReloading && weapon.CurrentAmmo == weapon.MagazineSize, "R reloads the weapon through real keyboard input");

            phase = "Keyboard weapon switching";
            yield return TapKey(VkQ);
            yield return new WaitForSeconds(0.35f);
            Check(weapon.CurrentIndex == 1, "Q switches to the sidearm");
            yield return TapKey(VkE);
            yield return new WaitForSeconds(0.35f);
            Check(weapon.CurrentIndex == 0, "E switches back to the rifle");

            phase = "Movement and jump";
            float z = player.transform.position.z;
            NativeMethods.Key(VkW, true);
            yield return new WaitForSeconds(0.35f);
            NativeMethods.Key(VkW, false);
            yield return new WaitForSeconds(0.1f);
            Check(player.transform.position.z > z + 0.05f, "W moves the player through CharacterController");
            float y = player.transform.position.y;
            yield return TapKey(VkSpace);
            yield return new WaitForSeconds(0.15f);
            Check(player.transform.position.y > y + 0.05f, "Space triggers a real jump");

            phase = "Crouch";
            NativeMethods.Key(VkControl, true);
            yield return new WaitForSeconds(0.2f);
            Check(player.IsCrouching, "Ctrl enters crouch");
            NativeMethods.Key(VkControl, false);
            yield return new WaitForSeconds(0.3f);
            Check(!player.IsCrouching, "Releasing Ctrl stands up");

            phase = "UI keyboard controls";
            TrainingUIPage previousPage = ui.CurrentPage;
            yield return TapKey(VkF7);
            yield return new WaitForSeconds(0.1f);
            Check(ui.CurrentPage != previousPage, "F7 cycles the uGUI page");
            yield return TapKey(VkF6);
            yield return new WaitForSeconds(0.1f);
            Check(session.ShowSummary, "F6 opens the training summary");
            yield return TapKey(VkF6);
            yield return new WaitForSeconds(0.1f);
            Check(!session.ShowSummary, "F6 closes the training summary");
            QualityPreset previousQuality = settings.CurrentQuality;
            yield return TapKey(VkF9);
            yield return new WaitForSeconds(0.1f);
            Check(settings.CurrentQuality != previousQuality, "F9 changes quality preset");

            phase = "Pause and resume";
            yield return TapKey(VkEscape);
            yield return new WaitForSeconds(0.1f);
            Check(settings.IsPaused && settings.SettingsVisible, "Esc pauses gameplay and opens settings");
            Check(Cursor.lockState != CursorLockMode.Locked, "Esc releases the cursor");
            yield return Capture("input-acceptance-settings.png");
            yield return TapKey(VkEscape);
            yield return new WaitForSeconds(0.1f);
            Check(!settings.IsPaused, "Second Esc resumes gameplay");
            yield return Capture("input-acceptance-final.png");

            report.AppendLine("Shots fired: " + session.ShotsFired);
            report.AppendLine("Weapon stats:\n" + session.WeaponStatsSummary);
            Complete(0);
        }

        private IEnumerator TapKey(ushort virtualKey)
        {
            NativeMethods.Key(virtualKey, true);
            yield return null;
            NativeMethods.Key(virtualKey, false);
            yield return null;
        }

        private IEnumerator Capture(string filename)
        {
            if (Application.isBatchMode) yield break;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(resultsDirectory, filename));
            yield return new WaitForSeconds(0.1f);
            Check(File.Exists(Path.Combine(resultsDirectory, filename)), "Screenshot written: " + filename);
        }

        private void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            checks++;
            report.AppendLine("PASS " + checks.ToString("00") + " | " + name);
            Debug.Log("INPUT ACCEPTANCE PASS: " + name);
        }

        private void Complete(int exitCode)
        {
            if (completed) return;
            completed = true;
            report.Insert(0, "WINDOWS INPUT ACCEPTANCE | " + (exitCode == 0 ? "PASS" : exitCode == 2 ? "BLOCKED" : "FAIL") + "\n");
            report.AppendLine("Checks passed: " + checks);
            File.WriteAllText(Path.Combine(resultsDirectory, "input-acceptance.txt"), report.ToString(), new UTF8Encoding(false));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit(exitCode);
#endif
        }

        private T FindAny<T>() where T : UnityEngine.Object
        {
            return UnityEngine.Object.FindAnyObjectByType<T>();
        }

        private static class NativeMethods
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            private const uint InputMouse = 0;
            private const uint InputKeyboard = 1;
            private const uint MouseMove = 0x0001;
            private const uint LeftDown = 0x0002;
            private const uint LeftUp = 0x0004;
            private const uint RightDown = 0x0008;
            private const uint RightUp = 0x0010;
            private const uint KeyUp = 0x0002;

            [StructLayout(LayoutKind.Sequential)]
            private struct INPUT
            {
                public uint type;
                public InputUnion U;
            }

            [StructLayout(LayoutKind.Explicit)]
            private struct InputUnion
            {
                [FieldOffset(0)] public MOUSEINPUT mi;
                [FieldOffset(0)] public KEYBDINPUT ki;
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct MOUSEINPUT
            {
                public int dx;
                public int dy;
                public uint mouseData;
                public uint dwFlags;
                public uint time;
                public UIntPtr dwExtraInfo;
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct KEYBDINPUT
            {
                public ushort wVk;
                public ushort wScan;
                public uint dwFlags;
                public uint time;
                public UIntPtr dwExtraInfo;
            }

            [DllImport("user32.dll", SetLastError = true)]
            private static extern uint SendInput(uint inputCount, INPUT[] inputs, int size);

            [DllImport("user32.dll")]
            private static extern IntPtr GetForegroundWindow();

            [DllImport("user32.dll")]
            private static extern IntPtr GetActiveWindow();

            [DllImport("user32.dll")]
            private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

            [DllImport("user32.dll")]
            private static extern bool SetForegroundWindow(IntPtr window);

            [DllImport("user32.dll")]
            private static extern void mouse_event(uint flags, uint x, uint y, uint data, UIntPtr extraInfo);

            [DllImport("user32.dll")]
            private static extern bool ShowWindow(IntPtr window, int command);

            [DllImport("user32.dll")]
            private static extern IntPtr SetActiveWindow(IntPtr window);

            [DllImport("user32.dll")]
            private static extern bool BringWindowToTop(IntPtr window);

            [DllImport("user32.dll")]
            private static extern bool SetCursorPos(int x, int y);

            [DllImport("user32.dll")]
            private static extern bool GetCursorPos(out POINT point);

            [DllImport("user32.dll")]
            private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

            [DllImport("user32.dll", CharSet = CharSet.Unicode)]
            private static extern int GetWindowText(IntPtr window, StringBuilder text, int maxCount);

            [DllImport("user32.dll", CharSet = CharSet.Unicode)]
            private static extern int GetClassName(IntPtr window, StringBuilder text, int maxCount);

            [StructLayout(LayoutKind.Sequential)]
            private struct POINT { public int x; public int y; }
#endif

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            private static string DescribeWindow(IntPtr window)
            {
                StringBuilder title = new StringBuilder(256);
                StringBuilder className = new StringBuilder(128);
                GetWindowText(window, title, title.Capacity);
                GetClassName(window, className, className.Capacity);
                uint pid;
                GetWindowThreadProcessId(window, out pid);
                return window + " [" + className + "] " + title + " (pid " + pid + ")";
            }
#endif

            public static string GetForegroundDescription()
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                return DescribeWindow(GetForegroundWindow());
#else
                return string.Empty;
#endif
            }

            public static void Focus()
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                IntPtr gameWindow = GetActiveWindow();
                if (gameWindow == IntPtr.Zero) gameWindow = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
                if (gameWindow != IntPtr.Zero)
                {
                    ShowWindow(gameWindow, 9);
                    BringWindowToTop(gameWindow);
                    bool foreground = SetForegroundWindow(gameWindow);
                    if (!foreground || GetForegroundWindow() != gameWindow)
                    {
                        SetActiveWindow(gameWindow);
                        SetWindowPos(gameWindow, new IntPtr(-1), 0, 0, 0, 0, 0x0003 | 0x0040);
                    }
                    Debug.Log("INPUT FOCUS: game=" + DescribeWindow(gameWindow) + ", foreground=" + DescribeWindow(GetForegroundWindow()) + ", unityFocused=" + Application.isFocused);
                }
#endif
            }

            public static void MoveMouse(int x, int y)
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                INPUT input = new INPUT
                {
                    type = InputMouse,
                    U = new InputUnion
                    {
                        mi = new MOUSEINPUT { dx = x, dy = y, dwFlags = MouseMove }
                    }
                };
                SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
#endif
            }

            public static void MouseButton(bool rightButton, bool down)
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                uint flags = rightButton ? (down ? RightDown : RightUp) : (down ? LeftDown : LeftUp);
                INPUT input = new INPUT
                {
                    type = InputMouse,
                    U = new InputUnion { mi = new MOUSEINPUT { dwFlags = flags } }
                };
                SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
#endif
            }

            public static void Key(ushort virtualKey, bool down)
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                INPUT input = new INPUT
                {
                    type = InputKeyboard,
                    U = new InputUnion
                    {
                        ki = new KEYBDINPUT { wVk = virtualKey, dwFlags = down ? 0u : KeyUp }
                    }
                };
                SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
#endif
            }
        }
    }
}
