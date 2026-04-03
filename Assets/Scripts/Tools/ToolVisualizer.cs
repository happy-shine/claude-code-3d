using System.Collections.Generic;
using UnityEngine;
using ClaudeCode3D.Core;
using ClaudeCode3D.Agents;
using ClaudeCode3D.Scene;

namespace ClaudeCode3D.Tools
{
    public class ToolVisualizer : MonoBehaviour
    {
        public static ToolVisualizer Instance { get; private set; }

        readonly Dictionary<string, ToolStation> stations = new();
        readonly Dictionary<string, string> activeToolByAgent = new(); // agentId -> toolUseId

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

            // Register tool stations from scene
            foreach (var station in FindObjectsByType<ToolStation>(FindObjectsSortMode.None))
            {
                if (!string.IsNullOrEmpty(station.ToolName))
                    stations[station.ToolName] = station;
            }

            // Also find by name pattern from OfficeSceneManager generated stations
            var toolRoom = OfficeSceneManager.Instance?.toolRoom;
            if (toolRoom != null)
            {
                foreach (Transform child in toolRoom)
                {
                    if (child.name.StartsWith("ToolStation_"))
                    {
                        string toolName = child.name.Replace("ToolStation_", "");
                        var ts = child.gameObject.AddComponent<ToolStation>();
                        ts.ToolName = toolName;
                        stations[toolName] = ts;
                    }
                }

                // Register shredder
                if (OfficeSceneManager.Instance.shredderStation != null)
                {
                    var shredder = OfficeSceneManager.Instance.shredderStation.gameObject.AddComponent<ToolStation>();
                    shredder.ToolName = "Shredder";
                    stations["Shredder"] = shredder;
                }
            }
        }

        void HandleEvent(VisualizationEvent evt)
        {
            switch (evt.type)
            {
                case VizEventType.ToolStart:
                    HandleToolStart(evt);
                    break;
                case VizEventType.ToolEnd:
                    HandleToolEnd(evt);
                    break;
                case VizEventType.ContextCompact:
                    HandleCompact(evt);
                    break;
            }
        }

        void HandleToolStart(VisualizationEvent evt)
        {
            string toolName = evt.data?.toolName;
            string agentId = evt.agentId ?? "main";

            if (string.IsNullOrEmpty(toolName)) return;

            // Map tool name to station
            string stationName = MapToolToStation(toolName);
            if (stations.TryGetValue(stationName, out var station))
            {
                var agent = AgentManager.Instance?.GetAgent(agentId);
                if (agent != null)
                {
                    agent.StateMachine.TransitionTo(AgentState.UsingTool);
                    agent.MoveTo(station.WorkPosition, () =>
                    {
                        station.IsOccupied = true;
                    });
                }
            }

            if (evt.data?.toolUseId != null)
                activeToolByAgent[agentId] = evt.data.toolUseId;
        }

        void HandleToolEnd(VisualizationEvent evt)
        {
            string agentId = evt.agentId ?? "main";

            // Release station
            if (activeToolByAgent.TryGetValue(agentId, out var toolUseId))
            {
                foreach (var station in stations.Values)
                {
                    if (station.IsOccupied)
                        station.IsOccupied = false;
                }
                activeToolByAgent.Remove(agentId);
            }

            // Send agent back to desk
            var agent = AgentManager.Instance?.GetAgent(agentId);
            if (agent != null)
            {
                agent.StateMachine.TransitionTo(AgentState.Working);
                agent.MoveToDesk();
            }
        }

        void HandleCompact(VisualizationEvent evt)
        {
            string agentId = evt.agentId ?? "main";
            if (stations.TryGetValue("Shredder", out var shredder))
            {
                var agent = AgentManager.Instance?.GetAgent(agentId);
                if (agent != null)
                {
                    agent.StateMachine.TransitionTo(AgentState.Compacting);
                    agent.MoveTo(shredder.WorkPosition, () =>
                    {
                        // After "shredding", go back to desk
                        agent.StateMachine.TransitionTo(AgentState.Working);
                        agent.MoveToDesk();
                    });
                }
            }
        }

        static string MapToolToStation(string toolName)
        {
            switch (toolName)
            {
                case "Read": return "Read";
                case "Bash": return "Bash";
                case "Edit": return "Edit";
                case "Write": return "Write";
                case "Glob": return "Glob";
                case "Grep": return "Grep";
                case "WebFetch":
                case "WebSearch": return "Web";
                case "mcp":
                default:
                    if (toolName != null && toolName.StartsWith("mcp_")) return "MCP";
                    return "Bash"; // fallback
            }
        }

        public ToolStation GetStation(string toolName)
        {
            stations.TryGetValue(toolName, out var s);
            return s;
        }

        void OnDestroy()
        {
            if (eventBridge != null)
                eventBridge.OnEvent -= HandleEvent;
        }
    }
}
