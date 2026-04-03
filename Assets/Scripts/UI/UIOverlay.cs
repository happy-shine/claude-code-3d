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

        // Head bubble
        GUIStyle bubbleStyle;
        GUIStyle labelStyle;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            detailPanelRect = new Rect(Screen.width - 350, 10, 340, 500);
        }

        void OnGUI()
        {
            InitStyles();
            DrawHeadBubbles();
            if (showDetailPanel && detailAgent != null)
                DrawDetailPanel();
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
        }

        void DrawHeadBubbles()
        {
            var hovered = Interaction.InteractionManager.Instance?.HoveredAgent;
            if (hovered == null) return;

            Vector3 worldPos = hovered.transform.position + Vector3.up * 2.5f;
            Vector3 screenPos = Camera.main.WorldToScreenPoint(worldPos);

            if (screenPos.z <= 0) return;

            float y = Screen.height - screenPos.y;
            string info = $"{hovered.AgentType}\n{hovered.StateMachine.Current}";

            Rect rect = new Rect(screenPos.x - 60, y - 50, 120, 40);
            GUI.Box(rect, info, bubbleStyle);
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
    }
}
