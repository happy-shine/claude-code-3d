using UnityEngine;
using ClaudeCode3D.Agents;
using ClaudeCode3D.Data;
using ClaudeCode3D.Scene;

namespace ClaudeCode3D.Interaction
{
    public class InteractionManager : MonoBehaviour
    {
        public static InteractionManager Instance { get; private set; }

        public AgentController SelectedAgent { get; private set; }
        public AgentController HoveredAgent { get; private set; }

        CameraController cameraController;
        AgentController[] allAgents;
        int currentAgentIndex = 0;

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start()
        {
            cameraController = FindAnyObjectByType<CameraController>();
        }

        void Update()
        {
            HandleHover();
            HandleClick();
            HandleDoubleClick();
            HandleTabCycle();
            HandleFollowKey();
        }

        void HandleHover()
        {
            HoveredAgent = null;
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                var agent = hit.transform.GetComponentInParent<AgentController>();
                if (agent != null)
                    HoveredAgent = agent;
            }
        }

        void HandleClick()
        {
            if (!Input.GetMouseButtonDown(0)) return;
            if (Input.GetMouseButton(1)) return; // ignore if right-clicking

            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                var agent = hit.transform.GetComponentInParent<AgentController>();
                if (agent != null)
                {
                    SelectedAgent = agent;
                    UI.UIOverlay.Instance?.ShowDetailPanel(agent);
                    return;
                }

                // Check for file click
                var fileInfo = hit.transform.GetComponent<FileInfoComponent>();
                if (fileInfo != null)
                {
                    UI.UIOverlay.Instance?.ShowFilePreview(fileInfo);
                    return;
                }

                // Check for desk click
                var desk = hit.transform.GetComponentInParent<DeskInfo>();
            }
        }

        void HandleDoubleClick()
        {
            // Simple double-click detection
            if (Input.GetMouseButtonDown(0) && lastClickTime > 0 && Time.time - lastClickTime < 0.3f)
            {
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit, 200f))
                {
                    // Fly to clicked position
                    cameraController?.FlyTo(hit.point);
                }
                lastClickTime = 0;
                return;
            }

            if (Input.GetMouseButtonDown(0))
                lastClickTime = Time.time;
        }
        float lastClickTime;

        void HandleTabCycle()
        {
            if (!Input.GetKeyDown(KeyCode.Tab)) return;

            var agents = AgentManager.Instance?.AllAgents;
            if (agents == null) return;

            var list = new System.Collections.Generic.List<AgentController>(agents);
            if (list.Count == 0) return;

            currentAgentIndex = (currentAgentIndex + 1) % list.Count;
            var nextAgent = list[currentAgentIndex];
            SelectedAgent = nextAgent;
            cameraController?.FlyTo(nextAgent.transform.position);
            UI.UIOverlay.Instance?.ShowDetailPanel(nextAgent);
        }

        void HandleFollowKey()
        {
            if (Input.GetKeyDown(KeyCode.F) && SelectedAgent != null)
                cameraController?.FollowAgent(SelectedAgent);

            if (Input.GetKeyDown(KeyCode.Escape))
                cameraController?.ResetToFree();
        }
    }
}
