using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using ClaudeCode3D.Parsers;

namespace ClaudeCode3D.Core
{
    public class EventBridge : MonoBehaviour
    {
        public event Action<VisualizationEvent> OnEvent;

        readonly ConcurrentQueue<VisualizationEvent> pendingEvents = new();
        ProcessManager processManager;

        public bool IsLive => processManager != null && processManager.IsRunning;

        // Start live session
        public void StartLiveSession(string prompt, string workingDir = null, string model = null)
        {
            processManager = new ProcessManager();
            processManager.OnLineReceived += HandleLine;
            processManager.OnProcessExited += code =>
                Debug.Log($"[EventBridge] Claude Code exited with code {code}");
            processManager.StartClaudeCode(prompt, workingDir, model);
        }

        public void StopLiveSession()
        {
            processManager?.Kill();
            processManager?.Dispose();
            processManager = null;
        }

        // For replay mode: inject events from SessionParser
        public void InjectEvent(VisualizationEvent evt)
        {
            pendingEvents.Enqueue(evt);
        }

        public void InjectEvents(List<VisualizationEvent> events)
        {
            foreach (var evt in events)
                pendingEvents.Enqueue(evt);
        }

        void HandleLine(string jsonLine)
        {
            try
            {
                var json = JObject.Parse(jsonLine);
                var events = ClaudeCodeMapper.MapToEvents(json);
                foreach (var evt in events)
                    pendingEvents.Enqueue(evt);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[EventBridge] Parse error: {e.Message}");
            }
        }

        void Update()
        {
            while (pendingEvents.TryDequeue(out var evt))
                OnEvent?.Invoke(evt);
        }

        void OnDestroy()
        {
            StopLiveSession();
        }
    }
}
