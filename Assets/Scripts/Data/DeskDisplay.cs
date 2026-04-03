using System.Collections.Generic;
using UnityEngine;
using ClaudeCode3D.Core;
using ClaudeCode3D.Scene;

namespace ClaudeCode3D.Data
{
    public class DeskDisplay : MonoBehaviour
    {
        public static DeskDisplay Instance { get; private set; }

        readonly Dictionary<string, int> turnCounts = new();
        EventBridge eventBridge;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            eventBridge = FindAnyObjectByType<EventBridge>();
            if (eventBridge != null)
                eventBridge.OnEvent += HandleEvent;
        }

        void HandleEvent(VisualizationEvent evt)
        {
            string agentId = evt.agentId ?? "main";

            if (evt.type == VizEventType.LLMTurn)
            {
                if (!turnCounts.ContainsKey(agentId))
                    turnCounts[agentId] = 0;
                turnCounts[agentId]++;

                UpdateMonitor(agentId, evt);
            }
            else if (evt.type == VizEventType.ToolStart || evt.type == VizEventType.ToolEnd)
            {
                UpdateMonitor(agentId, evt);
            }
        }

        void UpdateMonitor(string agentId, VisualizationEvent evt)
        {
            var desk = DeskManager.Instance?.GetDesk(agentId);
            if (desk?.monitorTransform == null) return;

            // Create or update monitor texture
            var renderer = desk.monitorTransform.GetComponent<Renderer>();
            if (renderer == null) return;

            var tex = new Texture2D(256, 160, TextureFormat.RGBA32, false);
            FillMonitorTexture(tex, agentId, evt);
            tex.Apply();

            renderer.material.mainTexture = tex;
        }

        void FillMonitorTexture(Texture2D tex, string agentId, VisualizationEvent evt)
        {
            // Fill with dark background
            Color bg = new Color(0.08f, 0.08f, 0.12f);
            Color[] pixels = new Color[tex.width * tex.height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = bg;
            tex.SetPixels(pixels);

            // Draw a simple indicator bar for turn count
            int turns = turnCounts.TryGetValue(agentId, out var t) ? t : 0;
            int barWidth = Mathf.Min(turns * 8, tex.width - 20);

            for (int y = tex.height - 30; y < tex.height - 15; y++)
            for (int x = 10; x < 10 + barWidth; x++)
            {
                if (x < tex.width && y < tex.height && y >= 0 && x >= 0)
                    tex.SetPixel(x, y, new Color(0.2f, 0.8f, 0.3f));
            }

            // Tool name indicator
            if (evt.data?.toolName != null)
            {
                Color toolColor = new Color(0.9f, 0.6f, 0.1f);
                int indicatorSize = 20;
                for (int y = 10; y < 10 + indicatorSize; y++)
                for (int x = 10; x < 10 + indicatorSize; x++)
                {
                    if (x < tex.width && y < tex.height)
                        tex.SetPixel(x, y, toolColor);
                }
            }
        }

        public int GetTurnCount(string agentId)
        {
            return turnCounts.TryGetValue(agentId ?? "main", out var t) ? t : 0;
        }

        void OnDestroy()
        {
            if (eventBridge != null)
                eventBridge.OnEvent -= HandleEvent;
        }
    }
}
