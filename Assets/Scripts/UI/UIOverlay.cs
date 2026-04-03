using UnityEngine;
using ClaudeCode3D.Agents;
using ClaudeCode3D.Data;

namespace ClaudeCode3D.UI
{
    public class UIOverlay : MonoBehaviour
    {
        public static UIOverlay Instance { get; private set; }

        // Detail panel state
        bool showDetailPanel;
        AgentController detailAgent;
        Rect detailPanelRect;
        Vector2 detailScroll;

        // File preview state
        bool showFilePreview;
        string filePreviewTitle;
        string filePreviewContent;
        Rect filePreviewRect;
        Vector2 filePreviewScroll;
        Texture2D filePreviewImage;
        bool filePreviewHasImage;

        // Head bubble
        GUIStyle bubbleStyle;
        GUIStyle labelStyle;
        GUIStyle diffAddStyle;
        GUIStyle diffRemoveStyle;
        GUIStyle monoStyle;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            detailPanelRect = new Rect(Screen.width - 350, 10, 340, 500);
            filePreviewRect = new Rect(Screen.width / 2 - 250, Screen.height / 2 - 200, 500, 400);
        }

        void OnGUI()
        {
            InitStyles();
            DrawHeadBubbles();
            if (showDetailPanel && detailAgent != null)
                DrawDetailPanel();
            if (showFilePreview)
                DrawFilePreview();
            DrawModeIndicator();
        }

        void InitStyles()
        {
            if (bubbleStyle != null) return;

            bubbleStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            bubbleStyle.normal.textColor = Color.white;

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                wordWrap = true
            };
            labelStyle.normal.textColor = Color.white;

            monoStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = false,
                richText = true,
                font = Font.CreateDynamicFontFromOSFont("Courier New", 12)
            };
            monoStyle.normal.textColor = Color.white;

            diffAddStyle = new GUIStyle(monoStyle);
            diffAddStyle.normal.textColor = new Color(0.4f, 0.9f, 0.4f);

            diffRemoveStyle = new GUIStyle(monoStyle);
            diffRemoveStyle.normal.textColor = new Color(0.9f, 0.4f, 0.4f);
        }

        void DrawHeadBubbles()
        {
            var cam = Camera.main;
            if (cam == null) return;

            var allAgents = AgentManager.Instance?.AllAgents;
            if (allAgents == null) return;

            var hovered = Interaction.InteractionManager.Instance?.HoveredAgent;

            foreach (var agent in allAgents)
            {
                if (agent == null) continue;

                Vector3 worldPos = agent.transform.position + Vector3.up * 2.5f;
                Vector3 screenPos = cam.WorldToScreenPoint(worldPos);

                if (screenPos.z <= 0) continue;

                float y = Screen.height - screenPos.y;

                // Basic bubble: type + state (always visible)
                string info = $"{agent.AgentType}\n{agent.StateMachine.Current}";
                if (!string.IsNullOrEmpty(agent.CurrentToolName))
                    info += $"\n[{agent.CurrentToolName}]";

                float boxHeight = string.IsNullOrEmpty(agent.CurrentToolName) ? 40 : 55;
                Rect rect = new Rect(screenPos.x - 70, y - boxHeight - 10, 140, boxHeight);
                GUI.Box(rect, info, bubbleStyle);

                // Extended detail on hover
                if (hovered == agent)
                {
                    Rect detailRect = new Rect(screenPos.x - 90, y - boxHeight - 40, 180, 25);
                    GUI.Box(detailRect, $"ID: {agent.AgentId}", bubbleStyle);
                }
            }
        }

        void DrawDetailPanel()
        {
            detailPanelRect = GUI.Window(0, detailPanelRect, DrawDetailWindow, $"Agent: {detailAgent.AgentType}");
        }

        void DrawDetailWindow(int id)
        {
            detailScroll = GUILayout.BeginScrollView(detailScroll);

            GUILayout.Label($"ID: {detailAgent.AgentId}", labelStyle);
            GUILayout.Label($"Type: {detailAgent.AgentType}", labelStyle);
            GUILayout.Label($"State: {detailAgent.StateMachine.Current}", labelStyle);

            int turns = DeskDisplay.Instance?.GetTurnCount(detailAgent.AgentId) ?? 0;
            GUILayout.Label($"LLM Turns: {turns}", labelStyle);

            GUILayout.Space(10);

            if (GUILayout.Button("Follow (F)"))
            {
                var cam = FindAnyObjectByType<Interaction.CameraController>();
                cam?.FollowAgent(detailAgent);
            }

            if (GUILayout.Button("Close"))
                showDetailPanel = false;

            GUILayout.EndScrollView();
            GUI.DragWindow();
        }

        void DrawModeIndicator()
        {
            var cam = FindAnyObjectByType<Interaction.CameraController>();
            if (cam == null) return;

            string modeText = $"Camera: {cam.mode}";
            GUI.Label(new Rect(10, 10, 200, 30), modeText, labelStyle);

            string controls = "WASD:Pan | RightDrag:Rotate | Scroll:Zoom | Tab:Cycle | F:Follow | Esc:Free";
            GUI.Label(new Rect(10, Screen.height - 30, 700, 25), controls);
        }

        public void ShowDetailPanel(AgentController agent)
        {
            detailAgent = agent;
            showDetailPanel = true;
        }

        public void HideDetailPanel()
        {
            showDetailPanel = false;
        }

        public void ShowFilePreview(FileInfoComponent fileInfo)
        {
            filePreviewTitle = $"[{fileInfo.toolName}] {fileInfo.filePath ?? "unknown"}";
            filePreviewContent = fileInfo.content ?? "(no content)";
            filePreviewImage = fileInfo.imageTexture;
            filePreviewHasImage = fileInfo.hasImage && fileInfo.imageTexture != null;
            showFilePreview = true;
            filePreviewScroll = Vector2.zero;
        }

        void DrawFilePreview()
        {
            filePreviewRect = GUI.Window(1, filePreviewRect, DrawFilePreviewWindow, filePreviewTitle);
        }

        void DrawFilePreviewWindow(int id)
        {
            filePreviewScroll = GUILayout.BeginScrollView(filePreviewScroll);

            // Draw image first if present
            if (filePreviewHasImage && filePreviewImage != null)
            {
                // Scale image to fit within the preview window width
                float maxWidth = filePreviewRect.width - 30f; // account for scrollbar and margins
                float aspect = (float)filePreviewImage.height / filePreviewImage.width;
                float drawWidth = Mathf.Min(maxWidth, filePreviewImage.width);
                float drawHeight = drawWidth * aspect;

                // Cap height so the image doesn't dominate the window
                float maxHeight = filePreviewRect.height * 0.6f;
                if (drawHeight > maxHeight)
                {
                    drawHeight = maxHeight;
                    drawWidth = drawHeight / aspect;
                }

                Rect imageRect = GUILayoutUtility.GetRect(drawWidth, drawHeight);
                GUI.DrawTexture(imageRect, filePreviewImage, ScaleMode.ScaleToFit);

                GUILayout.Space(8);
            }

            // Draw text content
            string[] lines = filePreviewContent.Split('\n');
            foreach (string line in lines)
            {
                if (line.StartsWith("- "))
                    GUILayout.Label(line, diffRemoveStyle);
                else if (line.StartsWith("+ "))
                    GUILayout.Label(line, diffAddStyle);
                else if (line.StartsWith("---") || line.StartsWith("+++"))
                    GUILayout.Label(line, labelStyle);
                else
                    GUILayout.Label(line, monoStyle);
            }

            GUILayout.EndScrollView();

            if (GUILayout.Button("Close"))
                showFilePreview = false;

            GUI.DragWindow();
        }
    }
}
