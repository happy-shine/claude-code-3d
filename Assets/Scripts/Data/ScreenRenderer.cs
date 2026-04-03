using UnityEngine;
using ClaudeCode3D.Core;
using ClaudeCode3D.Scene;

namespace ClaudeCode3D.Data
{
    public class ScreenRenderer : MonoBehaviour
    {
        public static ScreenRenderer Instance { get; private set; }

        Renderer screenRenderer;
        Texture2D screenTexture;
        EventBridge eventBridge;
        string currentContent = "Claude Code 3D\n\nWaiting for events...";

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

            // Find big screen in meeting room
            var bigScreen = GameObject.Find("BigScreen");
            if (bigScreen != null)
                screenRenderer = bigScreen.GetComponent<Renderer>();

            screenTexture = new Texture2D(512, 288, TextureFormat.RGBA32, false);
            RenderText(currentContent);
        }

        void HandleEvent(VisualizationEvent evt)
        {
            switch (evt.type)
            {
                case VizEventType.ToolEnd:
                    if (evt.data?.toolResult != null)
                    {
                        string display = $"[{evt.data.toolName ?? "Tool"}] Result:\n\n";
                        string result = evt.data.toolResult;
                        if (result.Length > 500) result = result.Substring(0, 500) + "...";
                        display += result;
                        RenderText(display);
                    }
                    break;

                case VizEventType.AgentSpawn:
                    RenderText($"New Agent Spawned\n\nType: {evt.agentType}\nID: {evt.agentId}\n\n{evt.data?.description}");
                    break;

                case VizEventType.AgentComplete:
                    RenderText($"Agent Completed\n\nID: {evt.agentId}\nStatus: {evt.data?.status}\n\n{evt.data?.result}");
                    break;

                case VizEventType.Error:
                    RenderText($"ERROR\n\nType: {evt.data?.errorType}\n\n{evt.data?.errorMessage}", true);
                    break;
            }
        }

        void RenderText(string text, bool isError = false)
        {
            if (screenTexture == null) return;

            Color bg = isError ? new Color(0.3f, 0.05f, 0.05f) : new Color(0.05f, 0.05f, 0.1f);
            Color[] pixels = new Color[screenTexture.width * screenTexture.height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = bg;
            screenTexture.SetPixels(pixels);

            // Simple text indicator (colored bars for each line)
            Color textColor = isError ? new Color(1f, 0.3f, 0.3f) : new Color(0.3f, 1f, 0.4f);
            string[] lines = text.Split('\n');
            for (int lineIdx = 0; lineIdx < Mathf.Min(lines.Length, 20); lineIdx++)
            {
                int y = screenTexture.height - 20 - lineIdx * 12;
                int lineWidth = Mathf.Min(lines[lineIdx].Length * 5, screenTexture.width - 20);
                for (int x = 10; x < 10 + lineWidth; x++)
                for (int dy = 0; dy < 8; dy++)
                {
                    if (x < screenTexture.width && y + dy < screenTexture.height && y + dy >= 0)
                        screenTexture.SetPixel(x, y + dy, textColor * (0.6f + 0.4f * Random.value));
                }
            }

            screenTexture.Apply();
            if (screenRenderer != null)
                screenRenderer.material.mainTexture = screenTexture;

            currentContent = text;
        }

        void OnDestroy()
        {
            if (eventBridge != null)
                eventBridge.OnEvent -= HandleEvent;
        }
    }
}
