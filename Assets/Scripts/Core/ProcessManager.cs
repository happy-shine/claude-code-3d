using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace ClaudeCode3D.Core
{
    public class ProcessManager : IDisposable
    {
        Process process;
        public event Action<string> OnLineReceived;
        public event Action<int> OnProcessExited;
        public bool IsRunning => process != null && !process.HasExited;

        public void StartClaudeCode(string prompt, string workingDir = null,
            string model = null, string permissionMode = "default")
        {
            string claudePath = FindClaudeBinary();
            if (claudePath == null)
            {
                UnityEngine.Debug.LogError("[ProcessManager] claude binary not found");
                return;
            }

            string args = $"\"{prompt}\" --print --output-format=stream-json --include-partial-messages --include-hook-events";
            if (model != null) args += $" --model {model}";
            args += $" --permission-mode {permissionMode}";

            var startInfo = new ProcessStartInfo
            {
                FileName = claudePath,
                Arguments = args,
                WorkingDirectory = workingDir ?? Directory.GetCurrentDirectory(),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
                CreateNoWindow = true
            };

            process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
            process.OutputDataReceived += (s, e) =>
            {
                if (e.Data != null) OnLineReceived?.Invoke(e.Data);
            };
            process.Exited += (s, e) => OnProcessExited?.Invoke(process.ExitCode);

            process.Start();
            process.BeginOutputReadLine();
            UnityEngine.Debug.Log("[ProcessManager] Claude Code started");
        }

        public void SendInput(string message)
        {
            if (IsRunning)
                process.StandardInput.WriteLine(message);
        }

        public void Kill()
        {
            if (IsRunning)
            {
                process.Kill();
                UnityEngine.Debug.Log("[ProcessManager] Claude Code killed");
            }
        }

        public void Dispose()
        {
            Kill();
            process?.Dispose();
        }

        static string FindClaudeBinary()
        {
            string[] paths = {
                "/usr/local/bin/claude",
                "/opt/homebrew/bin/claude",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".claude", "local", "claude"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    ".npm", "bin", "claude")
            };

            foreach (var p in paths)
                if (File.Exists(p)) return p;

            try
            {
                var which = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "which",
                        Arguments = "claude",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    }
                };
                which.Start();
                string result = which.StandardOutput.ReadToEnd().Trim();
                which.WaitForExit();
                if (File.Exists(result)) return result;
            }
            catch { }

            return null;
        }
    }
}
